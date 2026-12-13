using UnityEngine; // motor

[RequireComponent(typeof(Collider2D))] // la meta necesita un collider
public class FinishPoint : MonoBehaviour // no suma tiempo: para el reloj y muestra la victoria; va aparte del checkpoint
{
    [Tooltip("Color del sprite cuando el jugador llega.")]
    public Color reachedColor = new Color(1f, 0.85f, 0.2f); // dorado al llegar

    bool reached; // true tras el primer contacto

    void Awake() // al cargar
    {
        Collider2D col = GetComponent<Collider2D>(); // su collider
        col.isTrigger = true; // el jugador lo atraviesa
    }

    void OnTriggerEnter2D(Collider2D other) // algo entró
    {
        if (reached) // ya se cruzó la meta
            return; // no llama a Win otra vez

        if (!other.CompareTag("Player")) // no es el jugador
            return; // un enemigo no gana el nivel

        reached = true; // la meta queda usada

        SpriteRenderer sprite = GetComponent<SpriteRenderer>(); // bandera verde
        if (sprite != null) // hay dibujo
            sprite.color = reachedColor; // lo tiñe

        Collider2D col = GetComponent<Collider2D>(); // el trigger
        if (col != null) // existe
            col.enabled = false; // no se puede volver a cruzar

        if (TimerManager.Instance != null) // hay reloj
            TimerManager.Instance.Win(); // para el tiempo y muestra la victoria
        else // falta el reloj
            Debug.LogError("FinishPoint: no hay un TimerManager en la escena."); // aviso
    }
}
