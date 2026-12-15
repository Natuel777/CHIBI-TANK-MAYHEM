using System;

namespace GameOptions
{
    /// <summary>
    /// Punto de extension para la persistencia. Cada proyecto lo implementa como quiera
    /// (JSON en disco, PlayerPrefs, binario, nube...) en un MonoBehaviour ubicado
    /// en el mismo GameObject que SettingsManager.
    /// Si no hay ninguna implementacion, el sistema funciona igual, pero sin guardar.
    /// </summary>
    public interface ISettingsStorage
    {
        //Devuelve la configuración guardada, o null si todavía no hay nada guardado.
        GameSettings Load();

        void Save(GameSettings settings);
    }

    public interface ISettingsService
    {
        GameSettings Current {get;}
        event Action<GameSettings> SettingsApplied;

        void Apply(GameSettings settings);
    }

    //Load: de los datos a la pantalla. Muestra en los dropdowns lo que está configurado.
    //WriteTo: de la pantalla a los datos. Anota lo que el jugador eligió.
    public interface ISettingsSection
    {
        void Load(GameSettings settings);

        void WriteTo(GameSettings settings);
    }
}