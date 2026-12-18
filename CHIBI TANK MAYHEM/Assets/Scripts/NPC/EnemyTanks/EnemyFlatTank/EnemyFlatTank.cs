using UnityEngine;
using System.Collections.Generic;

public class EnemyFlatTank : GoapAgent
{
    [SerializeField] private EnemyFlatTanksSettingsSO _data;

    [Header("Known Positions (Flat Tank)")]
    [SerializeField] private Transform _restingPosition;

    [Header("Stats (Flat Tank)")]
    [SerializeField] private Transform _headTransform;
    [SerializeField] private Transform _cannonMuzzle;

    [Header("Movement (Flat Tank)")]
    [SerializeField] private Transform _meshTransform;
    [SerializeField] private Transform[] _suspensionPoints;
    [SerializeField] private LayerMask _groundMask = ~0;

    [Header("View (Flat Tank)")]
    [SerializeField] private Animator _animator;
    
    private GameObject _target;
    private Vector3 _destination;
    private IGameManager _gameManager;
    private EnemyTankMovement _movement;
    private TankMovementAnimation _trackAnimation;
    private AttackPlayerBehaviour _attackBehaviour;

    protected override void Awake() 
    {
        base.Awake();
        healthModel = new ParticularHealthModel(GameConfig.EnemyTankHealth, FlatTankDeathSequence);

        //El fetch de Remote Config es asíncrono: si los valores del servidor llegan después de este Awake, ApplyRemoteConfig los actualiza.
        GameConfig.Applied += ApplyRemoteConfig;
    }

    private void ApplyRemoteConfig()
    {
        healthModel?.SetMaxHealth(GameConfig.EnemyTankHealth);
        _attackBehaviour?.SetShootCooldown(GameConfig.EnemyTankShootCooldown);
    }

    private void OnDestroy() => GameConfig.Applied -= ApplyRemoteConfig;

    protected override void SetUpBeliefs()
    {
        base.SetUpBeliefs();
        factory.AddBelief(Beliefs.AgentIsHealthy, () => GameConfig.EnemyTankHealth >= 50);
        factory.AddBelief(Beliefs.AgentLowHealth, () => GameConfig.EnemyTankHealth < 30);
        factory.AddBelief(Beliefs.PlayerIsDead, IsPlayerDead);
    }

    protected override void SetUpActions()
    {
        _movement = new EnemyTankMovement(transform, _meshTransform, _suspensionPoints, rb, _groundMask, _data);

        //Sin Animator asignado (modelo sin esqueleto animado) no hay vista de orugas que crear, igual que en Player
        if(_animator != null)
            _trackAnimation = new TankMovementAnimation(_animator, _movement, _data.trackSurfaceSpeed, _data.trackHalfGauge,
                                                        _data.trackDirectionDamping, _data.trackSpeedDamping);
        base.SetUpActions();
        actions.Add(new AgentAction.Builder(ActionName.ChasePlayer)
                            .WithStrategy(new ChasePlayerBehaviour(this, _movement, 
                                            () => beliefs[Beliefs.PlayerInChaseRange].Location, 
                                            _data.chaseRepathInterval, 
                                            canRepath: () => beliefs[Beliefs.PlayerInChaseRange].Evaluate(),
                                            arrived: () => beliefs[Beliefs.PlayerInAttackRange].Evaluate()))
                            .WithPreconditions(new HashSet<AgentBeliefs> { beliefs[Beliefs.PlayerInChaseRange] })
                            .AddEffect(beliefs[Beliefs.PlayerInAttackRange])
                            .Build());
        actions.Add(new AgentAction.Builder(ActionName.AttackPlayer)
                            .WithStrategy(_attackBehaviour = new AttackPlayerBehaviour(attackSensor, 
                                            () => beliefs[Beliefs.PlayerInAttackRange].Location,
                                            _cannonMuzzle)
                                            .SetAimBehaviourVariables(_headTransform,
                                                                    _data.maxPitch,
                                                                    _data.aimRotationSpeed, 
                                                                    _data.minPitch, 
                                                                    _data.aimTolerance)
                                            .SetShootCannonBehaviourVariables(GameConfig.EnemyTankShootCooldown))
                            .WithPreconditions(new HashSet<AgentBeliefs> {beliefs[Beliefs.PlayerInAttackRange]})
                            .AddEffect(beliefs[Beliefs.PlayerIsDead])
                            .Build());
    }

    protected override void SetUpGoals()
    {
        base.SetUpGoals();
        goals.Add(new AgentGoal.Builder(GoalName.KeepAgentHealthy)
                                .WithPrority(2f)
                                .WithDesiredEffects(beliefs[Beliefs.AgentAtRestingPosition])
                                .Build());
        goals.Add(new AgentGoal.Builder(GoalName.DestroyPlayer)
                                .WithPrority(3f)
                                .WithDesiredEffects(beliefs[Beliefs.PlayerIsDead])
                                .Build());
    }

    private void FixedUpdate() => _movement?.ArtificialFixedUpdate();

    protected override float WaypointArrivalRadius => _data.waypointArrivalRadius;

    protected override float DestinationArrivalRadius => _data.destinationArrivalRadius;

    protected override float PathClearanceMargin => _data.pathClearanceMargin;

    //El tanque gira sobre su centro de masa, no sobre el pivote del modelo (que queda atrás). Navegar desde el centro de masa evita que, al
    //pivotar en el lugar, el punto que guía describa un círculo alrededor del nodo (el "vuelta y vuelta")
    public override Vector3 NavigationPosition => rb != null ? rb.worldCenterOfMass : transform.position;

    private void LateUpdate() => _trackAnimation?.ArtificialUpdate();

    //Ganchos de GoapAgent.FollowPath: el camino del A* se recorre con EnemyTankMovement en vez de teletransportar el transform
    protected override void OnFollowStart(Vector3 firstPoint)
    {
        //Nada: el LookAt de la base le cambiaría la rotación de golpe al Rigidbody en cada repath. El tanque gira solo, con Drive()
    }

    protected override void MoveAlongPath(Vector3 lookPoint, float speedPercent) => _movement?.Drive(lookPoint, speedPercent);

    private bool IsPlayerDead()
    {
        if(_gameManager == null && !ServiceLocator.Instance.TryGetOptional(out _gameManager)) return false;

        return _gameManager.PlayerIsAlreadyDead;
    }

    private void FlatTankDeathSequence()
    {
        //Despawn: al desactivarse, GoapAgent.OnDisable cancela el camino pendiente y desuscribe el sensor, y dejan de correr Update y las corrutinas.
        gameObject.SetActive(false);
    }
}