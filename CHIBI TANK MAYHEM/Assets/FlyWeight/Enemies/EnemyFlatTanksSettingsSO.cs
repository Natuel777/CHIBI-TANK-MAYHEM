using UnityEngine;

[CreateAssetMenu(fileName = "EnemyFlatTanksSettingsSO", menuName = "Scriptable Objects/EnemyFlatTanksSettingsSO")]
public class EnemyFlatTanksSettingsSO : ScriptableObject
{
    public float health = 100;
    public float chaseRepathInterval = 1f;
    public float shootCooldown = 3f;
    public float maxPitch = 20f;
    public float aimRotationSpeed = 720f;
    public float minPitch = -20f;
    public float aimTolerance = 10f;

    //Movimiento: mismos parámetros que PlayerSettingsSO (los lee EnemyTankMovement). La suspensión parte de los valores del
    //FlatTankSettingSO, que son los de este mismo modelo (masa 1000)
    [Header("Movement")]
    public float maxSpeed = 6f;
    public float acceleration = 12f;
    public float deceleration = 18f;
    public float maxTurnRate = 90f;
    public float turnAcceleration = 360f;
    public float pitchTiltAmount = 0.68f;
    public float pitchTiltSmoothTime = 0.25f;
    public float groundNormalSmoothing = 8f;
    public float maxDepenetrationVelocity = 3f;
    public Vector3 centerOfMassOffset = new Vector3(0f, -0.5f, 2f); //z = 2: el pivote del modelo está atrás; así queda sobre el centro de los resortes (el jugador lo fija igual en FlatTankMeshSetter)

    [Header("Suspension")]
    public float suspensionRestLength = 0.81f;
    public float suspensionStrength = 11.4f;
    public float suspensionDampingRatio = 1f;

    //Steering: cómo se convierte "el objetivo está a X grados" en input virtual
    [Header("Steering")]
    public float fullTurnAngle = 45f;    //a partir de este desvío (grados) gira a tope; por debajo gira proporcional
    public float turnInPlaceAngle = 60f; //a partir de este desvío deja de avanzar y gira en el lugar
}
