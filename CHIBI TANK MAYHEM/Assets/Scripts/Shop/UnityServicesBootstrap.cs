using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;

//Inicialización de Unity Services + login anónimo, compartida por Remote Config (GameConfig) y Cloud Save (SaveService).
//Cualquiera puede llamar a EnsureSignedInAsync() las veces que quiera: la inicialización se hace una sola vez y todos esperan la misma tarea.
public static class UnityServicesBootstrap
{
    private static Task _task;

    public static Task EnsureSignedInAsync()
    {
        //Se vuelve a intentar si la anterior falló (por ejemplo, sin conexión) o si la sesión se cerró.
        if(_task == null || _task.IsFaulted || _task.IsCanceled || (_task.IsCompleted && !IsSignedIn()))
            _task = InitializeAsync();

        return _task;
    }

    private static bool IsSignedIn()
    {
        return UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn;
    }

    private static async Task InitializeAsync()
    {
        await UnityServices.InitializeAsync();

        if(!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }
}
