using System.Collections.Generic;

public enum ActionName 
{ 
    Relax,
    Wander,
    MoveToRestingPosition,
    ChasePlayer,
    AttackPlayer
}

public class AgentAction
{
    public ActionName Name;
    public float Cost;
    public bool Complete => _strategy.Complete;
    public bool Failed => _strategy.Failed;

    // Para que una acción pueda efectuarse, una serie de precondiciones debe cumplirse
    public HashSet<AgentBeliefs> Preconditions = new();
    public HashSet<AgentBeliefs> Effects = new();

    private IActionStrategy _strategy;

    private AgentAction(ActionName name)
    {
        Name = name;
    }

    public void ArtificialStart() => _strategy.ActionStart();

    public void ArtificialUpdate(float deltaTime)
    {
        if(!_strategy.CanPerform) return;

        _strategy.ActionUpdate();

        if(!_strategy.Complete) return;

        foreach(AgentBeliefs effect in Effects)
            effect.Evaluate();
    }

    public void Stop() => _strategy.ActionStop();

    public class Builder
    {
        private readonly AgentAction _action;

        public Builder(ActionName name)
        {
            _action = new AgentAction(name) {Cost = 1};
        }

        public Builder WithCost(float cost)
        {
            _action.Cost = cost;
            return this;
        }

        public Builder WithPreconditions(HashSet<AgentBeliefs> preconditions)
        {
            _action.Preconditions = preconditions;
            return this;
        }

        public Builder AddEffect(AgentBeliefs effect)
        {
            _action.Effects.Add(effect);
            return this;
        }

        public Builder WithStrategy(IActionStrategy strategy)
        {
            _action._strategy = strategy;
            return this;
        }

        public AgentAction Build() => _action;
    }
}
