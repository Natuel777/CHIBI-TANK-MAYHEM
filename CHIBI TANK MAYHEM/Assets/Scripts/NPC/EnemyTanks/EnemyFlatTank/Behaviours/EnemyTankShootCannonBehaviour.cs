using UnityEngine;

public class EnemyTankShootCannonBehaviour : IBehaviours, IServiceConsumer
{
    private bool _active;
    private Transform _cannonMuzzle;
    private BulletType _currentBulletType = BulletType.CommonCannonBullet;
    private CannonBulletFactory _cannonBulletFactory;
    private float _timer = 0f;
    private float _shootCooldown;

    public EnemyTankShootCannonBehaviour(Transform cannonMuzzle, float shootCooldown)
    {
        _shootCooldown = shootCooldown;
        _cannonMuzzle = cannonMuzzle;
    }

    public void SetShootCooldown(float shootCooldown) => _shootCooldown = shootCooldown;

    public void Active(bool value)
    {
        _active = value;
    }

    //aimed: el cañón ya apunta al objetivo (EnemyTankAimBehaviour.IsAimed). El cooldown baja siempre, apunte o no,
    //para que al terminar de apuntar pueda disparar enseguida si ya pasó el tiempo.
    public void ArtificialUpdate(bool aimed)
    {
        if(!_active) return;

        if(_timer > 0)
        {
            _timer -= Time.deltaTime;
            return;
        }

        if(aimed) Shoot();
    }

    private void Shoot()
    {
        if(!_active) return;

        if(!TryResolveService())
        {
            Debug.LogWarning("[EnemyTankShootCannonBehaviour]: Unable to resolve CannonBulletFactory service. Cannot shoot.");
            return;
        } 

        ShooteableObject bullet = _cannonBulletFactory.Create(_currentBulletType, _cannonMuzzle.position, _cannonMuzzle.rotation);
        bullet.Shoot(_cannonMuzzle.up);
        _timer = _shootCooldown;
    }

    public bool TryResolveService()
    {
        if(_cannonBulletFactory != null) return true;

        return ServiceLocator.Instance.TryGet(out _cannonBulletFactory);
    }
}