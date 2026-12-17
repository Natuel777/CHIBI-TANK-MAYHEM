using UnityEngine;
using GameOptions;

public class CameraController : MonoBehaviour, IServiceConsumer
{
    [SerializeField] private PlayerSettingsSO _playerSettings;
    [SerializeField] private Transform _orbitTarget;
    [SerializeField] private InputReader _inputReader;

    private ISettingsService _settings;

    #region Model
    public FreeLookCamera cameraOrbit;
    #endregion

    private void Awake()
    {
        cameraOrbit = new FreeLookCamera(
            transform,
            _orbitTarget,
            _playerSettings.orbitSensitivityX,
            _playerSettings.orbitSensitivityY,
            _playerSettings.orbitMinPitch,
            _playerSettings.orbitMaxPitch,
            _playerSettings.orbitDistance,
            _playerSettings.orbitPivotHeightOffset);
        //Cursor.lockState = CursorLockMode.Locked;
        //Cursor.visible = false;
    }

    private void OnEnable()
    {
        if(!TryResolveService()) return;

        _settings.SettingsApplied += OnSettingsApplied;
        OnSettingsApplied(_settings.Current); // aplica la sensibilidad vigente apenas se activa
    }

    private void OnDisable()
    {
        if(_settings != null)
            _settings.SettingsApplied -= OnSettingsApplied;
    }

    private void OnSettingsApplied(GameSettings settings)
    {
        cameraOrbit.SetSensitivityMultiplier(settings.mouseSensitivity);
    }

    public bool TryResolveService()
    {
        return ServiceLocator.Instance.TryGet(out _settings);
    }

    private void Start()
    {
        cameraOrbit.Initialize(_inputReader);
    }

    private void Update()
    {
        cameraOrbit.ArtificialUpdate();
    }
}
