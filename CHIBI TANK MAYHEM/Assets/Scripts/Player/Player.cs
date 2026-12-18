using UnityEngine;

public class Player : MonoBehaviour, IPlayer
{
    [SerializeField] private PlayerSettingsSO _playerSettings;
    [SerializeField] private Transform _cannonMuzzleTransform, _turretMuzzleTransform;
    [SerializeField] private Transform _tankHeadTransform, _turretTransform;
    [SerializeField] private Transform[] _secondaryTurretMuzzleTransforms;
    [SerializeField] private Transform _meshTransform;

    [Tooltip("Anclajes de la suspensión: 6 empties en el fondo del chasis, sobre las orugas (frente/medio/atrás x izquierda/derecha). Desde cada uno sale un raycast hacia abajo que sostiene esa esquina del tanque.")]
    [SerializeField] private Transform[] _suspensionPoints;

    [SerializeField] private LayerMask _crosshairRaycastMask = ~0, _cameraRaycastMask = ~0;
    [SerializeField] private LayerMask _groundMask = ~0;
    [SerializeField] private Transform[] _tankDamageablePoints;

    [Header("View")]
    [SerializeField] private IMesh _tankMesh;
    [SerializeField] private Animator _animator;

    private bool _movementCanceledOnCollisionForward = false, _movementCanceledOnCollisionBack = false;
    private bool _playerIsDead = false;

    #region Model
    public PlayerMovement playerMovement;
    public PlayerShoot playerShoot;
    public PlayerAim playerAim;
    public PlayerTurretAim playerTurretAim;
    public PlayerTurretShoot playerTurretShoot;
    public TankHealthModel healthModel;
    public PlayerCollision playerCollision;
    #endregion

    #region View
    public TankMovementAnimation tankMovementAnimation;
    #endregion

    #region Getters
    public Transform[] TankDamageablePoints => _tankDamageablePoints;
    public bool MovementCanceledOnCollisionForward => _movementCanceledOnCollisionForward;
    public bool MovementCanceledOnCollisionBack => _movementCanceledOnCollisionBack;
    public bool PlayerIsDead => _playerIsDead;
    public PlayerSettingsSO Settings => _playerSettings;
    #endregion
  
    #region Initialization
    private void Awake()
    {
        ServiceLocator.Instance.Register<IPlayer>(this);
        Rigidbody rb = GetComponent<Rigidbody>();
        playerMovement = new PlayerMovement(transform,
                                            _meshTransform,
                                            _suspensionPoints,
                                            rb,
                                            GameConfig.PlayerMaxSpeed,
                                            _playerSettings.acceleration,
                                            _playerSettings.deceleration,
                                            _playerSettings.maxTurnRate,
                                            _playerSettings.turnAcceleration,
                                            _playerSettings.pitchTiltAmount,
                                            _playerSettings.pitchTiltSmoothTime,
                                            _playerSettings.suspensionRestLength,
                                            _playerSettings.suspensionStrength,
                                            _playerSettings.suspensionDampingRatio,
                                            _playerSettings.groundNormalSmoothing,
                                            _playerSettings.maxDepenetrationVelocitym,
                                            _groundMask,
                                            _playerSettings.centerOfMassOffset);
        playerShoot = new PlayerShoot(_cannonMuzzleTransform, GameConfig.PlayerCannonCooldown);
        playerAim = new PlayerAim(_tankHeadTransform,
                                _playerSettings.aimRotationSpeed,
                                Camera.main, _cannonMuzzleTransform,
                                _crosshairRaycastMask,
                                _cameraRaycastMask,
                                _playerSettings.minTankHeadPitch,
                                _playerSettings.maxTankHeadPitch);
        playerTurretShoot = new PlayerTurretShoot(_turretMuzzleTransform,
                                                transform,
                                                _playerSettings.turretFireRate,
                                                _playerSettings.turretFireCooldown,
                                                _playerSettings.secondaryTurretFireRate,
                                                _playerSettings.secondaryTurretFireCooldown,
                                                _playerSettings.minSecondaryTurretPitch,
                                                _playerSettings.maxSecondaryTurretPitch,
                                                _playerSettings.secondaryTurretsCanAim,
                                                _playerSettings.minSecondaryTurretYaw,
                                                _playerSettings.maxSecondaryTurretYaw);

        if(_playerSettings.tankTurretFollowsCamera)
            playerTurretAim = new PlayerTurretAim(_turretTransform,
                                                _turretMuzzleTransform,
                                                _playerSettings.turretRotationSpeed,
                                                _playerSettings.minTurretPitch,
                                                _playerSettings.maxTurretPitch,
                                                _crosshairRaycastMask);
        
        TargetSelection.Initialize(TankDamageablePoints);
        playerCollision = new PlayerCollision(rb, _playerSettings.movementCancelationThreshold);
        
        if(TryGetComponent(out IMesh _tankMesh))
            _tankMesh.Initialize();

        //Skin comprada y equipada en la tienda (SaveService). Sin skin equipada no hace nada.
        ShopEffects.ApplySkin(transform);

        //Los tanques sin esqueleto animado dejan _animator vacío: sin Animator no hay vista que crear.
        if(_animator != null)
            tankMovementAnimation = new TankMovementAnimation(_animator,
                                                            playerMovement,
                                                            _playerSettings.trackSurfaceSpeed,
                                                            _playerSettings.trackHalfGauge,
                                                            _playerSettings._directionDamping,
                                                            _playerSettings._speedDamping);

        //El fetch de Remote Config es asíncrono: acá se construye el modelo con lo que haya en GameConfig en este momento
        //(respaldo o valores ya cargados) y, si los del servidor llegan después, ApplyRemoteConfig los actualiza.
        GameConfig.Applied += ApplyRemoteConfig;
    }

    private void ApplyRemoteConfig()
    {
        playerMovement.SetMaxSpeed(GameConfig.PlayerMaxSpeed);
        playerShoot.SetShootCooldown(GameConfig.PlayerCannonCooldown);
    }

    private void Start()
    {
        //Power-up "Reinforced Armor" de la tienda: multiplica la vida máxima de todas las partes (x1 si no está comprado).
        float armor = ShopEffects.HealthMultiplier;
        healthModel = new TankHealthModel(_playerSettings.bodyMaxHealth * armor,
                                            _playerSettings.headMaxHealth * armor,
                                            _playerSettings.turretMaxHealth * armor,
                                            _playerSettings.trailLFTMaxHealth * armor,
                                            _playerSettings.trailRGTMaxHealth * armor);
        PlayerEvents.PlayerTankDeath += OnPlayerDeath;

        var inputReader = GetComponent<InputReader>();
        playerMovement.Initialize(inputReader);
        playerShoot.Initialize(inputReader);
        playerTurretShoot.Initialize(inputReader);

        if(_secondaryTurretMuzzleTransforms.Length > 0)
            playerTurretShoot.SetSecondaryMuzzleTransforms(_secondaryTurretMuzzleTransforms);
    }
    #endregion

    private void Update()
    {
        //Tras la muerte el tanque queda inerte: ni apunta, ni dispara, ni se anima.
        if(_playerIsDead) return;

        playerAim.ArtificialUpdate();
        playerTurretAim?.ArtificialUpdate(playerAim.AimTargetPoint);
        playerTurretShoot.ArtificialUpdate(playerAim.AimTargetPoint);
        tankMovementAnimation?.ArtificialUpdate();
        playerShoot.ArtificialUpdate();
        healthModel.ArtificialUpdate();
    }

    private void FixedUpdate()
    {
        if(_playerIsDead) return;

        playerMovement.ArtificialFixedUpdate();
    }

    private void OnDestroy()
    {
        //PlayerEvents es estático: sin esto, la próxima partida llamaría a un Player ya destruido.
        PlayerEvents.PlayerTankDeath -= OnPlayerDeath;
        GameConfig.Applied -= ApplyRemoteConfig;
    }

    private void OnPlayerDeath()
    {
        SetPlayerDead(true);

        //Se ocultan los hijos (carrocería y suspensión) y se apaga el collider propio, pero no se desactiva el GameObject raíz:
        //ahí viven el PlayerInput y el InputReader, y apagarlos cortaría la entrada, incluidos los botones de la pantalla de derrota.
        foreach(Transform child in transform)
            child.gameObject.SetActive(false);

        if(TryGetComponent(out Collider rootCollider))
            rootCollider.enabled = false;
    }

    private void OnCollisionStay(Collision other) 
    {
        if(MovementCanceledOnCollisionForward || MovementCanceledOnCollisionBack) return;

        playerCollision.ArticifialCollisionStay(other);
    }

    private void OnCollisionExit(Collision other) 
    {
        if(!MovementCanceledOnCollisionForward && !MovementCanceledOnCollisionBack) return;

        playerCollision.ArtificialCollisionExit(other);
    }

    #region Bool Setters
    public void SetMovementCanceledOnCollision(bool forward, bool back)
    {
        _movementCanceledOnCollisionForward = forward;
        _movementCanceledOnCollisionBack = back;
    }

    public void SetPlayerDead(bool isDead) { _playerIsDead = isDead; }
    #endregion

    #if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        DrawSuspensionGizmo();

        if(_cannonMuzzleTransform == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawRay(_cannonMuzzleTransform.position, _cannonMuzzleTransform.up * 20f);

        if(_turretMuzzleTransform == null) return;

        Gizmos.color = Color.orange;
        Gizmos.DrawRay(_turretMuzzleTransform.position, _turretMuzzleTransform.up * 20f);
    }

    //Dibuja el recorrido de cada resorte de la suspensión, igual que los raycasts reales de
    //ApplySuspension() en PlayerMovement. En Play Mode sirve para ver a qué altura flota el tanque:
    //en reposo el suelo debería quedar más o menos a la mitad de cada línea.
    private void DrawSuspensionGizmo()
    {
        if(_playerSettings == null || _suspensionPoints == null) return;

        Gizmos.color = Color.cyan;

        foreach(Transform point in _suspensionPoints)
        {
            if(point == null) continue;

            Gizmos.DrawRay(point.position, -transform.up * _playerSettings.suspensionRestLength);
            Gizmos.DrawWireSphere(point.position, 0.05f);
        }
    }
    #endif
}