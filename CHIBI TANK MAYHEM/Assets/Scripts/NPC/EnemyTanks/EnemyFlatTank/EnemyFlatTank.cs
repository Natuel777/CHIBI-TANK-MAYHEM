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
    
    private GameObject _target;
    private Vector3 _destination;
    private IGameManager _gameManager;
    private EnemyTankMovement _movement;

    protected override void SetUpBeliefs()
    {
        base.SetUpBeliefs();
        factory.AddBelief(Beliefs.AgentIsHealthy, () => _data.health >= 50);
        factory.AddBelief(Beliefs.AgentLowHealth, () => _data.health < 30);
        factory.AddBelief(Beliefs.PlayerIsDead, IsPlayerDead);
    }

    protected override void SetUpActions()
    {
        _movement = new EnemyTankMovement(transform, _meshTransform, _suspensionPoints, rb, _groundMask, _data);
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
                            .WithStrategy(new AttackPlayerBehaviour(attackSensor, 
                                            () => beliefs[Beliefs.PlayerInAttackRange].Location,
                                            _cannonMuzzle)
                                            .SetAimBehaviourVariables(_headTransform,
                                                                    _data.maxPitch,
                                                                    _data.aimRotationSpeed, 
                                                                    _data.minPitch, 
                                                                    _data.aimTolerance)
                                            .SetShootCannonBehaviourVariables(_data.shootCooldown))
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
}