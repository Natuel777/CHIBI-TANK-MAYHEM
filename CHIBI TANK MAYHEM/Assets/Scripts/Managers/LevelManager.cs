using UnityEngine;

public abstract class LevelManager : MonoBehaviour
{
    private void Awake()
    {
        RegisterServices();
        OnInitialize();
    }

    private void Start() => OnStart();

    private void Update() => OnTick(Time.deltaTime);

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
