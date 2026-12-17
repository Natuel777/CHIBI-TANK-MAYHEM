using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour, IServiceConsumer
{
    #region Model
    public CrosshairUI crosshairUI;
    public CrosshairUI turretCrosshairUI;
    #endregion

    private Camera _camera;
    private InputReader _inputReader;

    [Header("Settings")]
    [SerializeField] private RectTransform _crosshair;
    [SerializeField] private RectTransform _turretCrosshair;
    [SerializeField] private PlayerSettingsSO _playerSettings;
    [SerializeField] private PlayerHealthBar healthBar;

    [Header("UI Components")]
    [SerializeField] private Image _turretCrosshairImage;
    [SerializeField] private PauseScreen _pauseScreen;

    private void Awake()
    {
        _camera = Camera.main;
        crosshairUI = new CrosshairUI(_camera, _crosshair);

        if(_turretCrosshair != null && _playerSettings.tankTurretFollowsCamera)
            turretCrosshairUI = new CrosshairUI(_camera, _turretCrosshair);

        else _turretCrosshairImage.enabled = false;
    }

    private void OnEnable() 
    {
        #region Event Subscription
        if(_inputReader != null) _inputReader.OnGamePaused += ShowPausePanel;
        #endregion     
    }

    private void OnDisable() 
    {
        #region Event Desubscription
        if(_inputReader != null) _inputReader.OnGamePaused -= ShowPausePanel;
        #endregion 
    }

    private void Start()
    {
        if(TryResolveService())
            _inputReader.OnGamePaused += ShowPausePanel;

        var player = FindAnyObjectByType<Player>();
        crosshairUI.Initialize(player, player.playerAim);

        if(turretCrosshairUI != null && player.playerTurretAim != null)
            turretCrosshairUI.Initialize(player, player.playerTurretAim);

        healthBar.Initialize(_playerSettings.bodyMaxHealth, _playerSettings.headMaxHealth, _playerSettings.turretMaxHealth,
                            _playerSettings.trailLFTMaxHealth, _playerSettings.trailRGTMaxHealth);
    }

    private void Update()
    {
        healthBar.ArtificialUpdate();
    }

    private void ShowPausePanel()
    {
        // PauseScreen se abre por el ScreenManager y ignora el pedido si la pausa ya está abierta
        _pauseScreen.Open();
    }

    public bool TryResolveService()
    {
        return ServiceLocator.Instance.TryGet(out _inputReader);
    }

    private void LateUpdate()
    {
        crosshairUI.ArtificialLateUpdate();
        turretCrosshairUI?.ArtificialLateUpdate();
    }
}