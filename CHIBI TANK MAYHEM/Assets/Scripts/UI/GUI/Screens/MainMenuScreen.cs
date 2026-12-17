using UnityEngine;

public class MainMenuScreen : Screen
{
    private void Start()
    {
        ScreenManager.Instance.ActiveScreen(this);
    }

    public void LoadSettings()
    {
        if(nextScreen != null)
        {
            ScreenManager.Instance.ActiveScreen(nextScreen);
        }
    }

    public void LoadStore()
    {
        LoadSelectedScreen(ScreenName.Store);
    }

    public void LoadLevelSelector()
    {
        LoadSelectedScreen(ScreenName.LevelSelector);
    }

    private void LoadSelectedScreen(ScreenName name)
    {
        if(otherScreens.Length <= 0) return;

        foreach(var screen in otherScreens)
        {
            if(screen.Name == name)
            {
                ScreenManager.Instance.ActiveScreen(screen);
                return;
            }

            else continue;
        }
    }

    public void ExitGame() {Application.Quit();}
}
