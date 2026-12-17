using UnityEngine;
using UnityEngine.SceneManagement;

// Pantalla de pausa. La abre UIManager cuando el jugador pausa y se maneja con el ScreenManager, igual que
// MainMenuScreen: nextScreen es la pantalla de opciones y esa vuelve acá con su backScreen.
public class PauseScreen : Screen, IServiceConsumer
{
    private IGameManager _gameManager;

    // Queda en true todo el tiempo que dure la pausa, incluso mientras se está en opciones
    private bool _isPaused;

    public void Open()
    {
        if(_isPaused) return;

        _isPaused = true;
        ScreenManager.Instance.ActiveScreen(this);
    }

    public void Resume()
    {
        if(!_isPaused) return;

        _isPaused = false;
        ScreenManager.Instance.DesactiveScreen();

        // Tras una derrota el juego queda congelado a propósito: cerrar la pausa no lo reanuda
        if(TryResolveService() && !_gameManager.PlayerIsAlreadyDead)
            _gameManager.SetTimeScale(true);
    }

    public void LoadSettings()
    {
        if(nextScreen != null)
            ScreenManager.Instance.ActiveScreen(nextScreen);
    }

    public void BackToMainMenu()
    {
        // El menú principal no tiene GameManager que descongele el tiempo: se lo devolvemos antes de salir
        if(TryResolveService())
            _gameManager.SetTimeScale(true);

        SceneManager.sceneLoaded += ClearLevelEvents;
        SceneManager.LoadScene("MainMenu");
    }

    // Los Action de PlayerEvents son estáticos y conservarían los suscriptores de esta partida: se limpian apenas
    // termina de cargar el menú (ya sin objetos del nivel actualizándose), así la próxima partida arranca limpia.
    private static void ClearLevelEvents(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= ClearLevelEvents;
        PlayerEvents.ClearAll();
    }

    public bool TryResolveService()
    {
        if(_gameManager != null) return true;

        return ServiceLocator.Instance.TryGet(out _gameManager);
    }
}
