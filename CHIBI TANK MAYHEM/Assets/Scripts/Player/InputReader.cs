using UnityEngine;
using System;
using UnityEngine.InputSystem;

public class InputReader : MonoBehaviour
{
    public event Action<Vector2> Move;
    public event Action ShootCannon, DeployMine;
    public event Action<bool> ShootGun;
    public event Action<Vector2> Aim;
    public event Action OnGamePaused;

    // Con el juego congelado (pausa o derrota, timeScale 0) los controles de juego no se aplican: un clic sobre
    // un botón del menú de pausa también dispara ShootCannon, y el mouse haría girar la cámara detrás del menú.
    // Move no se filtra: el tanque es físico y no se mueve con el tiempo detenido, y así no se pierde soltar una tecla.
    private static bool IsGameFrozen => Time.timeScale == 0f;

    private void Awake()
    {
        ServiceLocator.Instance.Register<InputReader>(this);
    }

    private void OnDestroy()
    {
        ServiceLocator.Instance.Unregister<InputReader>(this);
    }

    public void OnMove(InputAction.CallbackContext ctx)
    {
        Move?.Invoke(ctx.ReadValue<Vector2>());
    }

    public void OnAim(InputAction.CallbackContext ctx)
    {
        Aim?.Invoke(IsGameFrozen ? Vector2.zero : ctx.ReadValue<Vector2>());
    }

    public void OnShootCannon(InputAction.CallbackContext ctx)
    {
        if(ctx.performed && !IsGameFrozen)
            ShootCannon?.Invoke();
    }

    public void OnDeployMine(InputAction.CallbackContext ctx)
    {
        if(ctx.performed && !IsGameFrozen)
            DeployMine?.Invoke();
    }

    public void OnPause(InputAction.CallbackContext ctx)
    {
        if(ctx.performed)
            OnGamePaused?.Invoke();
    }

    public void OnShootGun(InputAction.CallbackContext ctx)
    {
        if(ctx.started && !IsGameFrozen)
            ShootGun?.Invoke(true);

        else if(ctx.canceled)
            ShootGun?.Invoke(false);
    }

    //Permite disparar el evento ShootGun desde fuera del Input System (ej. un stick táctil en pantalla
    //que además de panear la cámara debe disparar mientras se lo mantiene tocado). Mismo contrato que
    //OnShootGun: true al empezar a tocar, false al soltar.
    public void SetShootGun(bool isShooting)
    {
        ShootGun?.Invoke(isShooting);
    }
}