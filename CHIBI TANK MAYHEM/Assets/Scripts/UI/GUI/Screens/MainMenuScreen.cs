using UnityEngine;
using UnityEngine.SceneManagement; 

public class MainMenuScreen : Screen
{
    public void StartGame() {SceneManager.LoadScene("SandBox");}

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
        if(otherScreens.Length <= 0) return;

        foreach(var screen in otherScreens)
        {
            if(screen.Name == ScreenName.Store)
            {
                ScreenManager.Instance.ActiveScreen(screen);
                return;
            }

            else continue;
        }
    }

    public void ExitGame() {Application.Quit();}
}
