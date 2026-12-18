using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class BoomExplosionTrigger : ShooteableObject
{
    private Collider _impactCollider = null;
    private float _sphereColliderRadius;
    private CannonBulletFactory _cannonBulletFactory;

    private void Awake() 
    {
        _sphereColliderRadius = GetComponent<SphereCollider>().radius;
    }

    //bulletType es un campo de ShooteableObject (no se puede sobrescribir): su valor por defecto se pone acá. Unity llama a Reset() al agregar el
    //componente en el Inspector y deja el valor guardado en el prefab, que es lo que lee CannonBulletFactory (prefab.BulletType) para registrar la bala.
    private void Reset() => bulletType = BulletType.BoomExplosionTrigger;

    public void Initialize(Collider impactCollider)
    {
        _impactCollider = impactCollider;
    }

    private void Update() 
    {
        currentLifetime -= Time.deltaTime;

        if(currentLifetime <= 0)
            Return();
    }

    private void OnTriggerEnter(Collider other) 
    {
        if(other == _impactCollider) return;

        float sqrDistance = (other.transform.position - transform.position).sqrMagnitude;
        float halfRadius = _sphereColliderRadius * 0.5f;

        if(sqrDistance <= halfRadius)
        {
            if(FiredByPlayer && other.TryGetComponent<GoapAgent>(out GoapAgent agent))
                agent.healthModel?.TakeDamage(80f);
            
            if(other.TryGetComponent<IHealthModelOwner>(out IHealthModelOwner npc))
                npc.healthModel?.TakeDamage(10000f);
        }

        else
        {
            if(FiredByPlayer && other.TryGetComponent<GoapAgent>(out GoapAgent agent))
                agent.healthModel?.TakeDamage(30f);
            
            if(other.TryGetComponent<IHealthModelOwner>(out IHealthModelOwner npc))
                npc.healthModel?.TakeDamage(90f);
        }
    }

    private void Return()
    {
        if(TryResolveBF())
            _cannonBulletFactory.Return(this);
        
        else
            CannonBulletFactory.Instance.Return(this); 
    }

    public bool TryResolveBF()
    {
        if(_cannonBulletFactory != null) return true;

        return ServiceLocator.Instance.TryGet(out _cannonBulletFactory);
    }
}