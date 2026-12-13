using UnityEngine; // motor

[RequireComponent(typeof(Rigidbody2D))] // el enemigo se mueve con física
[RequireComponent(typeof(Collider2D))] // y choca con el jugador
public class Enemy : MonoBehaviour // patrulla; muere solo si el jugador cae encima; un golpe de lado quita una vida
{
    [Tooltip("Velocidad de patrulla, en unidades por segundo.")]
    public float moveSpeed = 1.5f; // lento, para poder saltarle

    [Tooltip("Impulso hacia arriba que recibe el jugador al aplastarlo.")]
    public float bounceForce = 9f; // rebote del pisotón

    [Tooltip("1 camina a la derecha, -1 a la izquierda.")]
    public int startDirection = -1; // sentido inicial

    [Tooltip("Capa del suelo. La misma Ground que usa el jugador.")]
    public LayerMask groundLayer; // para mirar si hay suelo delante

    [Header("Sprites")]
    public Sprite walkSpriteA; // primer frame de andar
    public Sprite walkSpriteB; // segundo frame de andar
    public Sprite deadSprite; // aplastado

    [Tooltip("Segundos entre los dos sprites de caminar.")]
    public float walkFrameTime = 0.16f; // ritmo del paso

    [Tooltip("Si es verdad, vuela: sin gravedad y sin mirar el suelo.")]
    public bool flying; // las moscas

    [Tooltip("Si rightLimit es mayor que leftLimit, da la vuelta en esos extremos.")]
    public float leftLimit; // tope izquierdo, en coordenadas del mundo

    [Tooltip("Extremo derecho de la patrulla, en coordenadas del mundo.")]
    public float rightLimit; // tope derecho

    Rigidbody2D rb; // cuerpo
    SpriteRenderer spriteRenderer; // dibujo
    Collider2D body; // collider para saber la altura del pisotón
    int direction = -1; // 1 derecha, -1 izquierda
    bool dead; // ya aplastado
    float frameTimer; // tiempo acumulado del frame
    bool showFrameA = true; // qué sprite de andar se muestra

    void Awake() // al cargar
    {
        rb = GetComponent<Rigidbody2D>(); // cuerpo físico
        spriteRenderer = GetComponent<SpriteRenderer>(); // dibujo
        body = GetComponent<Collider2D>(); // collider

        direction = startDirection >= 0 ? 1 : -1; // normaliza a 1 o -1

        if (groundLayer.value == 0) // nadie asignó la capa
            groundLayer = 1 << 6; // capa 6, Ground de este proyecto

        rb.bodyType = RigidbodyType2D.Dynamic; // lo mueve la física
        rb.gravityScale = flying ? 0f : 3f; // la mosca no cae; el que camina sí
        rb.constraints = RigidbodyConstraints2D.FreezeRotation; // no gira
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // no atraviesa al jugador
        rb.interpolation = RigidbodyInterpolation2D.Interpolate; // dibujo suave
        SetDrag(0f); // sin rozamiento, para que la velocidad mandada no se frene

        body.isTrigger = false; // choca de verdad, así el pisotón es una colisión

        if (spriteRenderer != null && walkSpriteA != null) // hay dibujo inicial
            spriteRenderer.sprite = walkSpriteA; // primer frame
    }

    void Update() // dibujo, no física
    {
        if (dead) // aplastado: deja de animar
            return;

        AnimateWalk(); // alterna los dos sprites
        FlipFacing(); // mira hacia donde camina
    }

    void FixedUpdate() // mueve la patrulla
    {
        if (dead) // ya no anda
            return;

        if (rightLimit > leftLimit) // tiene topes marcados
        {
            if (transform.position.x <= leftLimit) // llegó al borde izquierdo
                direction = 1; // gira a la derecha
            else if (transform.position.x >= rightLimit) // llegó al borde derecho
                direction = -1; // gira a la izquierda
        }
        else if (!flying && !HasGroundAhead()) // sin topes, y el suelo se acaba
        {
            direction = -direction; // gira antes de caerse por un hueco
        }

        Vector2 velocity = GetVelocity(); // velocidad actual
        velocity.x = direction * moveSpeed; // marcha constante
        if (flying) // es mosca
            velocity.y = 0f; // se queda a su altura
        SetVelocity(velocity); // la escribe
    }

    void OnCollisionEnter2D(Collision2D collision) // chocó con algo
    {
        if (dead) // ya está muerto
            return; // no quita más vidas

        PlayerController player = collision.collider.GetComponent<PlayerController>(); // ¿el collider es del jugador?
        if (player == null) // a veces el collider es un hijo
            player = collision.collider.GetComponentInParent<PlayerController>(); // busca en el padre

        if (player == null) // no era el jugador
        {
            TurnIfWall(collision); // si chocó una pared, da la vuelta
            return;
        }

        float feet = collision.collider.bounds.min.y; // suela del jugador
        float mid = body.bounds.center.y; // centro del enemigo
        bool fromAbove = feet >= mid - 0.05f; // los pies están por encima del centro: pisotón
        bool falling = player.VerticalSpeed <= 0.35f; // baja o casi no sube

        if (fromAbove && falling) // pisotón válido
        {
            Die(); // el enemigo muere
            player.Bounce(bounceForce); // el jugador rebota
            return; // no le quita vida
        }

        if (!player.IsInvulnerable) // golpe de lado y no está parpadeando
            player.LoseLife(); // pierde un corazón
    }

    void TurnIfWall(Collision2D collision) // da la vuelta si la pared está delante
    {
        for (int i = 0; i < collision.contactCount; i++) // cada punto de contacto
        {
            Vector2 normal = collision.GetContact(i).normal; // la normal apunta hacia el enemigo
            if (Mathf.Abs(normal.x) > 0.5f && normal.x * direction < 0f) // pared vertical en contra de la marcha
            {
                direction = -direction; // gira
                return; // con un contacto basta
            }
        }
    }

    bool HasGroundAhead() // true si delante y un poco abajo hay suelo
    {
        float reach = Mathf.Abs(transform.localScale.x) * 0.28f; // sale un poco del cuerpo
        Vector2 origin = (Vector2)transform.position + new Vector2(direction * reach, -0.05f); // origen del rayo, hacia donde mira
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 0.7f, groundLayer); // rayo corto hacia abajo
        return hit.collider != null; // hay plataforma
    }

    void AnimateWalk() // cambia entre los dos sprites de andar
    {
        if (spriteRenderer == null || walkSpriteA == null || walkSpriteB == null) // faltan piezas
            return;

        frameTimer += Time.deltaTime; // acumula tiempo
        if (frameTimer < walkFrameTime) // todavía no toca cambiar
            return;

        frameTimer = 0f; // reinicia el contador
        showFrameA = !showFrameA; // alterna
        spriteRenderer.sprite = showFrameA ? walkSpriteA : walkSpriteB; // pone el frame que toca
    }

    void FlipFacing() // el signo de la escala X sigue a la dirección
    {
        Vector3 scale = transform.localScale; // escala actual
        float width = Mathf.Abs(scale.x); // ancho positivo
        if (width < 0.01f) // escala rara de cero
            width = 1f; // evita dejarlo invisible

        transform.localScale = new Vector3(direction > 0 ? width : -width, scale.y, scale.z); // derecha positiva, izquierda negativa
    }

    void Die() // pisotón: se aplasta y desaparece
    {
        dead = true; // ya no patrulla ni hace daño

        if (spriteRenderer != null && deadSprite != null) // hay sprite muerto
            spriteRenderer.sprite = deadSprite; // lo muestra

        if (body != null) // hay collider
            body.enabled = false; // no vuelve a chocar

        rb.simulated = false; // la física lo suelta

        Vector3 scale = transform.localScale; // escala actual
        transform.localScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y) * 0.45f, scale.z); // lo aplasta en Y

        Destroy(gameObject, 0.35f); // lo borra tras un instante
    }

    void SetVelocity(Vector2 velocity) // escribe la velocidad según la versión de Unity
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity; // Unity 6
#else
        rb.velocity = velocity; // versiones anteriores
#endif
    }

    Vector2 GetVelocity() // lee la velocidad según la versión
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity; // Unity 6
#else
        return rb.velocity; // versiones anteriores
#endif
    }

    void SetDrag(float value) // rozamiento según la versión
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearDamping = value; // Unity 6 renombró drag
#else
        rb.drag = value; // nombre anterior
#endif
    }
}
