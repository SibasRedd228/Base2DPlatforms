using UnityEngine; // motor

[RequireComponent(typeof(Collider2D))] // los pinchos necesitan un collider
public class Hazard : MonoBehaviour // pinchos: al tocarlos el jugador pierde una vida
{
    void Awake() // al cargar
    {
        Collider2D col = GetComponent<Collider2D>(); // collider del pincho
        col.isTrigger = true; // no empuja: solo avisa del contacto
    }

    void OnTriggerEnter2D(Collider2D other) // algo entró en los pinchos
    {
        PlayerController player = other.GetComponent<PlayerController>(); // busca al jugador
        if (player != null) // es el jugador
            player.LoseLife(); // pierde un corazón; la invulnerabilidad evita el doble golpe
    }
}
