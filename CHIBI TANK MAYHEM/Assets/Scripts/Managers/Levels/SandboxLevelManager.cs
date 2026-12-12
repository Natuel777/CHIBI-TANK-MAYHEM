using UnityEngine;

public class SandboxLevelManager : LevelManager
{
    [SerializeField] private CaptureObjective _capture;

    [Header("** ELEMENTOS FINAL MOBILE **")]
    [SerializeField] private LevelTimer _levelTimer;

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

    protected override void OnInitialize()
    {
        _capture.Initialize();
        _levelTimer.Initialize();
    } 

    protected override void OnStart()
    {
        _capture.Configure(GameConfig.CaptureDistance, GameConfig.CaptureThreshold);
        _levelTimer.ArtificialStart();
    } 

    protected override void OnTick(float deltaTime)
    {
        _capture.Tick(deltaTime);
        _levelTimer.Tick(deltaTime);
    } 
}
