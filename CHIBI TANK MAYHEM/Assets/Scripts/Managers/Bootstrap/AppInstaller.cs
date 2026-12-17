using UnityEngine;
using System.Threading.Tasks;
using GameOptions;

public class AppInstaller : MonoBehaviour, IServiceConsumer
{
    private bool _installed = false;

    public Task Install()
    {
        if(_installed) return Task.CompletedTask;

        if(TryResolveService())
        {
           return Task.CompletedTask;
        } 

        ServiceLocator.Instance.Register(gameObject.AddComponent<SceneLoader>());
        ServiceLocator.Instance.Register<ISettingsService>(new SettingsManager(new JsonSettingsStorage()));

        // Appliers globales (el URP Asset y la pantalla no dependen de la escena).
        // Siempre DESPUÉS del Register: AddComponent ejecuta OnEnable en el acto y necesita el servicio.
        gameObject.AddComponent<GraphicsSettingsApplier>();
        gameObject.AddComponent<DisplaySettingsApplier>();
        _installed = true;
        DontDestroyOnLoad(gameObject);
        Debug.Log("AppInstaller: servicios registrados.");
        return Task.CompletedTask;
    }

    public bool TryResolveService()
    {
        if(ServiceLocator.Instance.TryGet<SceneLoader>(out _))
            return true;

        return false;
    }

    private void OnDestroy()
    {
        if(_installed)
            ServiceLocator.Instance.Clear();
    }
}
