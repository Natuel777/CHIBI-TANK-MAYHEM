using UnityEngine;

//Variante NPC de PlayerMovement: MISMA física (suspensión por resortes, rampas de velocidad y giro, cabeceo del mesh),
//pero el "input" no sale de un InputReader: lo calcula Drive() a partir de un punto del mundo.
//
//Cómo se usa (ver EnemyFlatTank):
//  - EnemyFlatTank llama a ArtificialFixedUpdate() en su FixedUpdate, SIEMPRE: la suspensión tiene que sostener al tanque
//    aunque no haya ninguna acción moviéndolo.
//  - ChasePlayerBehaviour le pide el camino al A* propio; GoapAgent.FollowPath lo recorre y, en cada frame, llama a Drive()
//    (gancho MoveAlongPath) en vez de teletransportar el transform con Translate/LookAt.
public class EnemyTankMovement : ITankMotionState
{
    private const float InputHoldTime = 0.15f; //si pasa este tiempo sin que nadie llame a Drive(), el tanque suelta el acelerador

    private readonly Transform _transform;
    private readonly Transform _meshTransform;
    private readonly Transform[] _suspensionPoints;
    private readonly Rigidbody _rb;
    private readonly LayerMask _groundMask;

    private readonly float _maxSpeed, _acceleration, _deceleration;
    private readonly float _maxTurnRate, _turnAcceleration;
    private readonly float _pitchTiltAmount, _pitchTiltSmoothTime;
    private readonly float _suspensionRestLength, _suspensionStrength, _suspensionDampingRatio;
    private readonly float _groundNormalSmoothing;
    private readonly float _fullTurnAngle, _turnInPlaceAngle;

    private readonly LookupTable<float, (float maxSpringForce, float damping)> _suspensionConstantsCache = new();

    private Vector2 _moveInput;      //"input virtual": x = giro (-1..1), y = avance (-1..1). Es lo que en el Player venía del InputReader
    private float _inputValidUntil;

    private float _currentSpeed;
    private float _currentTurnRate;
    private bool _isDeceleratingThisStep;
    private bool _isChangingSpeedThisStep;
    private bool _isGrounded;
    private Vector3 _groundNormal = Vector3.up;
    private float _currentTiltAngle;
    private float _tiltVelocity;

    //Estado de movimiento actual, de solo lectura: lo consume la vista (TankMovementAnimation) para animar las orugas, igual que en PlayerMovement.
    public float CurrentSpeed => _currentSpeed;
    public float CurrentTurnRate => _currentTurnRate;

    public EnemyTankMovement(Transform transform, Transform meshTransform, Transform[] suspensionPoints,
                             Rigidbody rb, LayerMask groundMask, EnemyFlatTanksSettingsSO data)
    {
        _transform = transform;
        _meshTransform = meshTransform;
        _suspensionPoints = suspensionPoints;
        _rb = rb;
        _groundMask = groundMask;

        _maxSpeed = data.maxSpeed;
        _acceleration = data.acceleration;
        _deceleration = data.deceleration;
        _maxTurnRate = data.maxTurnRate;
        _turnAcceleration = data.turnAcceleration;
        _pitchTiltAmount = data.pitchTiltAmount;
        _pitchTiltSmoothTime = data.pitchTiltSmoothTime;
        _suspensionRestLength = data.suspensionRestLength;
        _suspensionStrength = data.suspensionStrength;
        _suspensionDampingRatio = data.suspensionDampingRatio;
        _groundNormalSmoothing = data.groundNormalSmoothing;
        _fullTurnAngle = Mathf.Max(1f, data.fullTurnAngle);       //se divide por estos dos ángulos: un 0 en el Inspector daría NaN en el input
        _turnInPlaceAngle = Mathf.Max(1f, data.turnInPlaceAngle);

        _rb.centerOfMass = data.centerOfMassOffset;
        _rb.maxDepenetrationVelocity = data.maxDepenetrationVelocity;
        _rb.constraints = RigidbodyConstraints.None; //pisa el freezeRotation que GoapAgent.Awake deja puesto

        //Sin puntos de suspensión el tanque nunca "toca suelo" (_isGrounded queda en false) y no avanza: mejor avisar que fallar en silencio
        if(_suspensionPoints == null || _suspensionPoints.Length == 0)
            Debug.LogWarning("EnemyTankMovement: no hay puntos de suspensión asignados. Sin ellos el tanque no se apoya ni avanza.", _transform);
    }

    //Lo llama el cerebro (GOAP) CADA FRAME mientras sigue un camino. Reemplaza a SetMoveInput(Vector2).
    //worldPoint: hacia dónde ir. speedPercent: 0..1, tope de velocidad (el FollowPath ya lo baja al frenar cerca del destino).
    //arriveDistance: si > 0, a esa distancia se detiene (útil para quedarse a distancia de tiro en vez de embestir).
    public void Drive(Vector3 worldPoint, float speedPercent = 1f, float arriveDistance = 0f)
    {
        //Desde el centro de masa: es el punto sobre el que gira el cuerpo rígido (igual que EnemyFlatTank.NavigationPosition)
        Vector3 toTarget = worldPoint - _rb.worldCenterOfMass;
        toTarget.y = 0f; //el giro es de guiñada (eje vertical): la altura del objetivo no importa

        Vector3 forward = _transform.forward;
        forward.y = 0f;

        float distance = toTarget.magnitude;

        if(distance < 0.01f || forward.sqrMagnitude < 0.0001f || (arriveDistance > 0f && distance <= arriveDistance))
        {
            Stop();
            return;
        }

        //Ángulo con signo entre hacia dónde mira el tanque y hacia dónde está el objetivo: + = objetivo a la derecha
        float angle = Vector3.SignedAngle(forward, toTarget, Vector3.up);

        //GIRO proporcional: lejos del objetivo gira a tope, y a medida que se alinea baja el giro (evita pasarse y oscilar)
        float turn = Mathf.Clamp(angle / _fullTurnAngle, -1f, 1f);

        //AVANCE: alineado = a fondo; desviado más de _turnInPlaceAngle = 0, o sea que gira en el lugar (pivot turn)
        float forwardInput = Mathf.Clamp01(1f - Mathf.Abs(angle) / _turnInPlaceAngle) * Mathf.Clamp01(speedPercent);

        _moveInput = new Vector2(turn, forwardInput);
        _inputValidUntil = Time.time + InputHoldTime;
    }

    public void Stop() => _moveInput = Vector2.zero;

    public void ArtificialFixedUpdate()
    {
        //Fail-safe: si el camino terminó o la acción se canceló desde afuera, nadie vuelve a llamar a Drive();
        //sin esto el tanque seguiría con el último input para siempre.
        if(Time.time > _inputValidUntil) _moveInput = Vector2.zero;

        ApplySuspension();
        UpdateForwardSpeed();
        UpdateTurnRate();
        ApplyVelocity();
        ApplyPitchTilt();
    }

    //Igual que en PlayerMovement, SIN el bloque de "MovementCanceledOnCollision" (eso es del Player)
    private void UpdateForwardSpeed()
    {
        float targetSpeed = _moveInput.y * _maxSpeed;

        bool decelerating = Mathf.Abs(targetSpeed) < Mathf.Abs(_currentSpeed) ||
                            !Mathf.Approximately(Mathf.Sign(targetSpeed), Mathf.Sign(_currentSpeed));
        _isDeceleratingThisStep = decelerating;
        _isChangingSpeedThisStep = !Mathf.Approximately(_currentSpeed, targetSpeed);

        float rate = decelerating ? _deceleration : _acceleration;
        _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);
    }

    //IGUAL que PlayerMovement
    private void UpdateTurnRate()
    {
        float targetTurnRate = _moveInput.x * _maxTurnRate;
        _currentTurnRate = Mathf.MoveTowards(_currentTurnRate, targetTurnRate, _turnAcceleration * Time.fixedDeltaTime);
    }

    private void ApplySuspension()
    {
        //Si todavía no asignaste los 6 puntos en el Inspector, no hay nada que sostenga al tanque:
        //cortamos acá para no dividir por cero más abajo (Length == 0).
        if(_suspensionPoints == null || _suspensionPoints.Length == 0) return;

        //Arrancamos el frame asumiendo que el tanque está en el aire. Si al menos UN resorte
        //toca el piso más abajo, se pone en true de nuevo.
        _isGrounded = false;
        Vector3 normalSum = Vector3.zero; //vamos sumando la normal de cada resorte que tocó suelo, para promediarla al final
        int hitCount = 0;                 //cuántos resortes tocaron suelo este frame (para el promedio de arriba)

        //--- CONSTANTES DEL RESORTE (fuerza máxima y amortiguación), con LOOKUP TABLE ---
        //weightPerPoint, maxSpringForce, springConstant, criticalDamping y damping salen todos de
        //_rb.mass + tunables fijos (strength, restLength, dampingRatio, cantidad de puntos) — nada de
        //eso cambia frame a frame, así que recalcularlos acá (con una raíz cuadrada adentro) en CADA
        //FixedUpdate es trabajo repetido para el mismo resultado. Se cachean por masa: la primera vez
        //que se ve un valor de masa se calculan una sola vez; si la masa cambiara en runtime (daño,
        //mejoras, etc.) esa masa nueva se calcula y queda cacheada también, sin invalidar nada a mano.
        if(!_suspensionConstantsCache.TryGet(_rb.mass, out var constants))
        {
            //Peso total del tanque (mass * gravedad) repartido en partes iguales entre los N puntos.
            //Ej: tanque de 1000kg con 6 puntos → cada uno "le toca sostener" 1000/6 kg de peso.
            float weightPerPoint = _rb.mass * Physics.gravity.magnitude / _suspensionPoints.Length;
            //La fuerza máxima que puede dar el resorte es un MÚLTIPLO de ese peso (suspensionStrength).
            //Con strength=2, cada resorte puede empujar hasta el DOBLE de lo que necesita para
            //sostener su parte del peso → sobra fuerza para además frenar baches, no solo sostenerse quieto.
            float computedMaxSpringForce = weightPerPoint * _suspensionStrength;

            //Un resorte SOLO (sin amortiguador) rebotaría para siempre, como un colchón sin fricción.
            //El amortiguador le saca energía en cada rebote hasta que se queda quieto.
            //k = "dureza" del resorte, calculada a partir de la fuerza máxima y el recorrido.
            float springConstant = computedMaxSpringForce / _suspensionRestLength;
            //La "amortiguación crítica" es el punto exacto donde el resorte se asienta SIN rebotar
            //ni una sola vez (fórmula estándar de física: 2 * raíz(dureza * masa)).
            float criticalDamping = 2f * Mathf.Sqrt(springConstant * (_rb.mass / _suspensionPoints.Length));
            //suspensionDampingRatio es un porcentaje de esa amortiguación crítica: 0 = nada de freno
            //(rebota siempre), 1 = freno total (se asienta sin rebotar), 0.5 = un rebotecito y listo.
            float computedDamping = criticalDamping * _suspensionDampingRatio;

            constants = (computedMaxSpringForce, computedDamping);
            _suspensionConstantsCache.Add(_rb.mass, constants);
        }

        float maxSpringForce = constants.maxSpringForce;
        float damping = constants.damping;

        //Repetimos este cálculo para CADA uno de los 6 puntos de suspensión (uno por rueda/oruga).
        for(int i = 0; i < _suspensionPoints.Length; i++)
        {
            if(_suspensionPoints[i] == null) continue; //por si falta asignar alguno en el Inspector, no rompe

            Vector3 origin = _suspensionPoints[i].position; //desde dónde sale el "rayo" de este resorte

            //Tiramos un rayo hacia abajo desde este punto, hasta suspensionRestLength de largo.
            //Si NO encuentra suelo en ese rango, este resorte está "en el aire" (estirado del todo,
            //sin tocar nada) y no aplica ninguna fuerza: pasamos al siguiente punto.
            if(!Physics.Raycast(origin, -_transform.up, out RaycastHit hit,
                                _suspensionRestLength, _groundMask, QueryTriggerInteraction.Ignore))
                continue;

            //Si llegamos acá, ESTE resorte sí tocó suelo.
            _isGrounded = true;
            hitCount++;
            normalSum += hit.normal; //sumamos su normal para el promedio de más abajo

            //hit.distance es qué tan lejos está el suelo (0 = pegado al punto, restLength = al límite).
            //compression es lo contrario, "qué tan aplastado" está el resorte: 0 = nada aplastado
            //(el suelo está lejos, casi al límite del rayo), 1 = totalmente aplastado (suelo pegado al punto).
            float compression = 1f - (hit.distance / _suspensionRestLength);

            //LEY DE HOOKE: la fuerza de un resorte es proporcional a cuánto está comprimido.
            //Un resorte muy aplastado empuja fuerte para volver a su largo natural; uno casi
            //estirado empuja poco. Por eso multiplicamos compression * la fuerza máxima posible.
            float springForce = compression * maxSpringForce;

            //Ahora medimos qué tan rápido se está moviendo el chasis VERTICALMENTE en este punto
            //(subiendo o bajando). GetPointVelocity da la velocidad real de ese punto del cuerpo
            //rígido (no solo el centro), y Dot con "arriba" nos deja solo la parte vertical.
            float verticalVelocity = Vector3.Dot(_rb.GetPointVelocity(origin), _transform.up);
            //Fuerza del amortiguador: siempre en sentido CONTRARIO al movimiento (por eso el signo
            //negativo). Si el punto está subiendo rápido, esta fuerza empuja hacia abajo para
            //frenarlo, y viceversa. "damping" (calculado arriba) es cuán fuerte frena.
            float damperForce = -verticalVelocity * damping;

            //Sumamos resorte + amortiguador para tener la fuerza final de este punto.
            //Mathf.Max(0f, ...) es importante: en la vida real un resorte solo puede EMPUJAR
            //(nunca puede "tirar" del chasis hacia el suelo). Sin este límite, si el tanque cae
            //rápido el amortiguador daría un número negativo enorme que lo mandaría volando.
            float totalForce = Mathf.Max(0f, springForce + damperForce);

            //Aplicamos esa fuerza hacia ARRIBA (_transform.up), justo en este punto del chasis
            //(no en el centro). Aplicar la fuerza EN EL PUNTO es lo que genera el giro/inclinación:
            //si un solo resorte empuja fuerte y los demás no, esa esquina se levanta más que las otras.
            _rb.AddForceAtPosition(_transform.up * totalForce, origin);
        }

        //Terminado el loop: promediamos las normales de todos los resortes que tocaron suelo (si
        //ninguno tocó, usamos "arriba" por defecto). Esa normal es hacia dónde "mira" el suelo en
        //promedio bajo el tanque, y se usa después para hacerlo avanzar siguiendo la pendiente.
        Vector3 targetNormal = hitCount > 0 ? (normalSum / hitCount).normalized : Vector3.up;
        //Slerp en vez de asignar directo: suaviza el cambio de normal a lo largo de varios frames,
        //para que el paso de piso plano a rampa sea gradual y no un salto brusco.
        _groundNormal = Vector3.Slerp(_groundNormal, targetNormal, _groundNormalSmoothing * Time.fixedDeltaTime);
    }

    private void ApplyVelocity()
    {
        //GIRO: antes era MoveRotation, que TELETRANSPORTA la rotación entera del cuerpo y por eso
        //peleaba contra la inclinación que le impone la suspensión (cada frame le borraba lo que los
        //resortes acababan de hacer). Ahora seteamos la velocidad angular en dos partes:
        //  - la componente de GUIÑADA (alrededor del eje vertical del MUNDO) la manda el input;
        //  - la de cabeceo/alabeo queda INTACTA, para que los resortes inclinen libremente el chasis.
        Vector3 angularVelocity = _rb.angularVelocity;
        Vector3 tiltAngularVelocity = angularVelocity - Vector3.Project(angularVelocity, Vector3.up);
        _rb.angularVelocity = tiltAngularVelocity + Vector3.up * (_currentTurnRate * Mathf.Deg2Rad);

        //En el AIRE no hay tracción: mandan la gravedad y el momento que el tanque ya traía (nada de
        //empuje horizontal artificial mientras cae de un precipicio).
        if(!_isGrounded) return;

        //Dirección de avance proyectada sobre el plano del terreno: en una cuesta la velocidad
        //horizontal baja por el coseno de la pendiente (subir cuesta arriba avanza menos), como
        //corresponde. Lo que sube o baja al tanque son los resortes, no esta velocidad.
        Vector3 slopeForward = Vector3.ProjectOnPlane(_transform.forward, _groundNormal).normalized;
        Vector3 desiredVelocity = slopeForward * _currentSpeed;

        //CLAVE: solo escribimos el plano horizontal (X y Z). La componente VERTICAL queda 100% en manos
        //de la gravedad y de los resortes. Como el código nunca inyecta velocidad hacia arriba, el
        //tanque NO PUEDE salir volando por un obstáculo: lo peor que pasa es que un resorte lo levante
        //suavemente. Antes se escribía el vector completo, y esa Y positiva era literalmente un
        //empujón hacia arriba al entrar en una rampa.
        _rb.linearVelocity = new Vector3(desiredVelocity.x, _rb.linearVelocity.y, desiredVelocity.z);
    }

    private void ApplyPitchTilt()
    {
        if(_meshTransform == null) return;

        //Magnitud del cabeceo: constante mientras dure la rampa. Se apaga (vuelve a 0) apenas
        //_currentSpeed alcanza targetSpeed, aunque el input siga sostenido.
        //Signo: arrancando (no decelerating) el morro sube; frenando/invirtiendo, el morro baja.
        float targetTilt = 0f;
        if(_isChangingSpeedThisStep)
            targetTilt = _isDeceleratingThisStep ? _pitchTiltAmount : -_pitchTiltAmount;

        //SmoothDamp interpola tipo resorte amortiguado — arranca y frena suave, sin la esquina dura de
        //MoveTowards. _tiltVelocity es su estado interno. Cuando targetTilt vuelve a 0, se asienta solo.
        //Este tilt es LOCAL al mesh, así que se suma visualmente encima de cualquier inclinación física
        //del tanque por el terreno (que ya afecta al root), sin interferir con ella.
        _currentTiltAngle = Mathf.SmoothDamp(_currentTiltAngle, targetTilt, ref _tiltVelocity, _pitchTiltSmoothTime, Mathf.Infinity, Time.fixedDeltaTime);

        _meshTransform.localRotation = Quaternion.Euler(_currentTiltAngle, 0f, 0f);
    }
}