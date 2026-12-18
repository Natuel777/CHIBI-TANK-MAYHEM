using UnityEngine;

public class CommonTurretBullet : ShooteableObject
{
    //Buffer compartido por todas las balas: el barrido corre en el hilo principal, una bala por vez.
    private static readonly RaycastHit[] _sweepHits = new RaycastHit[32];

    private Vector3 _direction;
    private SphereCollider _sphereCollider;
    private Quaternion ImpactRotation => Quaternion.LookRotation(-_direction);

    //La torreta del jugador toma el daño de Remote Config (turretBulletDamage), multiplicado por el power-up "Heavy Rounds" de la tienda. La bala del soldado usa este mismo script
    //pero con su propio prefab, así que conserva el initialDamage del prefab.
    private float Damage => bulletType == BulletType.CommonTurretBullet ? GameConfig.TurretBulletDamage * ShopEffects.TurretDamageMultiplier : initialDamage;

    private void Awake()
    {
        TryGetComponent(out _sphereCollider);
    }

    public override void Shoot(Vector3 direction)
    {
        _direction = direction;
    }

    private void Update()
    {
        float stepDistance = speed * Time.deltaTime;

        //Solo las balas del jugador (120 m/s) necesitan el barrido; las del soldado (40 m/s) siguen con el trigger.
        if(FiredByPlayer && TrySweepHit(stepDistance, out Collider hitCollider, out Vector3 hitPosition))
        {
            transform.position = hitPosition;
            ProcessHit(hitCollider);
            return;
        }

        transform.position += _direction * stepDistance;
        currentLifetime -= Time.deltaTime;

        if(currentLifetime <= 0)
            TurretBulletFactory.Instance.Return(this);
    }

    private void OnTriggerEnter(Collider other) => ProcessHit(other);

    //Barrido del trayecto de este frame. El trigger solo se evalúa en cada paso de física (0,02 s): a 120 m/s la
    //bala salta 2,4 m entre un chequeo y el siguiente y atraviesa colliders finos como el del soldado (~0,5 m).
    //Acá se barre el recorrido con una esfera del tamaño del collider de la bala y se devuelve el primer impacto.
    private bool TrySweepHit(float stepDistance, out Collider hitCollider, out Vector3 hitPosition)
    {
        hitCollider = null;
        hitPosition = transform.position;

        if(stepDistance <= 0f || _direction.sqrMagnitude < 0.0001f) return false;

        Vector3 direction = _direction.normalized;
        Vector3 scale = transform.lossyScale;
        float radius = _sphereCollider != null
            ? _sphereCollider.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))
            : 0f;

        int count = Physics.SphereCastNonAlloc(transform.position, radius, direction, _sweepHits,
                                               stepDistance, Physics.AllLayers, QueryTriggerInteraction.Collide);
        float closestDistance = float.MaxValue;

        for(int i = 0; i < count; i++)
        {
            RaycastHit hit = _sweepHits[i];

            if(hit.distance >= closestDistance) continue;

            //Igual que el trigger: la bala no tiene Rigidbody, así que Unity solo le genera OnTriggerEnter contra
            //colliders con Rigidbody. Sin este filtro el barrido frenaría la bala en paredes y zonas trigger que hoy ignora.
            if(hit.collider.attachedRigidbody == null) continue;

            //Las balas del jugador no tienen que chocar con su propio tanque (la torreta apuntando hacia abajo roza el casco).
            if(hit.collider.GetComponentInParent<Player>() != null) continue;

            closestDistance = hit.distance;
            hitCollider = hit.collider;
            hitPosition = transform.position + direction * hit.distance;
        }

        return hitCollider != null;
    }

    //Lógica de impacto compartida por el trigger y por el barrido de Update().
    private void ProcessHit(Collider other)
    {
        if(FiredByPlayer && other.GetComponentInParent<GoapAgent>() is GoapAgent agent)
        {
            agent.healthModel?.TakeDamage(Damage);

            if(TryResolveService())
            {
                GenericPS ps = _PSFactory.Create(PSType.MetalTurretBulletImpact, transform.position, ImpactRotation);
                ps.Initialize();
            }

            TurretBulletFactory.Instance.Return(this);
            return;
        }

        if(other.gameObject.CompareTag("TankBody"))
        {
            Player player = other.GetComponentInParent<Player>();
            
            if(player != null)
                player.healthModel?.BodyTakeDamage(Damage);

            if(TryResolveService())
            {
                GenericPS ps = _PSFactory.Create(PSType.MetalTurretBulletImpact, transform.position, ImpactRotation);
                ps.Initialize();
            }
        }

        else if(other.gameObject.CompareTag("TankHead"))
        {
            Player player = other.GetComponentInParent<Player>();
            
            if(player != null)
                player.healthModel?.HeadTakeDamage(Damage);

            if(TryResolveService())
            {
                GenericPS ps = _PSFactory.Create(PSType.MetalTurretBulletImpact, transform.position, ImpactRotation);
                ps.Initialize();
            }
        }

        else if(other.gameObject.CompareTag("TankTurret"))
        {
            Player player = other.GetComponentInParent<Player>();
            
            if(player != null)
                player.healthModel?.TurretTakeDamage(Damage);

            if(TryResolveService())
            {
                GenericPS ps = _PSFactory.Create(PSType.MetalTurretBulletImpact, transform.position, ImpactRotation);
                ps.Initialize();
            }
        }

        else if(other.gameObject.CompareTag("TankTrailLFT"))
        {
            Player player = other.GetComponentInParent<Player>();
            
            if(player != null)
                player.healthModel?.TrailLFTTakeDamage(Damage);

            if(TryResolveService())
            {
                GenericPS ps = _PSFactory.Create(PSType.MetalTurretBulletImpact, transform.position, ImpactRotation);
                ps.Initialize();
            }
        }

        else if(other.gameObject.CompareTag("TankTrailRGT"))
        {
            Player player = other.GetComponentInParent<Player>();
            
            if(player != null)
                player.healthModel?.TrailRGTTakeDamage(Damage);

            if(TryResolveService())
            {
                GenericPS ps = _PSFactory.Create(PSType.MetalTurretBulletImpact, transform.position, ImpactRotation);
                ps.Initialize();
            }
        }

        else if(other.TryGetComponent(out CommonChibiSoldier commonChibiSoldier))
        {
            commonChibiSoldier.healthModel?.TakeDamage(Damage);

            //El soldado no tiene barra de vida: sin esta partícula un impacto de 1 de daño sobre 100 de vida no se ve y parece que la bala no pega.
            if(TryResolveService())
            {
                GenericPS ps = _PSFactory.Create(PSType.WallTurretBulletImpact, transform.position, ImpactRotation);
                ps.Initialize();
            }
        }

        else if(TryResolveService())
        {
            GenericPS ps = _PSFactory.Create(PSType.WallTurretBulletImpact, GetSurfacePoint(other), ImpactRotation);
            ps.Initialize();
        }

        TurretBulletFactory.Instance.Return(this);
    }

    private Vector3 GetSurfacePoint(Collider other)
    {
        Vector3 direction = _direction.normalized;
        float lookBack = speed * Time.fixedDeltaTime * 2f;
        Ray ray = new Ray(transform.position - direction * lookBack, direction);

        if(other.Raycast(ray, out RaycastHit hit, lookBack * 2f))
            return hit.point;

        return transform.position;
    }
}