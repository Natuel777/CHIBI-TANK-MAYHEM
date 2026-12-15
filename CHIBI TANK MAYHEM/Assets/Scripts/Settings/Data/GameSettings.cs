using UnityEngine;
using System;

namespace GameOptions
{
    [Serializable]
    public class GameSettings
    {
        public const float MinBrightness = -2f;
        public const float MaxBrightness = 2f;
        public const float MinMouseSensitivity = 0.1f;
        public const float MaxMouseSensitivity = 5f;

         // Screen
        public int resolutionWidth;
        public int resolutionHeight;

        // La frecuencia se guarda como fraccion, igual como la expone Unity (ej. 59.94 Hz = 60000 / 1001).
        public uint refreshRateNumerator;
        public uint refreshRateDenominator;
        public FullScreenMode fullScreenMode;

        // Graficos
        public int qualityLevel; // Indice de Project Settings > Quality
        public ShadowSetting shadows;
        public AntialiasingOption antialiasing;

        // Iluminacion
        // Exposicion en EV ("stops"): 0 = sin cambio, +1 = el doble de luz, -1 = la mitad.
        public float brightness;

        // Controles
        public float mouseSensitivity;

        // Valores iniciales cuando no hay nada guardado.
        public static GameSettings CreateDefault()
        {
            GameSettings settings = new GameSettings
            {
                // Default setting: Modo full screen
                fullScreenMode = FullScreenMode.FullScreenWindow,
                // Obtiene el Quality level actualmente usado
                qualityLevel = QualitySettings.GetQualityLevel(),
                // Seteamos las sombras a high por default
                shadows = ShadowSetting.High,
                antialiasing = AntialiasingOption.FXAA,
                // Brightness seteada al valor intermedio por default
                brightness = 0f,
                // Sensibilidad de mouse seteada a 1 por default
                mouseSensitivity = 1f
            };
            settings.SetResolution(UnityEngine.Screen.currentResolution); // Resolucion nativa del monitor
            return settings;
        }

        /// <summary>
        /// Copia independiente para editar sin tocar la config ya aplicada.
        /// https://learn.microsoft.com/es-es/dotnet/api/system.object.memberwiseclone?view=net-10.0
        /// </summary>
        public GameSettings Clone() => (GameSettings)MemberwiseClone();

        // Aplica la resolución pasada por parametro
        public void SetResolution(Resolution resolution)
        {
            resolutionWidth = resolution.width;
            resolutionHeight = resolution.height;
            refreshRateNumerator = resolution.refreshRateRatio.numerator;
            refreshRateDenominator = resolution.refreshRateRatio.denominator;
        }

        public RefreshRate GetRefreshRate() => new RefreshRate
        {
            numerator = refreshRateNumerator,
            denominator = Math.Max(1u, refreshRateDenominator) // Evita dividir por cero con datos invalidos
        };
    }
}