using System;

public interface IState
{
    void Enter();
	void Update();
	void Exit();
	void HandleEvent(NPCEvents evt, object data);
}

public enum NPCEvents
{
    ChibiSoldierFoundTarget,
	ChibiSoldierHasCapturedTarget,
	ChibiSoldierCapturingTarget,
	OnChibiSoldierTargetCaptured
}

public static class PlayerEvents
{
	public static Action PlayerTankDeath;
	public static Action<float> PlayerTankBodyTakesDamage;
	public static Action<float> PlayerTankHeadTakesDamage;
	public static Action<float> PlayerTankTurretTakesDamage;
	public static Action<float> PlayerTankTrailLFTTakesDamage;
	public static Action<float> PlayerTankTrailRGTTakesDamage;
	public static Action PlayerTankTurretDestroyed;
	public static Action PlayerTankTrailLFTDestroyed;
	public static Action PlayerTankTrailRGTDestroyed;
	public static Action<float> PlayerTankBodyHeals;
	public static Action<float> PlayerTankHeadHeals;
	public static Action<float> PlayerTankTurretHeals;
	public static Action<float> PlayerTankTrailLFTHeals;
	public static Action<float> PlayerTankTrailRGTHeals;

	#region NPCs
	public static Action OnAnyStateChanged;
	#endregion

	// Son Action estáticos: al cambiar de escena conservan los suscriptores de la partida anterior
	// (TankHealthModel, PlayerHealthBar, LevelTimer, GameManager...) y la próxima partida los arrastraría.
	// Se limpian al salir del nivel hacia el menú.
	public static void ClearAll()
	{
		PlayerTankDeath = null;
		PlayerTankBodyTakesDamage = null;
		PlayerTankHeadTakesDamage = null;
		PlayerTankTurretTakesDamage = null;
		PlayerTankTrailLFTTakesDamage = null;
		PlayerTankTrailRGTTakesDamage = null;
		PlayerTankTurretDestroyed = null;
		PlayerTankTrailLFTDestroyed = null;
		PlayerTankTrailRGTDestroyed = null;
		PlayerTankBodyHeals = null;
		PlayerTankHeadHeals = null;
		PlayerTankTurretHeals = null;
		PlayerTankTrailLFTHeals = null;
		PlayerTankTrailRGTHeals = null;
		OnAnyStateChanged = null;
	}
}