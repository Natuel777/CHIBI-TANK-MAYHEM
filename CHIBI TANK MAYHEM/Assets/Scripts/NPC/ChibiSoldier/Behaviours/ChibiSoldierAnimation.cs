using UnityEngine;

//Vista del soldado: traduce lo que hace la máquina de estados (idle / corriendo / disparando) al clip del Animator "ChibiSoldier".
//
//El controller no tiene parámetros ni transiciones entre idle y correr: cada estado de la máquina del soldado elige su clip
//con un CrossFade (mezcla corta) por NOMBRE de estado del Animator. Única transición propia del controller: Shoot_OneHanded
//vuelve solo a Idle cuando el clip termina, así el soldado no se queda congelado en la pose del disparo entre un tiro y el siguiente.
//
//Los nombres de abajo tienen que coincidir con los estados del controller (Assets/Animations/ChibiSoldier.controller).
public sealed class ChibiSoldierAnimation
{
    private static readonly int IdleHash = Animator.StringToHash("Idle");
    private static readonly int RunHash = Animator.StringToHash("Run_Carry");
    private static readonly int ShootHash = Animator.StringToHash("Shoot_OneHanded");

    //Segundos de mezcla entre un clip y el siguiente.
    private const float BlendTime = 0.15f;

    private readonly Animator _animator;

    public ChibiSoldierAnimation(Animator animator)
    {
        _animator = animator;
    }

    public void PlayIdle() => CrossFade(IdleHash);

    public void PlayRun() => CrossFade(RunHash);

    //Si ya estaba disparando (cooldown más corto que el clip), el clip arranca de nuevo desde el principio.
    public void PlayShoot() => CrossFade(ShootHash);

    private void CrossFade(int stateHash)
    {
        if(_animator == null) return;

        _animator.CrossFadeInFixedTime(stateHash, BlendTime);
    }
}
