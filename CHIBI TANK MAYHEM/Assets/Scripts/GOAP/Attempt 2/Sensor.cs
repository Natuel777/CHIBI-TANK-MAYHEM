using UnityEngine;
using System;

// Si bien acá se requiere un Sphere Collider, en realidad puede ser cualquier tipo de collider
[RequireComponent(typeof(SphereCollider))]
public class Sensor : MonoBehaviour
{
    [SerializeField] private float _detectionRadius = 5f;
    [SerializeField] private LayerMask _targetLayers;

    //Cambiar tipo de collider a voluntad
    private SphereCollider _collider;
    private GameObject _target;

    public event Action OnTargetChanged = delegate {};

    public Vector3 TargetPosition => _target? _target.transform.position : Vector3.zero;
    public bool IsTargetInRange => TargetPosition != Vector3.zero;

    private void Awake() 
    {
        _collider = GetComponent<SphereCollider>();
        _collider.isTrigger = true;
        _collider.radius = _detectionRadius;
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
        GameObject previousTarget = _target;
        _target = target;

        if(IsTargetInRange && _target != previousTarget)
            OnTargetChanged.Invoke();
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
