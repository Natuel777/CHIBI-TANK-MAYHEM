using UnityEngine;
using System;

public class EnemyTankAimBehaviour : IBehaviours
{
    private bool _active = false;
    private Transform _headTransform, _cannonMuzzle;
    private Func<Vector3> _targetPosition;
    private float _aimRotationSpeed, _minPitch, _maxPitch, _aimTolerance;

    public Vector3 AimTargetPoint { get; private set; }
    public bool IsAimed { get; private set; }

    public EnemyTankAimBehaviour(Transform headTransform, Transform cannonMuzzle,
                                 Func<Vector3> targetPosition,
                                 float aimRotationSpeed, float minPitch, float maxPitch,
                                 float aimTolerance)
    {
        _headTransform = headTransform;
        _cannonMuzzle = cannonMuzzle;
        _targetPosition = targetPosition;
        _aimRotationSpeed = aimRotationSpeed;
        _minPitch = minPitch;
        _maxPitch = maxPitch;
        _aimTolerance = aimTolerance;
    }

    public void Active(bool value)
    {
        _active = value;

        if(!value) IsAimed = false;
    }

    public void ArtificialUpdate()
    {
        if(!_active) return;

        AimTargetPoint = _targetPosition();
        Vector3 direction = AimTargetPoint - _headTransform.position;

        // Aplicamos la rotación si la magnitud del vector dirección es mayor a 0.001f
        if(direction.sqrMagnitude > 0.001f)
        {
            direction = AimMath.ClampPitch(direction, _minPitch, _maxPitch);
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            _headTransform.rotation = Quaternion.RotateTowards(_headTransform.rotation,
                                                               targetRotation,
                                                               _aimRotationSpeed * Time.deltaTime);
        }

        Vector3 toTarget = AimTargetPoint - _cannonMuzzle.position;
        IsAimed = Vector3.Angle(_cannonMuzzle.up, toTarget) <= _aimTolerance;

        // Se puede incorporar un raycast para verificar si hay tiro libre
    }
}
