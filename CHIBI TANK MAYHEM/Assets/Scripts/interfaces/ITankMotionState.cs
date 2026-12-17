//Estado de movimiento de un tanque, de solo lectura. Lo implementan PlayerMovement (input del jugador) y EnemyTankMovement
//(GOAP): así la vista de las orugas (TankMovementAnimation) anima a cualquiera de los dos sin conocer a ninguno.
public interface ITankMotionState
{
    float CurrentSpeed { get; }    //avance en m/s: + adelante, - atrás
    float CurrentTurnRate { get; } //giro en grados/s: + gira a la derecha, - a la izquierda
}
