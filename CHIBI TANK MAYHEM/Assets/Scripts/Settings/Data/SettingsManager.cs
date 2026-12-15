using System;

namespace GameOptions
{
    public sealed class SettingsManager : ISettingsService
    {
        public GameSettings Current { get; private set; }
        public event Action<GameSettings> SettingsApplied;

        private ISettingsStorage _storage;

        public SettingsManager(ISettingsStorage storage)
        {
            _storage = storage;
            Current = _storage?.Load() ?? GameSettings.CreateDefault();
        }

        public void Apply(GameSettings settings)
        {
            // Crea un clon de GameSettings para no modificar el original en runtime
            Current = settings.Clone();

            // Guarda la configuración modificada
            _storage?.Save(Current);

            // Ejecuta los métodos añidados al evento de Post-rebind
            SettingsApplied?.Invoke(Current);
        }
    }
}