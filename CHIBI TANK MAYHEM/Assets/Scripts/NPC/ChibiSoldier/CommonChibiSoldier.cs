using UnityEngine;

public class CommonChibiSoldier : ChibiSoldier
{
    #region Initialization
    private void Awake()
    {
        stateMachine = new FiniteStateMachine();

        //State Initialization
        idleState = new IdleState(this);
        runningState = new RunningState(this);
        capturingState = new CapturingState(this);

        //Behaviour Initialization
        idleBehaviour = new IdleBehaviour(StartCoroutine, settings.idleSearchTimer);
        runningBehaviour = new RunningBehaviour(transform, GameConfig.SoldierMoveSpeed, 
                                                        settings.rotationSpeed,
                                                        neighborLayerMask, 
                                                        settings.neighborDetectionRadius);
        healthModel = new ParticularHealthModel(GameConfig.SoldierMaxHealth, ChibiSoldierDeath);
        //armAim = new ArmAim(shoulderTransform, this, settings.rotationSpeed); //ArmAim desactivado
        soldierAnimation = new ChibiSoldierAnimation(animator);
        shootAtPlayerBehaviour = new ShootAtPlayerBehaviour(settings.gunFireCooldown, gunMuzzleTransform, 
                                                        transform, neighborLayerMask, 
                                                        settings.neighborDetectionRadius,
                                                        GameConfig.SoldierMoveSpeed, settings.rotationSpeed);
                                                        //settings.moveSpeed, settings.rotationSpeed, //ArmAim desactivado
                                                        //armAim);                                    //ArmAim desactivado
        shootAtPlayerBehaviour.OnShot += soldierAnimation.PlayShoot;
    }

    //Los soldados se reciclan con un pool: al sacarlos vuelven con la vida completa, no con la que tenían al morir.
    private void OnEnable()
    {
        healthModel?.ResetHealth();

        //El fetch de Remote Config es asíncrono: si los valores llegan con el soldado activo, Applied los actualiza; si llegaron
        //mientras estaba desactivado en el pool, se aplican al sacarlo.
        GameConfig.Applied += ApplyRemoteConfig;
        ApplyRemoteConfig();
    }

    private void OnDisable()
    {
        GameConfig.Applied -= ApplyRemoteConfig;
    }

    private void ApplyRemoteConfig()
    {
        healthModel?.SetMaxHealth(GameConfig.SoldierMaxHealth);
        runningBehaviour?.SetSpeed(GameConfig.SoldierMoveSpeed);
        shootAtPlayerBehaviour?.SetSpeed(GameConfig.SoldierMoveSpeed);
    }

    private void Start()
    {
        SetState(idleState);
    }
    #endregion

    private void Update()
    {
        stateMachine.UpdateState();
    }

    private void ChibiSoldierDeath()
    {
        if(!TryResolveService()) return;

        chibiSoldierFactory.Return(this);
        Debug.Log($"CommonChibiSoldier: {gameObject.name} returned to pool.");
    }

    #if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if(settings == null) return;

        //Visualiza el radio que usa RunningBehaviour.GetNeighbors() (Physics.OverlapSphere) para
        //detectar vecinos cercanos y calcular separación/alineación (flocking).
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, settings.neighborDetectionRadius);
    }
    #endif
}