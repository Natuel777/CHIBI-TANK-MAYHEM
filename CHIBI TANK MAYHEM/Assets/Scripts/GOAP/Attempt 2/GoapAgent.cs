using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public abstract class GoapAgent : MonoBehaviour, IServiceConsumer
{
    [Header("Sensors")]
    [SerializeField] protected Sensor chaseSensor;
    [SerializeField] protected Sensor attackSensor;

    [Header("Stats")]
    [SerializeField] protected float statsTimerCount = 2f;
    [SerializeField] protected float zoneDistanceThreshold = 15f;
    [SerializeField] protected Transform zoneDesignated;
    [SerializeField] private float _failedGoalCooldown = 3f;

    #region Model
    public ParticularHealthModel healthModel;
    #endregion

    protected Rigidbody rb;
    protected float timer;

    #region Goals
    protected AgentGoal lastGoal;
    protected AgentGoal currentGoal;
    public ActionPlan plan;
    private IGoapPlanner _planner;
    protected AgentAction currentAction;
    private readonly Dictionary<AgentGoal, float> _goalCooldowns = new Dictionary<AgentGoal, float>();

    protected Dictionary<Beliefs, AgentBeliefs> beliefs;
    protected BeliefFactory factory;
    public HashSet<AgentAction> actions;
    protected HashSet<AgentGoal> goals;
    #endregion

    #region A* Variables
    private PathRequestManager _aStarManager;
    public float speed = 5f, turnDistance = 5f;
    [SerializeField] private float _turnSpeed = 5f, _stoppingDistance = 2f;
    private SmoothPath _path;
    private Coroutine _followCoroutine; 
    public Transform target;
    public bool HasPath => _path != null;
    public bool PathPending { get; private set; }
    public bool PathFailed { get; private set; }
    private int _requestId;
    #endregion

    #region Initialization
    protected virtual void Awake() 
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        _planner = new GoapPlanner();
    }

    protected void Start() 
    {
        SetUpTimers();
        SetUpBeliefs();
        SetUpActions();
        SetUpGoals();
    }

    protected void OnEnable() 
    {
        chaseSensor.OnTargetChanged += HandleTargetChanged;
    }

    protected void OnDisable() 
    {
        chaseSensor.OnTargetChanged -= HandleTargetChanged;
        ResetPath();
    }

    protected void SetUpTimers() => timer = statsTimerCount;

    protected virtual void SetUpBeliefs()
    {
        beliefs = new Dictionary<Beliefs, AgentBeliefs>();
        factory = new BeliefFactory(this, beliefs);
        factory.AddBelief(Beliefs.None, () => false);
        factory.AddBelief(Beliefs.AgentIdle, () => !HasPath);
        factory.AddBelief(Beliefs.AgentMoving, () => HasPath);
        factory.AddLocationBelief(Beliefs.AgentIsOnZoneDesignated, zoneDistanceThreshold, zoneDesignated.position);
        factory.AddLocationBelief(Beliefs.AgentAtRestingPosition, 2f, zoneDesignated.position);
        factory.AddSensorBeliefs(Beliefs.PlayerInChaseRange, chaseSensor);
        factory.AddSensorBeliefs(Beliefs.PlayerInAttackRange, attackSensor);
    }

    protected virtual void SetUpActions()
    {
        actions = new HashSet<AgentAction>();
        actions.Add(new AgentAction.Builder(ActionName.Relax)
                                    // Quizás dsp poner un SO con los tiempos de cada strategy
                                    .WithStrategy(new IdleStrategy(5))
                                    .AddEffect(beliefs[Beliefs.None])
                                    .Build());
        actions.Add(new AgentAction.Builder(ActionName.Wander)
                                    .WithStrategy(new WanderStrategy(this, 10f))
                                    .AddEffect(beliefs[Beliefs.AgentMoving])
                                    .Build());
        actions.Add(new AgentAction.Builder(ActionName.MoveToRestingPosition)
                                    .WithStrategy(new MoveStrategy(this, () => zoneDesignated.position))
                                    .AddEffect(beliefs[Beliefs.AgentAtRestingPosition])
                                    .Build());

    }

    protected virtual void SetUpGoals()
    {
        goals = new HashSet<AgentGoal>();
        goals.Add(new AgentGoal.Builder(GoalName.ChillOut)
                                .WithPrority(1f)
                                .WithDesiredEffects(beliefs[Beliefs.None])
                                .Build());
        goals.Add(new AgentGoal.Builder(GoalName.Wander)
                                .WithPrority(1f)
                                .WithDesiredEffects(beliefs[Beliefs.AgentMoving])
                                .Build());
        
    }
    #endregion

    protected void Update() 
    {
        // Si no hay acción actual, calculamos un plan. De encontrarlo, comenzamos a ejecutar la primera acción del plan.
        if(currentAction == null)
        {
            #if UNITY_EDITOR
            Debug.Log("No current action, calculating plan...");
            #endif
            CalculatePlan();

            if(plan != null && plan.Actions.Count > 0)
            {
                currentGoal = plan.Goal;
                currentAction = plan.Actions.Pop();

                if(currentAction.Preconditions.All(b => b.Evaluate()))
                {
                    currentAction.ArtificialStart();

                    #if UNITY_EDITOR
                    Debug.Log($"Goal: {currentGoal.name}, with {plan.Actions.Count} actions in Plan. Current Action: {currentAction.Name}");
                    #endif
                }
                else
                {
                    currentAction = null;
                    currentGoal = null;
                    plan = null;
                }
            }
        }

        if(plan != null && currentAction != null)
        {
            currentAction.ArtificialUpdate(Time.deltaTime);

            if(currentAction.Complete)
            {
                if(currentAction.Failed && currentGoal != null)
                {
                    _goalCooldowns[currentGoal] = Time.time + _failedGoalCooldown;

                    #if UNITY_EDITOR
                    Debug.Log($"{currentAction.Name} failed (no path). Goal {currentGoal.name} on cooldown for {_failedGoalCooldown}s.");
                    #endif
                }

                #if UNITY_EDITOR
                Debug.Log($"{currentAction.Name} completed.");
                #endif
                currentAction.Stop();
                currentAction = null;

                if(plan.Actions.Count == 0)
                {
                    #if UNITY_EDITOR
                    Debug.Log("Plan Completed.");
                    #endif

                    lastGoal = currentGoal;
                    currentGoal = null;
                }
            }
        }

        #region Timer Calculation
        timer -= Time.deltaTime;

        if(timer > 0f) return;

        timer = statsTimerCount;
        UpdateStats();       
        #endregion

    }

    private void CalculatePlan()
    {
        float priority = currentGoal != null ? currentGoal.priority : 0f;
        HashSet<AgentGoal> goalsToCheck = new HashSet<AgentGoal>(goals.Where(g => !IsOnCooldown(g)));

        // Si hay un objetivo actual, solo consideramos objetivos con mayor prioridad que el actual.
        if(currentGoal != null)
            goalsToCheck = new HashSet<AgentGoal>(goalsToCheck.Where(g => g.priority > priority));

        ActionPlan potentialPlan = _planner.Plan(this, goalsToCheck, lastGoal);

        if(potentialPlan != null)
            plan = potentialPlan;
    }

    private bool IsOnCooldown(AgentGoal goal)
    {
        return _goalCooldowns.TryGetValue(goal, out float availableAt) && Time.time < availableAt;
    }

    protected virtual void UpdateStats()
    {
        // las stats de cada tanque
    }

    private bool InRangeOf(Vector3 position, float range)
    {
        float sqrDistance = (position - transform.position).sqrMagnitude;
        return sqrDistance < range * range;
    }

    protected void HandleTargetChanged()
    {
        #if UNITY_EDITOR
        Debug.Log("Target changed, clearing current goal and action");
        #endif

        // Force the agent to re-evaluate its goals and actions when the target changes
        currentAction?.Stop();
        currentGoal = null;
        currentAction = null;
        plan = null;
    }

    #region A*
    public void SetDestination(Vector3 destination)
    {
        PathFailed = false;

        if(!TryResolveService())
        {
            PathFailed = true;
            return;
        }

        int id = ++_requestId;
        PathPending = true;
        _aStarManager.RequestPath(new PathRequest(transform.position, destination,
            (waypoints, success) => OnPathFound(id, waypoints, success)));
    }

    public void SetRandomDestination(float radius)
    {
        PathFailed = false;

        if(!TryResolveService())
        {
            PathFailed = true;
            return;
        }

        if(_aStarManager.TryGetRandomWalkablePoint(transform.position, radius, out Vector3 point))
            SetDestination(point);

        else PathFailed = true;
    }

    public void ResetPath()
    {
        _requestId++;
        PathPending = false;
        PathFailed = false;
        StopFollowing();
    }

    protected void OnPathFound(int id, Vector3[] waypoints, bool success)
    {
        // El agente se desactivó o la acción se canceló mientras esperábamos el camino: se ignora el resultado.
        if(this == null || id != _requestId) return;

        PathPending = false;
        StopFollowing();

        if(!success)
        {
            PathFailed = true;
            return;
        }

        // Camino vacío: no hay nada que recorrer, el agente ya está en el destino.
        if(waypoints.Length == 0) return;

        // Actualizamos el path y llamamos a la corrutina que lo recorrerá.
        _path = new SmoothPath(waypoints, transform.position, turnDistance, _stoppingDistance);
        _followCoroutine = StartCoroutine(FollowPath());
    }

    protected void StopFollowing()
    {
        if(_followCoroutine == null) return;

        StopCoroutine(_followCoroutine);
        _followCoroutine = null;
        _path = null;
    }

    protected IEnumerator FollowPath()
    {
        bool followPath = true;
        int pathIndex = 0;
        OnFollowStart(_path.lookPoints[0]);
        float speedPercent = 1;
        float arrivalRadius = WaypointArrivalRadius;

        while(followPath)
        {
            Vector2 pos2D = new Vector2(transform.position.x, transform.position.z);

            // Si ya recorrió todos los nodos / lines, termina. Esto, en clases que hereden de GAgent, debería hacerse mediante
            // base.FollowPath()
            while(_path.turnBoundaries[pathIndex].HasCrossedLine(pos2D) || IsWithinArrivalRadius(pos2D, _path.lookPoints[pathIndex], arrivalRadius))
            {
                if(pathIndex == _path.finishLineIndex)
                {
                    followPath = false;
                    break;
                }
                
                else pathIndex++;
            }

            // Rotamos y movemos el agente hacia el nodo / line objetivo
            // Esto en realidad lo haran las clases que hereden de GAgent, con otra lógica aplicada
            if(followPath)
            {
                if(pathIndex >= _path.slowDownIndex && _stoppingDistance > 0)
                {
                    speedPercent = Mathf.Clamp01(_path.turnBoundaries[_path.finishLineIndex].DistanceFromPoint(pos2D) / _stoppingDistance); 

                    if(speedPercent < 0.01f) followPath = false;
                }
                    
                MoveAlongPath(_path.lookPoints[pathIndex], speedPercent);
            }

            yield return null;
        }

        _path = null;
        _followCoroutine = null;
    }

    // Radio de llegada (m, en el plano XZ): un nodo del camino se da por alcanzado si el agente queda a esta distancia, aunque no haya
    // cruzado su línea de giro. En el último nodo cierra el camino. Un agente grande o con física casi nunca clava la línea exacta y
    // se queda a centímetros, o gira en el lugar alrededor del nodo. 0 = desactivado (comportamiento clásico de línea de giro).
    protected virtual float WaypointArrivalRadius => 0f;

    private static bool IsWithinArrivalRadius(Vector2 position2D, Vector3 point, float radius)
    {
        if(radius <= 0f) return false;

        Vector2 delta = new Vector2(point.x, point.z) - position2D;
        return delta.sqrMagnitude <= radius * radius;
    }

    // Ganchos de FollowPath: las clases hijas pueden cambiar CÓMO se recorre el camino (por ejemplo, un tanque con física)
    // sin tocar la lógica de nodos y líneas de giro. Por defecto hacen lo de siempre: mirar y trasladar el transform.
    protected virtual void OnFollowStart(Vector3 firstPoint)
    {
        transform.LookAt(firstPoint);
    }

    protected virtual void MoveAlongPath(Vector3 lookPoint, float speedPercent)
    {
        Quaternion targetRotation = Quaternion.LookRotation(lookPoint - transform.position);
        transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, Time.deltaTime * _turnSpeed);
        transform.Translate(Vector3.forward * Time.deltaTime * speed * speedPercent, Space.Self);
    }

    #if UNITY_EDITOR
    protected void OnDrawGizmos() 
    {
        if(_path != null)
            _path.ArtificialOnDrawGizmos();
    }
    #endif

    public bool TryResolveService()
    {
        if(_aStarManager != null) return true;

        return ServiceLocator.Instance.TryGet(out _aStarManager);
    }
    #endregion
}