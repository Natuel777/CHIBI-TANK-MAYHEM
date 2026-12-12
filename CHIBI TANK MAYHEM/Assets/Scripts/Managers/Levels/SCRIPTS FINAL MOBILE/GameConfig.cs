using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.RemoteConfig;
using UnityEngine;

public static class GameConfig
{
    public struct UserAttributes { }
    public struct AppAttributes { }

    #region Local variable with backup values
    public static int LevelDuration { get; private set; } = 180;
    public static string VictoryText { get; private set; } = "VICTORY";
    public static string DefeatText { get; private set; } = "DEFEAT";
    public static float CaptureThreshold { get; private set; } = 100f;
    public static float CaptureDistance { get; private set; } = 4f;
    #endregion

    public static async Task LoadAsync()
    {
        await UnityServices.InitializeAsync();

        // Sign in anónimo a Unity Cloud  
        if(!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();

        //Subscribimos una función local que asigne el valor de las varaibles de servidor en nuestros campos locales
        RemoteConfigService.Instance.FetchCompleted += Apply;

        // Método que solicita las variables en nube.   
        await RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes());
    }

    // Método local que recibe las varaibles de nive en caso de que el fetch sea exitoso.
    private static void Apply(ConfigResponse response)
    {
        var cfg = RemoteConfigService.Instance.appConfig;
        LevelDuration    = cfg.GetInt("levelDuration", 180);
        VictoryText      = cfg.GetString("victoryText", "VICTORY");
        DefeatText       = cfg.GetString("defeatText", "DEFEAT");
        CaptureThreshold = cfg.GetFloat("captureThreshold", 100f);
        CaptureDistance  = cfg.GetFloat("captureDistance", 4f);

        #if UNITY_EDITOR
        Debug.Log($"[RemoteConfig] origen={response.requestOrigin} levelDuration={LevelDuration}");
        #endif
    }
}
