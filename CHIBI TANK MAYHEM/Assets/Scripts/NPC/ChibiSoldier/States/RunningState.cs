public class RunningState : IState
{
    private ChibiSoldier _parent;

    public RunningState(ChibiSoldier soldier)
    {
        _parent = soldier;
    }

    public void Enter() 
    {
        _parent.runningBehaviour.Active(true);
        _parent.soldierAnimation?.PlayRun();
    }
    
	public void Update()
    {
        _parent.runningBehaviour.ArtificialUpdate();

        if(_parent.runningBehaviour.hasReachedTarget)
            _parent.SendEvent(NPCEvents.ChibiSoldierCapturingTarget, _parent.runningBehaviour.ClosestTarget);
    }
	public void Exit() {_parent.runningBehaviour.Reset();}

	public void HandleEvent(NPCEvents evt, object data)
    {
        if(evt == NPCEvents.ChibiSoldierCapturingTarget)
        {
            _parent.capturingState.SetTarget((ChibiSoldierCaptureTarget)data);
            _parent.SetState(_parent.capturingState);
        }
    }
}
