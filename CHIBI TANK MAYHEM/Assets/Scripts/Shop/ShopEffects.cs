using UnityEngine;

//Efectos en el juego de lo que se compró en la tienda. Se consulta SaveService (copia en memoria), así que son baratos de llamar.
public static class ShopEffects
{
    private const float SkinTintStrength = 0.7f; //0 = color original, 1 = color de la skin.

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); //URP
    private static readonly int ColorId = Shader.PropertyToID("_Color");         //Standard / otros

    //Reinforced Armor: multiplica la vida máxima de todas las partes del tanque (x1 si no está comprado).
    public static float HealthMultiplier => SaveService.IsOwned(ShopCatalog.ArmorId) ? ShopCatalog.ArmorHealthMultiplier : 1f;

    //Heavy Rounds: multiplica el daño de las balas de la torreta del jugador (x1 si no está comprado).
    public static float TurretDamageMultiplier => SaveService.IsOwned(ShopCatalog.TurretDamageId) ? ShopCatalog.TurretDamageMultiplier : 1f;

    //Tiñe el tanque con la skin equipada. Usa un MaterialPropertyBlock por material: no crea copias de materiales ni toca los assets.
    public static void ApplySkin(Transform tankRoot)
    {
        if(!ShopCatalog.TryGet(SaveService.EquippedSkin, out ShopItem skin) || skin.Type != ShopItemType.Skin) return;

        MaterialPropertyBlock block = new MaterialPropertyBlock();

        foreach(Renderer meshRenderer in tankRoot.GetComponentsInChildren<Renderer>(true))
        {
            //Partículas, trails, etc. quedan afuera.
            if(!(meshRenderer is MeshRenderer) && !(meshRenderer is SkinnedMeshRenderer)) continue;

            Material[] materials = meshRenderer.sharedMaterials;

            for(int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];

                if(material == null) continue;

                int colorProperty = material.HasProperty(BaseColorId) ? BaseColorId
                                  : material.HasProperty(ColorId) ? ColorId
                                  : -1;

                if(colorProperty < 0) continue;

                meshRenderer.GetPropertyBlock(block, i);
                block.SetColor(colorProperty, Color.Lerp(material.GetColor(colorProperty), skin.SkinTint, SkinTintStrength));
                meshRenderer.SetPropertyBlock(block, i);
            }
        }
    }
}
