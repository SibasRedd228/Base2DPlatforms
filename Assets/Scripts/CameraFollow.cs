using UnityEngine; // motor

public class CameraFollow : MonoBehaviour // sigue al jugador; LateUpdate va después del movimiento para que no tiemble
{
    [Tooltip("Arrastra aquí el transform del Player.")]
    public Transform target; // el jugador

    [Tooltip("Separación respecto al jugador. Z negativa: la cámara mira la escena.")]
    public Vector3 offset = new Vector3(0f, 1.5f, -10f); // un poco por encima, y detrás en Z

    [Tooltip("Segundos aproximados para alcanzar al jugador. 0 = pegada.")]
    public float smoothTime = 0.12f; // suavizado corto

    Vector3 smoothVelocity; // la usa SmoothDamp; no hace falta tocarla

    static readonly Color SkyColor = new Color(0.53f, 0.8f, 0.98f, 1f); // cielo azul plano, sin degradado

    void Awake() // al cargar la cámara
    {
        Camera cam = GetComponent<Camera>(); // la cámara de este objeto
        if (cam != null) // es una cámara
        {
            cam.clearFlags = CameraClearFlags.SolidColor; // un solo color; el sprite del castillo hacía un degradado azul a gris
            cam.backgroundColor = SkyColor; // azul claro
        }

        GameObject paintedSky = GameObject.Find("Background"); // un fondo pintado, si alguien lo nombró así
        if (paintedSky != null) // existe
            paintedSky.SetActive(false); // se apaga para que no tape el color plano
    }

    void LateUpdate() // después de mover al jugador
    {
        if (target == null) // no hay a quién seguir
            return;

        Vector3 goal = new Vector3( // punto al que quiere ir la cámara
            target.position.x + offset.x, // misma X que el jugador, más el desplazamiento
            target.position.y + offset.y, // un poco por encima
            offset.z); // Z fija y negativa

        if (smoothTime <= 0f) // sin suavizado
        {
            transform.position = goal; // se pega al jugador
            return;
        }

        transform.position = Vector3.SmoothDamp( // se acerca sin saltos
            transform.position, // desde donde está
            goal, // hacia el objetivo
            ref smoothVelocity, // velocidad interna del suavizado
            smoothTime); // tiempo aproximado
    }
}
