using UnityEngine; // motor

[RequireComponent(typeof(Collider2D))] // el objeto necesita un área de recogida
public class Pickup : MonoBehaviour // moneda o medio corazón; el trigger se apaga para no recogerlo dos veces
{
    [Tooltip("Segundos que suma al temporizador.")]
    public float timeBonus; // las monedas suman 2 o 3 segundos

    [Tooltip("Si es verdad, suma una vida (o 5 s si ya está al máximo).")]
    public bool extraLife; // corazón entero; este nivel no coloca ninguno

    [Tooltip("Si es verdad, suma medio corazón (o 5 s si ya está al máximo).")]
    public bool halfLife; // mitad de corazón

    [Tooltip("Monedas que suma el marcador.")]
    public int coins; // 1 en las monedas, 0 en los corazones

    [Tooltip("Índice de llave en el HUD. -1 si no es una llave.")]
    public int keyIndex = -1; // -1: no es llave

    [Tooltip("Índice de gema en el HUD. -1 si no enciende una gema.")]
    public int gemIndex = -1; // -1: no es gema

    bool used; // ya recogido

    void Awake() // al cargar
    {
        Collider2D col = GetComponent<Collider2D>(); // su área
        col.isTrigger = true; // no empuja al jugador
    }

    void OnTriggerEnter2D(Collider2D other) // algo entró
    {
        if (used || !other.CompareTag("Player")) // ya recogido, o no es el jugador
            return; // no hace nada

        used = true; // no se puede recoger otra vez

        PlayerController player = other.GetComponent<PlayerController>(); // script del jugador
        if (halfLife && player != null) // es media vida
            player.AddHalfLife(); // suma una mitad, o 5 s si ya está lleno
        else if (extraLife && player != null) // es una vida entera
            player.AddLife(); // suma un corazón

        if (TimerManager.Instance != null) // hay reloj y contador
        {
            if (timeBonus > 0f) // la moneda también da tiempo
                TimerManager.Instance.AddTime(timeBonus); // suma los segundos

            if (coins > 0) // cuenta para el marcador
                TimerManager.Instance.AddCoins(coins); // sube el contador

            if (keyIndex >= 0) // es una llave
                TimerManager.Instance.CollectKey(keyIndex); // enciende su icono

            if (gemIndex >= 0) // es una gema
                TimerManager.Instance.CollectGem(gemIndex); // ilumina su icono
        }

        Collider2D col = GetComponent<Collider2D>(); // el trigger
        if (col != null) // existe
            col.enabled = false; // ya no detecta

        SpriteRenderer sprite = GetComponent<SpriteRenderer>(); // el dibujo
        if (sprite != null) // existe
            sprite.enabled = false; // lo esconde al momento

        Destroy(gameObject, 0.05f); // borra el objeto un instante después
    }
}
