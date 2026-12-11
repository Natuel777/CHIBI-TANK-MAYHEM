using UnityEngine;
using System;

// Si bien acá se requiere un Sphere Collider, en realidad puede ser cualquier tipo de collider
[RequireComponent(typeof(SphereCollider))]
public class Sensor : MonoBehaviour
{
    [SerializeField] private float _detectionRadius = 5f;
    [SerializeField] private LayerMask _targetLayers;

    [Tooltip("Timer that revaluates what is within the bound of the Sensor's collider")]
    [SerializeField] private float _timerInterval = 1f;

    //Cambiar tipo de collider a voluntad
    private SphereCollider _collider;
    private GameObject _target;
    private Vector3 _targetLastKnownPosition;
    private float _timer;

    public event Action OnTargetChanged = delegate {};

    public Vector3 TargetPosition => _target? _target.transform.position : Vector3.zero;
    public bool IsTargetInRange => TargetPosition != Vector3.zero;

    private void Awake() 
    {
        _collider = GetComponent<SphereCollider>();
        _collider.isTrigger = true;
        _collider.radius = _detectionRadius;
    }

    private void Start() 
    {
        _timer = _timerInterval; 
    }

    private void Update()
    {
        _timer -= Time.deltaTime;

        if(_timer > 0f) return;

        _timer = _timerInterval;
        UpdateTargetPosition(_target);
    }

    private void OnTriggerEnter(Collider other) 
    {
        if(!IsTarget(other)) return;

        UpdateTargetPosition(other.gameObject);
    }

    private void OnTriggerExit(Collider other) 
    {
        if(!IsTarget(other)) return;

        UpdateTargetPosition();
    }

    private bool IsTarget(Collider other) => !other.isTrigger && (_targetLayers.value & (1 << other.gameObject.layer)) != 0;

    private void UpdateTargetPosition(GameObject target = null)
    {
        _target = target;

        if(IsTargetInRange && (_targetLastKnownPosition != TargetPosition || _targetLastKnownPosition != Vector3.zero))
        {
            _targetLastKnownPosition = TargetPosition;
            OnTargetChanged.Invoke();
        }
    }

    #if UNITY_EDITOR
    private void OnDrawGizmos() 
    {
        Gizmos.color = IsTargetInRange ? Color.red : Color.green;

        //Acá cambia el método dependiendo de que collider estemos utilizando
        Gizmos.DrawWireSphere(transform.position, _detectionRadius);
    }
    #endif
}
