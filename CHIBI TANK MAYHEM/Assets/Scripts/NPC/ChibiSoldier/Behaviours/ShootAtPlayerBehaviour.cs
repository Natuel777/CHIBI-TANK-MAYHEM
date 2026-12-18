using UnityEngine;

public class ShootAtPlayerBehaviour : IBehaviours, IServiceConsumer
{
    private Transform _target = null, _gunMuzzleTransform, _transform;
    private bool _active;
    private readonly float _initialShootInterval;
    private float _shootInterval;
    private const float _flockingDeadzone = 0.05f;
    private BulletType _currentBulletType = BulletType.CommonChibiSoldierBullet;
    private FlockingSteering _flocking;
    private TurretBulletFactory _turretBulletFactory;
    //private ArmAim _armAim; //ArmAim desactivado

    //Se dispara cada vez que el soldado suelta una bala (la usa la vista para reproducir la animación de disparo).
    public event System.Action OnShot;

    public ShootAtPlayerBehaviour(float initialShootInterval, Transform gunMuzzleTransform,
                                Transform t, LayerMask neighborLayerMask, float neighborDetectionRadius, 
                                float speed, float rotationSpeed)
                                //float speed, float rotationSpeed, ArmAim armAim) //ArmAim desactivado
    {
        _initialShootInterval = initialShootInterval;
        _shootInterval = initialShootInterval;
        _gunMuzzleTransform = gunMuzzleTransform;
        _transform = t;
        _flocking = new FlockingSteering(t, neighborLayerMask, neighborDetectionRadius, speed, rotationSpeed);
        //_armAim = armAim; //ArmAim desactivado
    }

    public void Active(bool value) {_active = value;}

    public void SetSpeed(float speed) => _flocking.SetSpeed(speed);

    public void ArtificialUpdate()
    {
        if(!_active) return;

        if(_target == null)
        {
            if(TargetSelection.target == null) TargetSelection.ChooseTarget();

            _target = TargetSelection.target;
            //_armAim.SetTarget(_target); //ArmAim desactivado
            TargetSelection.ClearTarget();
        } 
        
        Vector3 flockingForce = _flocking.CalculateFlockingForce(includeAlignment: false);
        Vector3 aimDirection = (_target.position - _transform.position).normalized;
        _flocking.RotateTowards(aimDirection);

        //La fuerza de separación/cohesión casi nunca da EXACTAMENTE cero aunque los vecinos ya estén
        //bien acomodados, siempre queda un resto mínimo. Antes se usaba .normalized, así que ese resto
        //(por chico que sea) se convertía en un paso a velocidad MÁXIMA cada frame, y como su dirección
        //cambia un poco de frame a frame, el bot vibraba en el lugar. Acá: si la fuerza es menor al
        //umbral, no se mueve; si no, se limita a magnitud 1 (en vez de normalizar) para que el paso sea
        //proporcional a cuánta corrección hace falta, no siempre a fondo.
        if(flockingForce.sqrMagnitude > _flockingDeadzone * _flockingDeadzone)
            _flocking.Move(Vector3.ClampMagnitude(flockingForce, 1f));

        ShootToTarget();
    }

    private void ShootToTarget()
    {
        if(_target == null) return;

        if(!TryResolveService()) return;

        if(_shootInterval > 0)
        {
            _shootInterval -= Time.deltaTime;
            return;
        }

        //El muzzle cuelga de un hueso del modelo (Fist.R_end) que se mueve con la animación: su forward
        //cambia en cada frame y la bala salía torcida. Por eso el muzzle sólo da el punto de salida y la
        //dirección va desde ahí hacia el target (el mismo que antes usaba ArmAim para el pitch).
        Vector3 shootDirection = _target.position - _gunMuzzleTransform.position;
        shootDirection = shootDirection.sqrMagnitude > 0.0001f ? shootDirection.normalized : _transform.forward;

        ShooteableObject bullet = _turretBulletFactory.Create(_currentBulletType, 
                                                                    _gunMuzzleTransform.position, 
                                                                    Quaternion.LookRotation(shootDirection));
        bullet.Shoot(shootDirection);
        _shootInterval = _initialShootInterval;
        OnShot?.Invoke();
    }

    public bool TryResolveService()
    {
        if(_turretBulletFactory != null) return true;

        return ServiceLocator.Instance.TryGet(out _turretBulletFactory);
    }
}