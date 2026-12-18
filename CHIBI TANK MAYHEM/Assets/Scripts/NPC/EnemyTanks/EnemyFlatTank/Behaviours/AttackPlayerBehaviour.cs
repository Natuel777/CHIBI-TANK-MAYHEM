using UnityEngine;
using System;

public class AttackPlayerBehaviour : IActionStrategy
{
    public bool CanPerform => _attackSensor.IsTargetInRange;
    public bool Complete => !_attackSensor.IsTargetInRange;
    public bool Failed => false;

    private Sensor _attackSensor;
    private Transform _cannonMuzzle;
    private Func<Vector3> _target;
    private EnemyTankAimBehaviour _aim;
    private EnemyTankShootCannonBehaviour _shootCannon;

    public AttackPlayerBehaviour(Sensor attackSensor, Func<Vector3> target, Transform cannonMuzzle)
    {
        _attackSensor = attackSensor;
        _target = target;
        _cannonMuzzle = cannonMuzzle;
    }

    public AttackPlayerBehaviour SetAimBehaviourVariables(Transform headTransform,
                                float maxPitch,
                                float aimRotationSpeed, 
                                float minPitch, 
                                float aimTolerance)
    {
        //Con argumentos nombrados: todos son float y el compilador no avisa si se cruzan (antes maxPitch entraba como velocidad)
        _aim = new EnemyTankAimBehaviour(headTransform, _cannonMuzzle, _target,
                                aimRotationSpeed: aimRotationSpeed,
                                minPitch: minPitch,
                                maxPitch: maxPitch,
                                aimTolerance: aimTolerance);
        return this;
    }

    public AttackPlayerBehaviour SetShootCannonBehaviourVariables(float shootCooldown)
    {
        _shootCannon = new EnemyTankShootCannonBehaviour(_cannonMuzzle, shootCooldown);
        return this;
    }

    //Remote Config: el cooldown puede llegar después de armar la acción (el fetch es asíncrono).
    public void SetShootCooldown(float shootCooldown) => _shootCannon?.SetShootCooldown(shootCooldown);

    public void ActionStart()
    {
        _aim.Active(true);
        _shootCannon.Active(true);
    }

    public void ActionStop()
    {
        _aim.Active(false);
        _shootCannon.Active(false);
    }

    public void ActionUpdate()
    {
        _aim.ArtificialUpdate();

        //El cooldown del disparo corre siempre; solo dispara si el cañón ya apunta al objetivo
        _shootCannon.ArtificialUpdate(_aim.IsAimed);
    }
}