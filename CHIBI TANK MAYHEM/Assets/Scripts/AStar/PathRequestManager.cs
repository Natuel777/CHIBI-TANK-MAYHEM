using UnityEngine;
using System.Collections.Generic;
using System;
using System.Threading;

[DefaultExecutionOrder(-400)]
public class PathRequestManager : MonoBehaviour
{
    private static PathRequestManager _instance;
    private AStarPathfinder _pathfinder;
    private Grid _grid;
    private Queue<PathResult> _results = new Queue<PathResult>();

    #if UNITY_EDITOR
    private bool _agentRadiusWarned;
    #endif

    private void Awake()
    {
        _instance = this;
        ServiceLocator.Instance.Register<PathRequestManager>(this);
        _pathfinder = GetComponent<AStarPathfinder>();
        _grid = GetComponent<Grid>();
    }

    private void Update() 
    {
        if(_results.Count > 0)
        {
            int itemsInQueue = _results.Count;
            lock(_results)
            {
                for(int i = 0; i < itemsInQueue; i++)
                {
                    PathResult result = _results.Dequeue();
                    result.callback(result.path, result.success);
                }
            }

        }
    }

    public void RequestPath(PathRequest request)
    {
        #if UNITY_EDITOR
        if(request.agentRadius > _grid.MaxAgentRadius && !_agentRadiusWarned)
        {
            _agentRadiusWarned = true;
            Debug.LogWarning($"PathRequestManager: un agente pide radio {request.agentRadius:F2} m pero el mapa de holgura solo llega a {_grid.MaxAgentRadius:F2} m (Grid > Max Agent Radius). Los nodos entre esas dos distancias a un obstáculo se van a usar de más.", this);
        }
        #endif

        ThreadStart threadStart = delegate
        {
            _instance._pathfinder.FindPath(request, _instance.FinishProcessingPath);
        };
        threadStart.Invoke();
    }

    public bool TryGetRandomWalkablePoint(Vector3 center, float radius, out Vector3 point) => TryGetRandomWalkablePoint(center, radius, 0f, out point);

    public bool TryGetRandomWalkablePoint(Vector3 center, float radius, float agentRadius, out Vector3 point)
    {
        for(int i = 0; i < 5; i++)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * radius;
            Node node = _grid.NodeFromWorldPoint(center + new Vector3(offset.x, 0f, offset.y));

            if(!_grid.IsWalkableFor(node, agentRadius)) continue;

            point = node.worldPosition;
            return true;
        }

        point = center;
        return false;
    }

    public void FinishProcessingPath(PathResult result)
    {
        lock(_results)
            _results.Enqueue(result);
    }
}

public struct PathResult
{
    public Vector3[] path;
    public bool success; 
    public Action<Vector3[], bool> callback;
    public PathResult(Vector3[] path, bool success, Action<Vector3[], bool> callback)
    {
        this.path = path;
        this.success = success;
        this.callback = callback;
    }
}

public struct PathRequest
{
    public Vector3 pathStart, pathEnd;
    public float agentRadius; //radio (m) del agente: el A* solo usa nodos con al menos esa holgura libre alrededor
    public Action<Vector3[], bool> callback;
    public PathRequest(Vector3 pathStart, Vector3 pathEnd, Action<Vector3[], bool> callback) : this(pathStart, pathEnd, 0f, callback) { }

    public PathRequest(Vector3 pathStart, Vector3 pathEnd, float agentRadius, Action<Vector3[], bool> callback)
    {
        this.pathStart = pathStart;
        this.pathEnd = pathEnd;
        this.agentRadius = agentRadius;
        this.callback = callback;
    }
}
