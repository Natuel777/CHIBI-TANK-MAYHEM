public class FiniteStateMachine
{
    public IState currentState;

	public void SetState(IState newState)
    {
    	currentState?.Exit();
    	currentState = newState;
    	currentState?.Enter();
		PlayerEvents.OnAnyStateChanged?.Invoke(); //Es null si nadie escucha (ej. ArmAim desactivado o tras ClearAll)
    }

	public void UpdateState() => currentState.Update();

	public void SendEvent(NPCEvents evt, object data = null) {currentState?.HandleEvent(evt, data);}
}
