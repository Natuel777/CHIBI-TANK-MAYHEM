using UnityEngine;

namespace GameOptions
{
    public abstract class SettingsListener : MonoBehaviour, IServiceConsumer
    {
        private ISettingsService _settings;

        protected virtual void OnEnable() 
        {
            if(!TryResolveService()) return;

            _settings.SettingsApplied += Apply;
            Apply(_settings.Current); // aplica lo vigente apenas se activa
        }

        protected virtual void OnDisable() 
        {
            // Usa el servicio guardado: al cerrar Play el locator ya fue limpiado y volver a pedirlo daría warning
            if(_settings != null)
                _settings.SettingsApplied -= Apply;
        }

        protected abstract void Apply(GameSettings settings);

        public bool TryResolveService()
        {
            return ServiceLocator.Instance.TryGet(out _settings);
        }
    }
}