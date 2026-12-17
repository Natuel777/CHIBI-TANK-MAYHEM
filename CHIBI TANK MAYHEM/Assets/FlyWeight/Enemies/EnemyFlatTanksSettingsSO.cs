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
    public float waypointArrivalRadius = 1.5f; //radio (m, en XZ) en el que un nodo del A* se da por alcanzado; en el último nodo cierra el camino. Medido desde el pivote del tanque (queda atrás). Mantenelo menor al radio de AgentAtRestingPosition (2)
    public float destinationArrivalRadius = 1f; //radio (m, en XZ) del último nodo del camino (el destino): ahí se cierra el camino. Tiene que ser menor a la mitad del radio de AgentAtRestingPosition (2), o GoapAgent lo recorta

    //Orugas (las lee TankMovementAnimation). Mismo modelo y escala que el jugador (Tank.fbx a 0.4253), así que parten de los valores de PlayerSettings
    [Header("Tracks (animation)")]
    public float trackSurfaceSpeed = 0.752f;   //m/s que avanza la superficie de cada oruga con los clips a velocidad 1x (proporcional a la escala del modelo)
    public float trackHalfGauge = 1.694f;      //mitad de la trocha (m): del centro del tanque al eje de cada oruga
    public float trackDirectionDamping = 0.1f; //suavizado (s) de la dirección de la mezcla de orugas (MoveX/MoveY)
    public float trackSpeedDamping = 0.05f;    //suavizado (s) de la velocidad de reproducción (MoveSpeed): bajo, para que las orugas no se atrasen respecto del casco al frenar

    //Tamaño del tanque en el A*: el radio con el que se piden los caminos sale del ancho de su collider más este margen
    [Header("Pathfinding size")]
    public float pathClearanceMargin = 0.3f;   //holgura (m) extra a cada lado del collider: el A* solo usa nodos con medio ancho + este margen libres alrededor
}
