using UnityEngine;

namespace GameOptions
{
    /// <summary>
    /// Aplica resolución, frecuencia y modo de pantalla (es global, por eso lo agrega AppInstaller).
    /// En el Editor Screen.SetResolution no tiene efecto visible: se prueba en una build.
    /// </summary>
    public sealed class DisplaySettingsApplier : SettingsListener
    {
        protected override void Apply(GameSettings settings)
        {
            // En celulares la resolución y el modo de pantalla no son opciones del jugador
            if(Application.isMobilePlatform) return;

            if(settings.resolutionWidth <= 0 || settings.resolutionHeight <= 0) return; // Dato inválido (archivo corrupto)

            RefreshRate refreshRate = settings.GetRefreshRate();

            if(IsAlreadyApplied(settings, refreshRate)) return; // Evita el parpadeo de reaplicar lo mismo

            // UnityEngine.Screen: la clase global Screen del proyecto tapa a la de Unity
            UnityEngine.Screen.SetResolution(settings.resolutionWidth, settings.resolutionHeight,
                                             settings.fullScreenMode, refreshRate);
        }

        private static bool IsAlreadyApplied(GameSettings settings, RefreshRate refreshRate)
        {
            return UnityEngine.Screen.width == settings.resolutionWidth
                && UnityEngine.Screen.height == settings.resolutionHeight
                && UnityEngine.Screen.fullScreenMode == settings.fullScreenMode
                && Mathf.Approximately((float)UnityEngine.Screen.currentResolution.refreshRateRatio.value,
                                       (float)refreshRate.value);
        }
    }
}
