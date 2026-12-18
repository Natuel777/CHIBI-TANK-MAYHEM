using System;
using System.Collections.Generic;

//Todo lo que se guarda del jugador. Se serializa a JSON con JsonUtility: la copia local (archivo) y la de Cloud Save son este mismo texto.
[Serializable]
public class PlayerSaveData
{
    //Sube en cada cambio. Al cargar, gana la copia con la revisión más alta (así una compra hecha sin conexión no se pierde).
    public int revision;

    //Monedas disponibles.
    public int currency;

    //Ids de los ítems comprados (ver ShopCatalog).
    public List<string> ownedItems = new List<string>();

    //Id de la skin puesta en el tanque, o vacío si no hay ninguna.
    public string equippedSkin = "";
}
