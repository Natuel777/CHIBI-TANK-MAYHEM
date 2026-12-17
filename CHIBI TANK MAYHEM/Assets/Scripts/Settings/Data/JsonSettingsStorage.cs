using System;
using System.IO;
using UnityEngine;

namespace GameOptions
{
    /// <summary>
    /// Guarda la configuración como JSON en Application.persistentDataPath/settings.json.
    /// Borrar ese archivo hace que el juego vuelva a los valores por defecto.
    /// </summary>
    public sealed class JsonSettingsStorage : ISettingsStorage
    {
        private const string FileName = "settings.json";

        private readonly string _path;

        public JsonSettingsStorage() : this(Path.Combine(Application.persistentDataPath, FileName)) { }

        public JsonSettingsStorage(string path)
        {
            _path = path;
        }

        // null = todavía no hay nada guardado (o el archivo no sirve): el manager usa los valores por defecto
        public GameSettings Load()
        {
            if(!File.Exists(_path)) return null;

            try
            {
                GameSettings settings = JsonUtility.FromJson<GameSettings>(File.ReadAllText(_path));

                if(settings == null) return null;

                Sanitize(settings);
                return settings;
            }

            catch(Exception exception)
            {
                Debug.LogWarning($"JsonSettingsStorage: no se pudo leer '{_path}' ({exception.Message}). Se usan los valores por defecto.");
                return null;
            }
        }

        public void Save(GameSettings settings)
        {
            try
            {
                File.WriteAllText(_path, JsonUtility.ToJson(settings, prettyPrint: true));
            }

            catch(Exception exception)
            {
                Debug.LogWarning($"JsonSettingsStorage: no se pudo guardar '{_path}' ({exception.Message}).");
            }
        }

        // El archivo lo puede editar cualquiera (o venir de otra plataforma): se corrige lo que no tenga sentido
        private static void Sanitize(GameSettings settings)
        {
            GameSettings defaults = GameSettings.CreateDefault();

            if(settings.resolutionWidth <= 0 || settings.resolutionHeight <= 0)
            {
                settings.resolutionWidth = defaults.resolutionWidth;
                settings.resolutionHeight = defaults.resolutionHeight;
                settings.refreshRateNumerator = defaults.refreshRateNumerator;
                settings.refreshRateDenominator = defaults.refreshRateDenominator;
            }

            if(!Enum.IsDefined(typeof(FullScreenMode), settings.fullScreenMode)) settings.fullScreenMode = defaults.fullScreenMode;
            if(!Enum.IsDefined(typeof(ShadowSetting), settings.shadows)) settings.shadows = defaults.shadows;
            if(!Enum.IsDefined(typeof(AntialiasingOption), settings.antialiasing)) settings.antialiasing = defaults.antialiasing;

            settings.qualityLevel = Mathf.Clamp(settings.qualityLevel, 0, QualitySettings.names.Length - 1);
            settings.brightness = Mathf.Clamp(settings.brightness, GameSettings.MinBrightness, GameSettings.MaxBrightness);

            if(settings.mouseSensitivity <= 0f) settings.mouseSensitivity = defaults.mouseSensitivity;
            settings.mouseSensitivity = Mathf.Clamp(settings.mouseSensitivity, GameSettings.MinMouseSensitivity, GameSettings.MaxMouseSensitivity);
        }
    }
}
