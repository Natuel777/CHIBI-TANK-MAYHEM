using UnityEngine;

public class Mine : ShooteableObject
{
    private Vector3 _velocity;
    private const float _Gravity = -9.81f;
    public override float Gravity => _Gravity;
    private Rigidbody _rigidbody;

    private void Start()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }

    public override void ResetState()
    {
        base.ResetState();
        _rigidbody.isKinematic = false;
        _velocity = Vector3.zero;
    }

    public override void Shoot(Vector3 direction)
    {
        _velocity = direction * speed;
    }

    private void Update()
    {
        _velocity += new Vector3(0f, _Gravity, 0f) * Time.deltaTime;
        transform.position += _velocity * Time.deltaTime;
        currentLifetime -= Time.deltaTime;

        if(currentLifetime <= 0)
            CannonBulletFactory.Instance.Return(this);
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.TryGetComponent(out ChibiSoldierCaptureTarget _)) return;

        if(other.TryGetComponent(out CommonChibiSoldier commonChibiSoldier))
        {
            commonChibiSoldier.healthModel?.TakeDamage(initialDamage);
        }

        if(TryResolveService())
        {
            GenericPS ps = _PSFactory.Create(PSType.BoomText, transform.position + Vector3.up, Quaternion.identity);
            ps.Initialize();
        } 
        
        CannonBulletFactory.Instance.Return(this);
    }

    private void OnCollisionEnter(Collision other) 
    {
        Vector3 direction = (other.transform.position - transform.position).normalized;
        float forward = Vector3.Dot(transform.forward, direction);
        float right = Vector3.Dot(transform.right, direction);
        float up = Vector3.Dot(transform.up, direction);

        if(forward > 0.5f)
        {
            Debug.Log("Golpe desde ADELANTE");
            transform.rotation = Quaternion.Euler(0, 0, -90f);
        } 
    
        else if(forward < -0.5f)
        {
            Debug.Log("Golpe desde ATRÁS");
            transform.rotation = Quaternion.Euler(0, 0, 90f);
        } 
    
        else if(right > 0)
        {
            Debug.Log("Golpe desde la DERECHA");
            transform.rotation = Quaternion.Euler(-90f, 0, 0);
        }
    
        else if(right < 0)
        {
            Debug.Log("Golpe desde la IZQUIERDA");
            transform.rotation = Quaternion.Euler(90f, 0, 0);
        }

        else if(up > 0)
        {
            Debug.Log("Golpe desde ARRIBA");
            transform.rotation = Quaternion.Euler(0, 0, 180f);
        }
    
        else if(up < 0)
        {
            Debug.Log("Golpe desde ABAJO");
            transform.rotation = Quaternion.Euler(0, 0, 0f);
        }

        _rigidbody.isKinematic = true;
    }
}