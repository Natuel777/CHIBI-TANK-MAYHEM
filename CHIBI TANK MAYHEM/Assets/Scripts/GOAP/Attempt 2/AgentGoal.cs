using System.Collections.Generic;

public class AgentGoal
{
    public Beliefs name;
    public float priority;
    public HashSet<AgentBeliefs> DesiredEffects {get;} = new();

    private AgentGoal(Beliefs name)
    {
        this.name = name;
    }

    public class Builder
    {
        private readonly AgentGoal _goal;

        public Builder(Beliefs name)
        {
            _goal = new AgentGoal(name);
        }

        public Builder WithPrority(float priority)
        {
            _goal.priority = priority;
            return this;
        }

        public Builder WithDesiredEffects(AgentBeliefs effect)
        {
            _goal.DesiredEffects.Add(effect);
            return this;
        }

        public AgentGoal Build() => _goal;
    }
}
