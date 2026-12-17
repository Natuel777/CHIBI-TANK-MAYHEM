using UnityEngine;

public enum ScreenName
{
    None,
    Store,
    Settings,
    LevelSelector
}

public class Screen : MonoBehaviour, IScreen
{
    // Usamos esta variable para ubicar una Screen en especifico dentro de otherScreens, en caso de querer cargarla.
    [SerializeField] protected ScreenName screenName;

    // Esta colección de Screens se usa en pantallas que tiene más de 2 botones 
    // (un nextButton y un backButton), por ejemplo: @MainMenuScreen.cs 
    [SerializeField] protected Screen[] otherScreens;
    [SerializeField] protected Screen nextScreen, backScreen;

    public ScreenName Name => screenName;

    public virtual void Activate() 
    {
        if(!gameObject.activeSelf)
            gameObject.SetActive(true);
    }
    
    public virtual void Deactivate() {gameObject.SetActive(false);}
}