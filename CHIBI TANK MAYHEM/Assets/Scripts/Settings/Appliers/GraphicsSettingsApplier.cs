using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameOptions
{
    public sealed  class GraphicsSettingsApplier : SettingsListener
    {
        private readonly UrpAssetEditorBackup _editorBackup = new UrpAssetEditorBackup();

        protected override void Apply(GameSettings settings)
        {
            ApplyQualityLevel(settings.qualityLevel);

            // Cada nivel puede tener su URP Asset: se toma el activo DESPUÉS de cambiar el nivel
            if(GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset urpAsset)
            {
                Debug.LogWarning("GraphicsSettingsApplier: el proyecto no está usando URP.", this);
                return;
            }

            _editorBackup.Remember(urpAsset); // antes de tocarlo
            urpAsset.shadowDistance = settings.shadows.ToShadowDistance();
            urpAsset.mainLightShadowmapResolution = settings.shadows.ToShadowmapResolution();
            urpAsset.msaaSampleCount = settings.antialiasing.ToMsaaSampleCount();
        }

        private static void ApplyQualityLevel(int level)
        {
            level = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);

            if(QualitySettings.GetQualityLevel() != level)
                QualitySettings.SetQualityLevel(level, applyExpensiveChanges: true);
        }

        private void OnApplicationQuit() => _editorBackup.RestoreAll();
    }
}