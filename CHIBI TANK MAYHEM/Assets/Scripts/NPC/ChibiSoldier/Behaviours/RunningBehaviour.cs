using UnityEngine;

public class RunningBehaviour : IBehaviours, IServiceConsumer
{
    private bool _active, _targetFound = false;
    private Transform _transform;
    private ChibiSoldierCaptureTarget _closestTarget;
    private FlockingSteering _flocking;
    private ICaptureTargetFinder _finder;
    public bool hasReachedTarget = false;
    public ChibiSoldierCaptureTarget ClosestTarget => _closestTarget;

    public RunningBehaviour(Transform t, float speed, float rotationSpeed, LayerMask neighborLayerMask, float neighborDetectionRadius)
    {
        _transform = t;
        _flocking = new FlockingSteering(t, neighborLayerMask, neighborDetectionRadius, speed, rotationSpeed);
    }

    public void Active(bool value) {_active = value;}

    public void SetSpeed(float speed) => _flocking.SetSpeed(speed);

    public void ArtificialUpdate()
    {
        if(!_active) return;

        if(_targetFound && !_finder.IsCapturable(_closestTarget))
        {
            _targetFound = false;
            _closestTarget = null;
        }

        if(!_targetFound) FindClosestTarget();

        if(_closestTarget == null) return;

        Vector3 direction = VectorMinusVector(_closestTarget.transform.position, _transform.position).normalized;
        Vector3 combinedDirection = (direction + _flocking.CalculateFlockingForce()).normalized;

        _flocking.RotateTowards(direction);
        _flocking.Move(combinedDirection);
        CheckDistanceToTarget();
    }

    private void FindClosestTarget()
    {
        if(!TryResolveService()) return;

        if(!_finder.TryGetClosestCapturable(_transform.position, out ChibiSoldierCaptureTarget target)) return;

        _closestTarget = target;
        _targetFound = true;
    }

    private void CheckDistanceToTarget()
    {
        float distance = VectorMinusVector(_closestTarget.transform.position, _transform.position).magnitude;

        if(distance <= _finder.CaptureDistance)
            hasReachedTarget = true;
    }

    private Vector3 VectorMinusVector(Vector3 pos1, Vector3 pos2) => (pos1 - pos2);

    public void Reset()
    {
        _active = false;
        _targetFound = false;
        _closestTarget = null;
        hasReachedTarget = false;
    }

    //Lazy en vez de resolverse una sola vez en el constructor: si el Awake() de este NPC corre
    //antes que el del LevelManager, ServiceLocator todavía no tiene nada registrado. Reintentando acá
    //(que se llama todos los frames hasta encontrar target) el service termina apareciendo apenas
    //el LevelManager haga su Awake, sin depender de en qué orden Unity llame a los Awake de cada objeto.
    public bool TryResolveService()
    {
        if(_finder != null) return true;

        return ServiceLocator.Instance.TryGet(out _finder);
    }
}