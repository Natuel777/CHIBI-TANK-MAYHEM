using UnityEngine;

public class SandboxLevelManager : LevelManager
{
    [SerializeField] private CaptureObjective _capture;

    protected override void RegisterServices()
    {
        ServiceLocator.Instance.Register<ICaptureTargetFinder>(_capture);
        ServiceLocator.Instance.Register<ICaptureParticipation>(_capture);
    }

    protected override void UnregisterServices()
    {
        ServiceLocator.Instance.Unregister<ICaptureTargetFinder>(_capture);
        ServiceLocator.Instance.Unregister<ICaptureParticipation>(_capture);
    }

    protected override void OnInitialize() => _capture.Initialize();

    protected override void OnTick(float deltaTime) => _capture.Tick(deltaTime);
}
