using UnityEngine;
using System;
using System.Collections.Generic;

public enum Beliefs
{
    None,
    AgentIdle,
    AgentMoving,
    AgentIsHealthy,
    AgentLowHealth,
    PlayerIsDead,

    #region Location Beliefs
    AgentIsOnZoneDesignated,
    AgentAtRestingPosition,
    #endregion

    #region Sensor Beliefs
    PlayerInChaseRange,
    PlayerInAttackRange,
    #endregion
}

public class AgentBeliefs
{
    public Beliefs Name {get;}
    private Func<bool> _condition = () => false;
    private Func<Vector3> _observedLocation = () => Vector3.zero;

    public Vector3 Location => _observedLocation();

    //Si la condición es verdadera, la acción ligada a esta creencia puede ser ejecutada.
    public bool Evaluate() => _condition();

    private AgentBeliefs(Beliefs name)
    {
        Name = name;
    }
    
    public sealed class Builder
    {
        private readonly AgentBeliefs _belief;

        public Builder(Beliefs name)
        {
            _belief = new AgentBeliefs(name);
        }

        public Builder WithConditions(Func<bool> condition)
        {
            // Al ser Builder una clase añidada a AgentBeliefs, podemos asignar valores a varaibles privadas de AgentBeliefs
            // Desde Builder
            _belief._condition = condition;
            return this;
        }

        public Builder WithLocation(Func<Vector3> location)
        {
            _belief._observedLocation = location;
            return this;
        }

        public AgentBeliefs Build() => _belief;
    }
}

public sealed class BeliefFactory
{
    private readonly GoapAgent _agent;

    private readonly Dictionary<Beliefs, AgentBeliefs> _beliefs;

    public BeliefFactory(GoapAgent agent, Dictionary<Beliefs, AgentBeliefs> beliefs)
    {
        _agent = agent;
        _beliefs = beliefs;
    }

    public void AddBelief(Beliefs key, Func<bool> condition = null)
    {
        if(condition != null)
        {
            _beliefs.Add(key, new AgentBeliefs.Builder(key).
                        WithConditions(condition).
                        Build());
        }

        else
        {
            _beliefs.Add(key, new AgentBeliefs.Builder(key).
                        Build());
        }
    }

    public void AddLocationBeliefTransform(Beliefs key, float distance, Transform locationCondition)
    {
        AddLocationBelief(key, distance, locationCondition.position);
    }

    public void AddLocationBelief(Beliefs key, float distance, Vector3 locationCondition)
    {
        _beliefs.Add(key, new AgentBeliefs.Builder(key).
                    WithConditions(() => InRangeOf(locationCondition, distance)).
                    WithLocation(() => locationCondition).
                    Build());
    }

    public void AddSensorBeliefs(Beliefs key, Sensor sensor)
    {
        _beliefs.Add(key, new AgentBeliefs.Builder(key).
                    WithConditions(() => sensor.IsTargetInRange).
                    WithLocation(() => sensor.TargetPosition).
                    Build());
    }

    private bool InRangeOf(Vector3 target, float range)
    {
        //En el plano XZ y desde el punto de navegación del agente: la altura del objeto o del tanque no tiene que achicar la zona
        Vector3 delta = target - _agent.NavigationPosition;
        delta.y = 0f;
        float sqrDistance = delta.sqrMagnitude;
        return sqrDistance < range * range;
    }
}