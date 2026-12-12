using UnityEngine;
using UnityEngine.SceneManagement; 

public enum PlatformType
{
    PC,
    Mobile,
    Console
}

public enum GameMode
{
    SinglePlayer,
    Multiplayer
}

public enum MatchMode
{
    DeathMatch,
    Domination,
    BattleRoyale
}

[DefaultExecutionOrder(-500)]
public class GameManager : MonoBehaviour, IGameManager, IServiceConsumer
{
    public static GameManager Instance { get; private set; }

    #region Getters
    public PlatformType CurrentPlatform => _currentPlatform;
    public GameMode CurrentGameMode => _currentGameMode;
    public bool PlayerIsAlreadyDead => _playerIsAlreadyDead;
    #endregion

    private PlatformType _currentPlatform;
    private GameMode _currentGameMode;
    private bool _playerIsAlreadyDead;
    private InputReader _inputReader;

    [SerializeField] private bool _testingMobile;

    private void Awake()
    {
        if(Instance != null && Instance != this)
            Destroy(this.gameObject);
        
        else Instance = this;

        ServiceLocator.Instance.Register<IGameManager>(this);

        #if UNITY_ANDROID || UNITY_IOS 
            _currentPlatform = PlatformType.Mobile;

        #elif UNITY_STANDALONE || UNITY_EDITOR
            _currentPlatform = PlatformType.PC;
        #endif
    }

    private void OnEnable() 
    {
        if(Time.timeScale == 0f) SetTimeScale(true);

        #region Event Subscription
        PlayerEvents.PlayerTankDeath += () => _playerIsAlreadyDead = true;
        if(_inputReader != null) _inputReader.OnGamePaused += PauseGame;
        #endregion
    }

    private void OnDisable() 
    {
        #region  Event Desubscription
        PlayerEvents.PlayerTankDeath -= () => _playerIsAlreadyDead = true;
        if(_inputReader != null) _inputReader.OnGamePaused -= PauseGame;
        #endregion
    }

    private void Start()
    {
        if(TryResolveService())
            _inputReader.OnGamePaused += PauseGame;

        if(_currentPlatform == PlatformType.PC && !_testingMobile)
        {
            var mobileInput = FindAnyObjectByType<MobileInputUIManager>();

            if(mobileInput.gameObject.activeSelf) mobileInput.gameObject.SetActive(false);
        }

        //Dsp se va a expandir con el main menu
        _currentGameMode = GameMode.SinglePlayer;
    }

    #if UNITY_EDITOR
    public void RestartCurrentLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    #endif

    public void DestroyObject(GameObject obj)
    {
        Destroy(obj);
        #if UNITY_EDITOR
        Debug.Log("Destroyed object: " + obj.name);
        #endif
    }

    private void OnDestroy() 
    {
        ServiceLocator.Instance.Unregister<IGameManager>(this);
        PlayerEvents.PlayerTankDeath -= () => _playerIsAlreadyDead = true;
        _playerIsAlreadyDead = false;
    }

    public void SetTimeScale(bool value)
    {
        if(value) Time.timeScale = 1;

        else Time.timeScale = 0;
    }

    private void PauseGame()
    {
        SetTimeScale(false);
    }

    public bool TryResolveService()
    {
        return ServiceLocator.Instance.TryGet(out _inputReader);
    }
}