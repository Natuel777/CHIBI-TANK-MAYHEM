using UnityEngine.SceneManagement; 

public class LevelSelectorScreen : Screen
{
    public void BackToMainManu()
    {
        if(backScreen != null)
        {
            ScreenManager.Instance.DesactiveScreen();
            ScreenManager.Instance.ActiveScreen(backScreen);
        }
    }

    public void StartGame() {SceneManager.LoadScene("SandBox");}
}