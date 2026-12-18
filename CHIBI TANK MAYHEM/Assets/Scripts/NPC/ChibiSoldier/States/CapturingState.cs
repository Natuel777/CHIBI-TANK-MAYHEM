using UnityEngine;

public class CapturingState : IState, IServiceConsumer
{
    private ChibiSoldier _parent;
    private ChibiSoldierCaptureTarget _target;
    private ICaptureParticipation _participation;

    public CapturingState(ChibiSoldier soldier)
    {
        _parent = soldier;
    }

    public void SetTarget(ChibiSoldierCaptureTarget target) {_target = target;}

    public void Enter()
    {
        if(!TryResolveService()) return;

        if(!_participation.TryJoin(_target, _parent))
        {
            _parent.SetState(_parent.runningState);
            return;
        }

        _parent.shootAtPlayerBehaviour.Active(true);
        _parent.soldierAnimation?.PlayIdle();
    }

	public void Update()
    {
        _parent.shootAtPlayerBehaviour.ArtificialUpdate();
        //_parent.armAim.ArtificialUpdate(); //ArmAim desactivado
    }

	public void Exit()
    {
        if(_participation == null) return;

        _participation.Leave(_target, _parent);
    }

	public void HandleEvent(NPCEvents evt, object data)
    {
        if(evt == NPCEvents.ChibiSoldierHasCapturedTarget)
            _parent.SetState(_parent.runningState);
    }

    public bool TryResolveService()
    {
        if(_participation != null) return true;

        return ServiceLocator.Instance.TryGet(out _participation);
    }
}
