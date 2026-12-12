using UnityEngine;
using System.Threading.Tasks;

public abstract class LevelManager : MonoBehaviour
{
    private bool _started = false;

    private void Awake()
    {
        RegisterServices();
        OnInitialize();
    }

    private async void Start()
    {
        Task load = GameConfig.LoadAsync();
        await Task.WhenAny(load, Task.Delay(5000)); // máximo 5 s de espera a que GameConfig.LoadAsync() se complete.

        if(load.IsFaulted) Debug.LogWarning(load.Exception);
        
        if(this == null) return; // la escena pudo cerrarse mientras esperábamos

        _started = true;
        OnStart();
    } 

    private void Update()
    {
        if(!_started) return;

        OnTick(Time.deltaTime);
    } 

    private void OnDestroy()
    {
        OnShutdown();
        UnregisterServices();
    }

    protected abstract void OnInitialize();
    
    protected virtual void OnStart()
    {
        // NO-OP
    }

    protected abstract void OnTick(float deltaTime);
    protected virtual void OnShutdown() { }
    protected virtual void RegisterServices() { }
    protected virtual void UnregisterServices() { }
}
