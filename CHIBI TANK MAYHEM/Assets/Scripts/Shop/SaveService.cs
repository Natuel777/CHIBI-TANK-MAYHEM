using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEngine;

//Guardado del jugador (monedas, ítems comprados y skin equipada).
//  - Fuente de verdad en el juego: la copia en memoria (Data), que se lee sin esperar a nada.
//  - Copia local: archivo JSON en persistentDataPath. Se escribe en cada cambio y es lo que se usa sin conexión.
//  - Cloud Save (UGS): se sube en cada cambio y se baja una vez al iniciar. Entre la local y la de la nube gana la de mayor revisión.
//Es estático, igual que GameConfig: sobrevive a los cambios de escena.
public static class SaveService
{
    private const string CloudKey = "playerData";
    private const string LocalFileName = "playerData.json";

    //Se dispara cuando cambian las monedas, los ítems o la skin (incluso si el cambio vino de la nube).
    public static event Action Changed;

    private static PlayerSaveData _data;
    private static Task _loadTask;
    private static bool _cloudSynced;
    private static bool _pushing, _pushAgain;
    private static string _localPath;

    //La primera vez que se pide, lee la copia local (síncrono). Así los efectos de los ítems funcionan aunque la nube todavía no haya respondido.
    public static PlayerSaveData Data => _data ??= ReadLocal();

    public static int Currency => Data.currency;
    public static string EquippedSkin => Data.equippedSkin;
    public static bool CloudSynced => _cloudSynced;

    public static bool IsOwned(string itemId) => Data.ownedItems.Contains(itemId);

    #region Public operations
    //Inicia sesión en Unity Cloud y trae el guardado de la nube. Nunca lanza excepciones: sin conexión queda la copia local y se reintenta en la próxima llamada.
    public static Task EnsureLoadedAsync()
    {
        if(_cloudSynced) return Task.CompletedTask;

        if(_loadTask == null || _loadTask.IsCompleted)
            _loadTask = LoadFromCloudAsync();

        return _loadTask;
    }

    public static async Task AddCurrencyAsync(int amount)
    {
        if(amount <= 0) return;

        await WaitForLoadInFlightAsync();

        Data.currency += amount;
        Commit();
    }

    //Compra el ítem si no se tiene y alcanzan las monedas. Las skins se equipan al comprarlas. Devuelve false si no se pudo comprar.
    public static async Task<bool> TryPurchaseAsync(string itemId)
    {
        await WaitForLoadInFlightAsync();

        if(!ShopCatalog.TryGet(itemId, out ShopItem item)) return false;

        PlayerSaveData data = Data;

        if(data.ownedItems.Contains(itemId) || data.currency < item.Price) return false;

        data.currency -= item.Price;
        data.ownedItems.Add(itemId);

        if(item.Type == ShopItemType.Skin)
            data.equippedSkin = itemId;

        Commit();
        return true;
    }

    //Equipa una skin ya comprada. Con un id vacío se quita la skin.
    public static async Task SetEquippedSkinAsync(string itemId)
    {
        await WaitForLoadInFlightAsync();

        PlayerSaveData data = Data;

        if(!string.IsNullOrEmpty(itemId) && !data.ownedItems.Contains(itemId)) return;

        data.equippedSkin = itemId ?? "";
        Commit();
    }
    #endregion

    //Si hay una carga de la nube en curso se espera a que termine, para que no pise un cambio hecho mientras tanto.
    private static async Task WaitForLoadInFlightAsync()
    {
        if(_loadTask != null && !_loadTask.IsCompleted)
            await _loadTask;
    }

    //Un cambio ya aplicado en memoria: sube la revisión, lo guarda en el archivo local y lo manda a la nube sin esperar la respuesta.
    private static void Commit()
    {
        Data.revision++;
        WriteLocal();
        Changed?.Invoke();
        _ = PushToCloudAsync();
    }

    #region Cloud Save
    private static async Task LoadFromCloudAsync()
    {
        try
        {
            await UnityServicesBootstrap.EnsureSignedInAsync();

            Dictionary<string, Item> result = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { CloudKey });

            PlayerSaveData cloud = null;

            if(result.TryGetValue(CloudKey, out Item item))
                cloud = JsonUtility.FromJson<PlayerSaveData>(item.Value.GetAs<string>());

            PlayerSaveData local = Data;

            if(cloud != null && cloud.revision > local.revision)
            {
                //La nube tiene un guardado más nuevo (otro dispositivo, o primera vez en este): se adopta y se copia al archivo local.
                _data = Sanitize(cloud);
                WriteLocal();
                Changed?.Invoke();
            }

            else if(local.revision > (cloud != null ? cloud.revision : 0))
            {
                //La local es más nueva (por ejemplo, compras hechas sin conexión): se sube.
                _ = PushToCloudAsync();
            }

            _cloudSynced = true;
        }

        catch(Exception e)
        {
            Debug.LogWarning($"[SaveService] Cloud Save no disponible, se usa la copia local: {e.Message}");
        }
    }

    //Sube el estado actual. Si llegan cambios mientras hay una subida en curso, la repite con el último estado en vez de lanzar varias a la vez.
    private static async Task PushToCloudAsync()
    {
        if(_pushing)
        {
            _pushAgain = true;
            return;
        }

        _pushing = true;

        try
        {
            do
            {
                _pushAgain = false;
                await UnityServicesBootstrap.EnsureSignedInAsync();

                string json = JsonUtility.ToJson(Data);
                await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { CloudKey, json } });
            }
            while(_pushAgain);
        }

        catch(Exception e)
        {
            //Queda la copia local con la revisión más alta: se sube en la próxima carga o en el próximo cambio.
            Debug.LogWarning($"[SaveService] No se pudo guardar en Cloud Save (queda la copia local): {e.Message}");
        }

        finally
        {
            _pushing = false;
        }
    }
    #endregion

    #region Local copy
    private static string LocalPath => _localPath ??= Path.Combine(Application.persistentDataPath, LocalFileName);

    private static PlayerSaveData ReadLocal()
    {
        try
        {
            if(File.Exists(LocalPath))
            {
                PlayerSaveData loaded = JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(LocalPath));

                if(loaded != null) return Sanitize(loaded);
            }
        }

        catch(Exception e)
        {
            Debug.LogWarning($"[SaveService] No se pudo leer la copia local, se empieza de cero: {e.Message}");
        }

        return new PlayerSaveData();
    }

    private static void WriteLocal()
    {
        try
        {
            File.WriteAllText(LocalPath, JsonUtility.ToJson(Data));
        }

        catch(Exception e)
        {
            Debug.LogWarning($"[SaveService] No se pudo escribir la copia local: {e.Message}");
        }
    }

    //Protege de archivos editados a mano o de versiones viejas del formato.
    private static PlayerSaveData Sanitize(PlayerSaveData data)
    {
        data.currency = Mathf.Max(0, data.currency);
        data.ownedItems ??= new List<string>();
        data.equippedSkin ??= "";
        return data;
    }
    #endregion
}
