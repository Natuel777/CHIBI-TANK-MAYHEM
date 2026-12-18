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

        //Los máximos salen de los settings del tanque que se juega (los mismos con los que Player arma su TankHealthModel) y no de un SO propio
        //del HUD: si difieren, la barra se vacía antes de que el tanque muera.
        PlayerSettingsSO tankSettings = player.Settings;
        //Los máximos incluyen el power-up "Reinforced Armor" de la tienda, igual que el TankHealthModel de Player.
        float armor = ShopEffects.HealthMultiplier;
        healthBar.Initialize(tankSettings.bodyMaxHealth * armor, tankSettings.headMaxHealth * armor, tankSettings.turretMaxHealth * armor,
                            tankSettings.trailLFTMaxHealth * armor, tankSettings.trailRGTMaxHealth * armor);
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