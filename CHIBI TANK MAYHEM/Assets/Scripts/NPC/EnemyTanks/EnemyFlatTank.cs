using UnityEngine;
using System.Collections.Generic;

public class EnemyFlatTank : GoapAgent
{
    [Header("Known Positions (Flat Tank)")]
    [SerializeField] private Transform _restingPosition;

    // Dsp poner en un SO
    [Header("Stats (Flat Tank)")]
    public float health = 100;
    [SerializeField] private float _chaseRepathInterval = 1f;
    
    private GameObject _target;
    private Vector3 _destination;

    protected override void SetUpBeliefs()
    {
        base.SetUpBeliefs();
        factory.AddBelief(Beliefs.AgentIsHealthy, () => health >= 50);
        factory.AddBelief(Beliefs.AgentLowHealth, () => health < 30);
    }

    protected override void SetUpActions()
    {
        base.SetUpActions();
        actions.Add(new AgentAction.Builder(ActionName.ChasePlayer)
                            .WithStrategy(new MoveStrategy(this, () => beliefs[Beliefs.PlayerInChaseRange].Location, _chaseRepathInterval, () => beliefs[Beliefs.PlayerInChaseRange].Evaluate()))
                            .WithPreconditions(new HashSet<AgentBeliefs> { beliefs[Beliefs.PlayerInChaseRange] })
                            .AddEffect(beliefs[Beliefs.PlayerInAttackRange])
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
}