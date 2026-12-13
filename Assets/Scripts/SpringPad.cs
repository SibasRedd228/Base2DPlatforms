using System.Collections; // corrutina que devuelve el sprite
using UnityEngine; // motor

[RequireComponent(typeof(Collider2D))] // el muelle necesita un collider sólido
public class SpringPad : MonoBehaviour // si el jugador cae encima, sale lanzado hacia arriba
{
    [Tooltip("Velocidad vertical del lanzamiento.")]
    public float bounceForce = 16f; // más alto que el salto normal

    public Sprite upSprite; // muelle extendido
    public Sprite downSprite; // muelle comprimido un instante

    SpriteRenderer spriteRenderer; // dibujo
    Collider2D body; // collider sólido, no es trigger

    void Awake() // al cargar
    {
        spriteRenderer = GetComponent<SpriteRenderer>(); // guarda el dibujo
        body = GetComponent<Collider2D>(); // guarda el collider
        body.isTrigger = false; // el jugador se apoya encima, no lo atraviesa

        if (spriteRenderer != null && upSprite != null) // hay dibujo y sprite de reposo
            spriteRenderer.sprite = upSprite; // empieza extendido
    }

    void OnCollisionEnter2D(Collision2D collision) // un cuerpo sólido chocó
    {
        PlayerController player = collision.collider.GetComponent<PlayerController>(); // ¿es el jugador?
        if (player == null) // no lo es
            return; // un enemigo no dispara el muelle

        if (collision.collider.bounds.min.y < body.bounds.center.y) // los pies están por debajo del centro del muelle
            return; // golpeó de lado o desde abajo: no lanza

        player.Bounce(bounceForce); // impulso vertical

        if (spriteRenderer != null && downSprite != null) // hay sprite comprimido
            spriteRenderer.sprite = downSprite; // lo muestra

        StopAllCoroutines(); // corta un retorno anterior si se pisó muy seguido
        StartCoroutine(Release()); // vuelve al sprite de arriba
    }

    IEnumerator Release() // espera y estira el muelle otra vez
    {
        yield return new WaitForSeconds(0.12f); // un instante comprimido

        if (spriteRenderer != null && upSprite != null) // sigue existiendo
            spriteRenderer.sprite = upSprite; // sprite de reposo
    }
}
