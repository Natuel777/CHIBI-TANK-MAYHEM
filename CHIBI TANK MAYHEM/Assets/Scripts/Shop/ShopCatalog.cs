using System.Collections.Generic;
using UnityEngine;

public enum ShopItemType
{
    Skin,    //Cosmético: se compra una vez y se puede equipar o quitar.
    PowerUp  //Mejora permanente: se compra una vez y queda activa.
}

public class ShopItem
{
    public readonly string Id;
    public readonly string DisplayName;
    public readonly string Description;
    public readonly int Price;
    public readonly ShopItemType Type;
    public readonly Color SkinTint; //Solo se usa en las skins.

    public ShopItem(string id, string displayName, string description, int price, ShopItemType type, Color skinTint = default)
    {
        Id = id;
        DisplayName = displayName;
        Description = description;
        Price = price;
        Type = type;
        SkinTint = skinTint;
    }
}

//Catálogo de la tienda. Para agregar un ítem: una constante de id, una línea en _items y, si es un power-up, el efecto en ShopEffects.
public static class ShopCatalog
{
    public const int VictoryReward = 100;           //Monedas que da ganar un nivel.
    public const float ArmorHealthMultiplier = 1.5f;       //Reinforced Armor: +50% de vida máxima en cada parte del tanque.
    public const float TurretDamageMultiplier = 1.5f;      //Heavy Rounds: +50% de daño en las balas de la torreta.

    public const string CrimsonSkinId = "skin_crimson";
    public const string ArmorId = "powerup_armor";
    public const string TurretDamageId = "powerup_turret_damage";

    private static readonly ShopItem[] _items =
    {
        new ShopItem(CrimsonSkinId, "Crimson Paint", "Paints your tank crimson red.",
                     150, ShopItemType.Skin, new Color(0.86f, 0.1f, 0.15f)),

        new ShopItem(ArmorId, "Reinforced Armor",
                     $"+{Mathf.RoundToInt((ArmorHealthMultiplier - 1f) * 100f)}% max health on every part of your tank.",
                     200, ShopItemType.PowerUp),

        new ShopItem(TurretDamageId, "Heavy Rounds",
                     $"+{Mathf.RoundToInt((TurretDamageMultiplier - 1f) * 100f)}% damage on your turret bullets.",
                     300, ShopItemType.PowerUp)
    };

    public static IReadOnlyList<ShopItem> Items => _items;

    public static bool TryGet(string id, out ShopItem item)
    {
        foreach(ShopItem candidate in _items)
        {
            if(candidate.Id != id) continue;

            item = candidate;
            return true;
        }

        item = null;
        return false;
    }
}
