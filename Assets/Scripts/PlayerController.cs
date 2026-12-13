using UnityEngine; // motor del juego
using UnityEngine.InputSystem; // teclado y mando nuevos, por si el Input Manager viejo no responde

[RequireComponent(typeof(Rigidbody2D))] // el jugador necesita un cuerpo físico
[RequireComponent(typeof(Collider2D))] // y un collider que no sea trigger, para pisar el suelo
public class PlayerController : MonoBehaviour // script de movimiento del curso: eje Horizontal, botón Jump y velocity en FixedUpdate
{
    [Header("Movimiento")] // grupo visible en el Inspector
    [Tooltip("Velocidad horizontal, en unidades por segundo.")]
    public float moveSpeed = 8f; // ejemplo del curso: 8

    [Tooltip("Velocidad vertical del salto. Con gravityScale = 3, 14 sube unos 3 metros.")]
    public float jumpForce = 14f; // ejemplo del curso: 14

    [Tooltip("Multiplicador de gravedad. Más alto = caída más rápida.")]
    public float gravityScale = 3f; // ejemplo del curso: 3

    [Tooltip("Drag del Rigidbody2D. Un valor bajo frena un poco el cuerpo.")]
    public float drag = 0.4f; // frena poco el deslizamiento

    [Header("Detección del suelo")]
    [Tooltip("Empty colocado en los pies del jugador.")]
    public Transform groundCheck; // punto vacío en los pies

    [Tooltip("Radio del círculo que comprueba si hay suelo.")]
    public float groundCheckRadius = 0.12f; // radio pequeño para no detectar el techo

    [Tooltip("Capa de las plataformas. En el proyecto se llama Ground.")]
    public LayerMask groundLayer; // solo choca con la capa Ground

    [Header("Vidas")]
    [Tooltip("Vidas al empezar. Los corazones del HUD las muestran.")]
    public int maxLives = 3; // tres corazones enteros

    [Tooltip("Segundos sin poder recibir daño tras perder una vida.")]
    public float invulnDuration = 1.3f; // breve invulnerabilidad tras el golpe

    [Header("Límites")]
    [Tooltip("Por debajo de esta Y el jugador pierde una vida y reaparece.")]
    public float fallLimitY = -8f; // por debajo de esta altura hay un pozo

    Rigidbody2D rb; // cuerpo que mueve la física
    SpriteRenderer spriteRenderer; // sprite, para parpadear al recibir daño
    float moveInput; // -1 izquierda, 1 derecha, 0 quieto
    bool jumpRequested; // el salto se pide en Update y se aplica en FixedUpdate
    bool legacyInput = true; // true si Input.GetAxis del curso funciona
    int hpHalves; // vida en mitades: 2 = un corazón entero
    float invulnerableUntil; // instante hasta el que no recibe daño
    bool dead; // true cuando ya no quedan mitades
    Vector3 respawnPosition; // último checkpoint, o el inicio

    void Awake() // corre al cargar el objeto, antes de Start
    {
        rb = GetComponent<Rigidbody2D>(); // guarda el cuerpo físico
        spriteRenderer = GetComponent<SpriteRenderer>(); // guarda el dibujo
        respawnPosition = transform.position; // el primer punto de reaparición es el spawn
        hpHalves = Mathf.Max(1, maxLives) * 2; // 3 vidas = 6 mitades

        rb.bodyType = RigidbodyType2D.Dynamic; // Dynamic: Unity aplica gravedad y resuelve choques
        rb.gravityScale = gravityScale; // copia la gravedad pública al cuerpo
        rb.constraints = RigidbodyConstraints2D.FreezeRotation; // no gira al chocar
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // no atraviesa plataformas rápidas
        rb.interpolation = RigidbodyInterpolation2D.Interpolate; // suaviza el dibujo entre pasos de física
        SetDrag(drag); // aplica el rozamiento, con el nombre de campo de esta versión de Unity

        Collider2D body = GetComponent<Collider2D>(); // collider del propio jugador
        body.isTrigger = false; // no es trigger: tiene que apoyar en el suelo

        PhysicsMaterial2D noFriction = new PhysicsMaterial2D("PlayerNoFriction"); // material en tiempo de ejecución
        noFriction.friction = 0f; // fricción 0 para no quedarse pegado a las paredes
        noFriction.bounciness = 0f; // no rebota solo
        body.sharedMaterial = noFriction; // se lo asigna al collider

        try // el curso usa el Input Manager
        {
            Input.GetAxis("Horizontal"); // prueba el eje viejo
        }
        catch (System.InvalidOperationException) // si el backend viejo no está activo, GetAxis lanza
        {
            legacyInput = false; // a partir de aquí solo vale el teclado nuevo
        }
    }

    void Start() // aquí el TimerManager ya existe; Awake no garantiza el orden
    {
        if (TimerManager.Instance != null) // hay un reloj en la escena
            TimerManager.Instance.SetLives(hpHalves, maxLives * 2); // pinta los corazones llenos
    }

    void Update() // cada frame: solo lee la entrada, no mueve el cuerpo
    {
        if (dead) // si ya perdió, no lee teclas
            return; // sale del método

        moveInput = ReadHorizontal(); // A/D y flechas; GetButtonDown se perdería dentro de FixedUpdate

        if (ReadJumpDown()) // espacio, W o flecha arriba, una sola vez por pulsación
            jumpRequested = true; // se guarda para el siguiente paso de física

        FlipSprite(); // mira hacia el lado al que camina
        Blink(); // parpadea mientras es invulnerable

        if (transform.position.y < fallLimitY) // se cayó del nivel
            LoseLife(); // pierde una vida y vuelve al checkpoint
    }

    void FixedUpdate() // paso fijo de física: aquí se escribe la velocidad
    {
        if (dead) // un jugador muerto ya no se mueve
            return;

        Vector2 velocity = GetVelocity(); // lee la velocidad actual, incluida la gravedad
        velocity.x = moveInput * moveSpeed; // sustituye solo la X; la Y se conserva

        if (jumpRequested) // hubo una pulsación de salto
        {
            if (IsGrounded()) // solo salta si los pies tocan suelo
                velocity.y = jumpForce; // impulso vertical

            jumpRequested = false; // la pulsación ya se gastó, esté o no en el suelo
        }

        SetVelocity(velocity); // escribe velocity / linearVelocity según la versión
    }

    float ReadHorizontal() // devuelve de -1 a 1
    {
        float axis = 0f; // valor del Input Manager, si existe

        if (legacyInput) // el eje del curso está disponible
            axis = Input.GetAxis("Horizontal"); // eje Horizontal del Input Manager

        float keys = 0f; // teclado y mando, por si el eje viejo no llega
        Keyboard keyboard = Keyboard.current; // teclado conectado, o null
        if (keyboard != null) // hay teclado
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) // izquierda
                keys -= 1f; // suma hacia la izquierda
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) // derecha
                keys += 1f; // suma hacia la derecha
        }

        Gamepad pad = Gamepad.current; // mando, si hay uno
        if (pad != null) // hay mando
        {
            float stick = pad.leftStick.x.ReadValue(); // palanca izquierda, de -1 a 1
            if (Mathf.Abs(stick) > 0.2f) // ignora el centro muerto
                keys += stick; // se suma a las teclas
        }

        if (Mathf.Abs(keys) > 0.01f) // alguna tecla o el stick mandan
            return Mathf.Clamp(keys, -1f, 1f); // no deja pasar de -1 ni de 1

        return axis; // si no hay tecla nueva, vale el eje del curso
    }

    bool ReadJumpDown() // true solo en el frame en que se pulsa saltar
    {
        bool pressed = legacyInput && Input.GetButtonDown("Jump"); // botón Jump del Input Manager

        Keyboard keyboard = Keyboard.current; // teclado actual
        if (keyboard != null && // hay teclado y se acaba de pulsar salto
            (keyboard.spaceKey.wasPressedThisFrame ||
             keyboard.wKey.wasPressedThisFrame ||
             keyboard.upArrowKey.wasPressedThisFrame))
            pressed = true; // espacio, W o flecha arriba también saltan

        Gamepad pad = Gamepad.current; // mando actual
        if (pad != null && pad.buttonSouth.wasPressedThisFrame) // botón inferior del mando
            pressed = true; // el mando también salta

        return pressed; // true si cualquiera de las tres vías saltó este frame
    }

    bool IsGrounded() // true si el círculo de los pies toca la capa Ground
    {
        if (groundCheck == null) // sin punto en los pies no hay comprobación
            return false; // se considera en el aire

        Collider2D hit = Physics2D.OverlapCircle( // círculo pequeño en los pies
            groundCheck.position, // centro del círculo
            groundCheckRadius, // radio
            groundLayer); // solo plataformas

        return hit != null && !hit.transform.IsChildOf(transform); // ignora el propio collider del jugador
    }

    void FlipSprite() // gira el sprite según el signo de la entrada
    {
        if (Mathf.Abs(moveInput) < 0.01f) // casi quieto: no cambia la mirada
            return;

        Vector3 scale = transform.localScale; // escala actual, incluida la del sprite
        float direction = moveInput > 0f ? 1f : -1f; // derecha positiva, izquierda negativa
        transform.localScale = new Vector3(Mathf.Abs(scale.x) * direction, scale.y, scale.z); // solo cambia el signo de X
    }

    void SetVelocity(Vector2 velocity) // escribe la velocidad con el nombre de esta versión de Unity
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity; // Unity 6 renombró velocity a linearVelocity; se sigue aplicando en FixedUpdate
#else
        rb.velocity = velocity; // nombre del curso en versiones anteriores
#endif
    }

    Vector2 GetVelocity() // lee la velocidad con el mismo criterio
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity; // Unity 6
#else
        return rb.velocity; // versiones anteriores
#endif
    }

    public float VerticalSpeed // la usa el enemigo para saber si el jugador está cayendo
    {
        get { return GetVelocity().y; } // componente Y de la velocidad
    }

    public void Bounce(float force) // rebote al pisar un enemigo o un muelle
    {
        Vector2 velocity = GetVelocity(); // conserva la X
        velocity.y = force; // sustituye la Y por el impulso
        SetVelocity(velocity); // lo aplica ya
        jumpRequested = false; // un salto guardado no se suma al rebote
    }

    public void SetRespawn(Vector3 position) // el checkpoint guarda dónde reaparece
    {
        respawnPosition = position; // nueva posición de reaparición
    }

    public bool IsInvulnerable // true si está muerto o todavía parpadea
    {
        get { return dead || Time.time < invulnerableUntil; } // no debe perder otra vida en ese rato
    }

    public void LoseLife() // pierde un corazón entero y vuelve al último checkpoint; con 0, Game Over
    {
        if (dead || Time.time < invulnerableUntil) // ya muerto o todavía invulnerable
            return; // ignora el golpe

        if (TimerManager.Instance != null && TimerManager.Instance.HasEnded) // la partida ya terminó
            return; // no resta vida tras la victoria o el tiempo agotado

        invulnerableUntil = Time.time + invulnDuration; // empieza la invulnerabilidad
        hpHalves = Mathf.Max(0, hpHalves - 2); // un golpe quita un corazón, o sea dos mitades

        if (TimerManager.Instance != null) // hay interfaz
            TimerManager.Instance.SetLives(hpHalves, maxLives * 2); // actualiza los corazones

        if (hpHalves <= 0) // no queda vida
        {
            dead = true; // deja de moverse

            if (TimerManager.Instance != null) // hay reloj
                TimerManager.Instance.GameOver(); // muestra el panel de derrota

            return; // no reaparece
        }

        transform.position = respawnPosition; // vuelve al checkpoint
        SetVelocity(Vector2.zero); // frena el cuerpo
        jumpRequested = false; // no salta solo al reaparecer
    }

    public void AddLife() // suma un corazón entero; si ya está al máximo, el objeto da tiempo
    {
        AddHalves(2); // un corazón = dos mitades
    }

    public void AddHalfLife() // suma medio corazón; si ya está al máximo, da 5 segundos
    {
        AddHalves(1); // una mitad
    }

    void AddHalves(int amount) // suma mitades sin pasar del máximo
    {
        if (dead || amount <= 0) // muerto o cantidad inútil
            return;

        int maxHalves = Mathf.Max(1, maxLives) * 2; // tope: vidas máximas en mitades
        if (hpHalves >= maxHalves) // ya está lleno
        {
            if (TimerManager.Instance != null) // hay reloj
                TimerManager.Instance.AddTime(5f); // el objeto lleno regala 5 segundos

            return; // no suma más vida
        }

        hpHalves = Mathf.Min(maxHalves, hpHalves + amount); // suma sin pasar del tope

        if (TimerManager.Instance != null) // hay interfaz
            TimerManager.Instance.SetLives(hpHalves, maxHalves); // redibuja corazones enteros y medios
    }

    void Blink() // baja el alfa a rachas mientras dura la invulnerabilidad
    {
        if (spriteRenderer == null) // no hay sprite
            return;

        Color color = spriteRenderer.color; // color actual, para no perder el tono
        bool blink = Time.time < invulnerableUntil && Mathf.FloorToInt(Time.time * 12f) % 2 == 0; // parpadeo a 12 cambios por segundo
        color.a = blink ? 0.35f : 1f; // semitransparente o opaco
        spriteRenderer.color = color; // lo aplica
    }

    void SetDrag(float value) // rozamiento, con el nombre de campo de la versión
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearDamping = value; // Unity 6 renombró drag a linearDamping
#else
        rb.drag = value; // nombre anterior
#endif
    }

    void OnDrawGizmosSelected() // dibuja el círculo del suelo solo con el jugador seleccionado
    {
        if (groundCheck == null) // sin pies no hay círculo
            return;

        Gizmos.color = Color.green; // color del gizmo
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius); // círculo de comprobación
    }
}
