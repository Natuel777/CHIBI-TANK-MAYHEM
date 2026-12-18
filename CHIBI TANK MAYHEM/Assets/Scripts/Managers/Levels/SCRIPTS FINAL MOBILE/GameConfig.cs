using System.Threading.Tasks;
using Unity.Services.RemoteConfig;
using UnityEngine;

public static class GameConfig
{
    public struct UserAttributes { }
    public struct AppAttributes { }

    #region Local variable with backup values
    public static int LevelDuration { get; private set; } = 180;
    public static string VictoryText { get; private set; } = "VICTORY";
    public static string DefeatText { get; private set; } = "DEFEAT";
    public static float CaptureThreshold { get; private set; } = 100f;
    public static float CaptureDistance { get; private set; } = 4f;
    public static float EnemyTankHealth { get; private set; } = 100f;
    public static float EnemyTankShootCooldown { get; private set; } = 3f;
    public static float PlayerMaxSpeed { get; private set; } = 8f;
    public static float PlayerCannonCooldown { get; private set; } = 2f;
    public static float TurretBulletDamage { get; private set; } = 1f;
    public static float SoldierMaxHealth { get; private set; } = 5f; //Con turretBulletDamage = 1, un soldado muere con 5 impactos de la torreta.
    public static float SoldierMoveSpeed { get; private set; } = 4f;
    #endregion

    //Se dispara cada vez que llegan valores del servidor. Los objetos que ya armaron sus modelos con los valores de respaldo
    //(su Awake corre antes de que termine el fetch) se suscriben para actualizarse.
    public static event System.Action Applied;

    public static async Task LoadAsync()
    {
        //Unity Services + login anónimo son compartidos con Cloud Save (ver UnityServicesBootstrap).
        await UnityServicesBootstrap.EnsureSignedInAsync();

        //Subscribimos una función local que asigne el valor de las varaibles de servidor en nuestros campos locales
        //-= antes de += para no quedar suscripto dos veces si el nivel se rejuega (el servicio es un singleton que sobrevive a la escena).
        RemoteConfigService.Instance.FetchCompleted -= Apply;
        RemoteConfigService.Instance.FetchCompleted += Apply;

        // Método que solicita las variables en nube.   
        await RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes());
    }

    // Método local que recibe las varaibles de nive en caso de que el fetch sea exitoso.
    private static void Apply(ConfigResponse response)
    {
        var cfg = RemoteConfigService.Instance.appConfig;
        LevelDuration = cfg.GetInt("levelDuration", 180);
        VictoryText = cfg.GetString("victoryText", "VICTORY");
        DefeatText = cfg.GetString("defeatText", "DEFEAT");
        CaptureThreshold = cfg.GetFloat("captureThreshold", 100f);
        CaptureDistance = cfg.GetFloat("captureDistance", 4f);
        EnemyTankHealth = Mathf.Max(1f, cfg.GetFloat("enemyTankHealth", 100f));
        EnemyTankShootCooldown = Mathf.Max(0f, cfg.GetFloat("enemyTankShootCooldown", 3f));
        PlayerMaxSpeed = Mathf.Max(0f, cfg.GetFloat("playerMaxSpeed", 8f));
        PlayerCannonCooldown = Mathf.Max(0f, cfg.GetFloat("playerCannonCooldown", 2f));
        TurretBulletDamage = Mathf.Max(0f, cfg.GetFloat("turretBulletDamage", 1f));
        SoldierMaxHealth = Mathf.Max(1f, cfg.GetFloat("soldierMaxHealth", 5f));
        SoldierMoveSpeed = Mathf.Max(0f, cfg.GetFloat("soldierMoveSpeed", 4f));

        #if UNITY_EDITOR
        Debug.Log($"[RemoteConfig] origen={response.requestOrigin} levelDuration={LevelDuration}");
        Debug.Log($"[RemoteConfig] enemyTankHealth={EnemyTankHealth} enemyTankShootCooldown={EnemyTankShootCooldown} " +
                  $"playerMaxSpeed={PlayerMaxSpeed} playerCannonCooldown={PlayerCannonCooldown} turretBulletDamage={TurretBulletDamage} " +
                  $"soldierMaxHealth={SoldierMaxHealth} soldierMoveSpeed={SoldierMoveSpeed}");
        #endif

        Applied?.Invoke();
    }
}
