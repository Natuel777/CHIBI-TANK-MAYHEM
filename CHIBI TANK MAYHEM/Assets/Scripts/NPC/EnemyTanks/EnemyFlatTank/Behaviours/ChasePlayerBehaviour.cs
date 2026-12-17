using System;
using UnityEngine;

//Estrategia de la acción ChasePlayer del tanque enemigo. Reemplaza a MoveStrategy en EnemyFlatTank (MoveStrategy queda en el
//proyecto, pero esta acción ya no la usa).
//
//Sigue pidiéndole el camino al A* propio a través del GoapAgent y lo vuelve a pedir cada _repathInterval segundos (el jugador
//se mueve). Lo que cambia es CÓMO se recorre ese camino: EnemyFlatTank engancha GoapAgent.FollowPath a EnemyTankMovement
//(MoveAlongPath), así que el tanque avanza con física y suspensión en vez de teletransportar el transform.
//
//Con MoveStrategy la acción terminaba cuando el camino llegaba al destino. Con un tanque físico eso no alcanza: el destino es la
//posición del jugador y su collider frena al enemigo antes de llegar, así que el camino no terminaría nunca. Por eso se puede pasar
//"arrived": una condición que da por cumplida la persecución (en EnemyFlatTank, que el jugador ya esté en rango de ataque, que es
//justo el efecto de la acción) aunque el camino siga abierto.
public class ChasePlayerBehaviour : IActionStrategy
{
    private readonly GoapAgent _agent;
    private readonly EnemyTankMovement _movement;
    private readonly Func<Vector3> _destination;   //hacia dónde ir: hoy la posición del jugador, pero puede ser cualquier punto que convenga más
    private readonly float _repathInterval;
    private readonly Func<bool> _canRepath;
    private readonly Func<bool> _arrived;
    private float _repathTimer;

    public bool CanPerform => !Complete;
    public bool Complete => (_arrived != null && _arrived()) || (!_agent.HasPath && !_agent.PathPending);
    public bool Failed => _agent.PathFailed;

    public ChasePlayerBehaviour(GoapAgent agent, EnemyTankMovement movement, Func<Vector3> destination,
                                float repathInterval = 0f, Func<bool> canRepath = null, Func<bool> arrived = null)
    {
        _agent = agent;
        _movement = movement;
        _destination = destination;
        _repathInterval = repathInterval;
        _canRepath = canRepath;
        _arrived = arrived;
    }

    public void ActionStart()
    {
        _repathTimer = _repathInterval;
        _agent.SetDestination(_destination());
    }

    public void ActionUpdate()
    {
        if(_repathInterval <= 0f) return;

        _repathTimer -= Time.deltaTime;

        if(_repathTimer > 0f) return;

        _repathTimer = _repathInterval;

        if(_canRepath != null && !_canRepath()) return;

        _agent.SetDestination(_destination());
    }

    public void ActionStop()
    {
        _agent.ResetPath();
        _movement.Stop(); //frena ya mismo, sin esperar a que se venza el fail-safe de EnemyTankMovement
    }
}
