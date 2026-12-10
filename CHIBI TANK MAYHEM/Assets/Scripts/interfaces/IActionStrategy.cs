using UnityEngine;
using System;

public interface IActionStrategy
{
    bool CanPerform {get;}
    bool Complete {get;}

    // Estas funciones son llamadas por la clase AgentAction. Se les agrega corchetes para hacerlas virtuales
    void ActionStart() 
    {
        // No-op
    }

    void ActionUpdate() 
    {
        // No-op
    }

    void ActionStop() 
    {
        // No-op
    }
}

public class IdleStrategy : IActionStrategy
{
    private readonly float _duration;
    private float _timer;

    public bool CanPerform => true; // El agente siempre puede realizar la acción de relajarse
    public bool Complete {get; private set;}

    public IdleStrategy(float duration)
    {
        _duration = duration;
    }

    public void ActionStart()
    {
        _timer = _duration;
        Complete = false;
    }

    public void ActionUpdate()
    {
        if(Complete) return;

        _timer -= Time.deltaTime;
        Complete = _timer <= 0f;
    }
}

#region Movement Strategies
public class WanderStrategy : IActionStrategy
{
    private readonly GoapAgent _agent;
    private readonly float _radius;

    public bool CanPerform => !Complete;
    public bool Complete => !_agent.HasPath && !_agent.PathPending;

    public WanderStrategy(GoapAgent agent, float radius)
    {
        _agent = agent;
        _radius = radius;
    }

    public void ActionStart() => _agent.SetRandomDestination(_radius);

    public void ActionStop() => _agent.ResetPath();
}

public class MoveStrategy : IActionStrategy
{
    private readonly GoapAgent _agent;
    private readonly Func<Vector3> _destination;

    public bool CanPerform => !Complete;
    public bool Complete => !_agent.HasPath && !_agent.PathPending;

    public MoveStrategy(GoapAgent agent, Func<Vector3> destination)
    {
        _agent = agent;
        _destination = destination;
    }

    //Llamamos al A* y le asignamos un destino
    public void ActionStart() => _agent.SetDestination(_destination());

    public void ActionStop() => _agent.ResetPath();
}
#endregion