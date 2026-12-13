using UnityEngine; // motor

[RequireComponent(typeof(Collider2D))] // el checkpoint necesita un collider
public class Checkpoint : MonoBehaviour // al tocarlo suma tiempo una sola vez y guarda el reaparición
{
    [Tooltip("Segundos que se suman al temporizador.")]
    public float timeBonus = 15f; // segundos que regala

    [Tooltip("Color del sprite después de usarlo.")]
    public Color usedColor = new Color(0.45f, 0.45f, 0.45f); // gris si no hay otro sprite

    [Tooltip("Sprite al activar el checkpoint. Si está vacío, el sprite solo se pone gris.")]
    public Sprite usedSprite; // bandera amarilla tras usarlo

    [Tooltip("Gema del HUD que se enciende. -1 no enciende ninguna.")]
    public int hudGem = -1; // este nivel no enciende gemas

    bool used; // true después del primer contacto, para no farmear tiempo

    void Awake() // al cargar
    {
        Collider2D col = GetComponent<Collider2D>(); // su collider
        col.isTrigger = true; // si no es trigger empuja al jugador y no avisa
    }

    void OnTriggerEnter2D(Collider2D other) // algo entró en el área
    {
        if (used) // ya se usó
            return; // no vuelve a sumar

        if (!other.CompareTag("Player")) // no es el jugador
            return; // un enemigo no activa el checkpoint

        used = true; // a partir de aquí está gastado

        PlayerController player = other.GetComponent<PlayerController>(); // script del jugador
        if (player != null) // lo encontró
            player.SetRespawn(transform.position); // el próximo golpe vuelve aquí

        if (TimerManager.Instance != null) // hay reloj
        {
            TimerManager.Instance.AddTime(timeBonus); // suma los segundos
            if (hudGem >= 0) // este checkpoint enciende una gema
                TimerManager.Instance.CollectGem(hudGem); // la ilumina
        }
        else // no hay reloj
        {
            Debug.LogError("Checkpoint: no hay un TimerManager en la escena."); // aviso en la consola
        }

        SpriteRenderer sprite = GetComponent<SpriteRenderer>(); // dibujo de la bandera
        if (sprite != null) // hay sprite
        {
            if (usedSprite != null) // hay bandera de "ya usado"
                sprite.sprite = usedSprite; // la cambia, por ejemplo a amarilla
            else // no hay otro sprite
                sprite.color = usedColor; // la tiñe de gris
        }

        Collider2D col = GetComponent<Collider2D>(); // el mismo trigger
        if (col != null) // existe
            col.enabled = false; // se apaga el collider, no el objeto: la bandera sigue visible
    }
}
