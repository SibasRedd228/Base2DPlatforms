using System.Collections; // para la corrutina del destello
using UnityEngine; // motor
using UnityEngine.EventSystems; // EventSystem de la UI
using UnityEngine.InputSystem.UI; // módulo de clics del Input System
using UnityEngine.SceneManagement; // recargar la escena

public class TimerManager : MonoBehaviour // resta tiempo cada frame; a 0 muestra Game Over; FinishPoint llama a Win
{
    public static TimerManager Instance { get; private set; } // único reloj de la escena

    [Header("Tiempo")]
    [Tooltip("Segundos al empezar el nivel. Ejemplo del curso: 60.")]
    public float currentTime = 60f; // segundos que quedan; el nivel lo sube a 150

    [Header("UI (Canvas)")]
    [Tooltip("Componente Text de uGUI. Si usas TextMeshPro, mira la nota de la guía.")]
    public UnityEngine.UI.Text timerText; // texto legado, como pide el curso

    [Tooltip("Panel desactivado en la escena. Se activa al perder.")]
    public GameObject gameOverPanel; // panel de derrota

    [Tooltip("Panel desactivado en la escena. Se activa al ganar.")]
    public GameObject victoryPanel; // panel de victoria

    [Tooltip("Color del texto cuando un checkpoint suma segundos.")]
    public Color bonusColor = new Color(0.25f, 0.9f, 0.4f); // verde del bonus

    [Header("Vidas y objetos")]
    public UnityEngine.UI.Image[] hearts; // iconos de corazón, de izquierda a derecha
    public Sprite heartFull; // corazón entero
    public Sprite heartHalf; // medio corazón
    public Sprite heartEmpty; // corazón vacío
    public UnityEngine.UI.Image[] keyIcons; // no se usan en este nivel; quedan por si hay llaves
    public Sprite[] keyEnabled; // sprite de llave conseguida
    public UnityEngine.UI.Image[] gemIcons; // no se usan; el checkpoint puede encender una
    public UnityEngine.UI.Image[] coinDigits; // dígitos opcionales; el nivel usa texto
    public Sprite[] digitSprites; // sprites hud_0 … hud_9
    public UnityEngine.UI.Text gameOverMessage; // "Se acabó el tiempo" o "Sin vidas"

    [Tooltip("Texto del marcador: objetos recogidos / total del nivel.")]
    public UnityEngine.UI.Text collectibleText; // por ejemplo 0/13

    [Tooltip("Cuántos objetos se pueden recoger en el nivel.")]
    public int collectibleTotal; // monedas colocadas en el nivel

    bool isRunning = true; // el reloj baja mientras esto es verdad
    int coinCount; // monedas recogidas en esta partida
    bool gameEnded; // victoria o derrota ya mostradas
    Color normalColor = Color.white; // color del texto antes del destello
    Coroutine bonusRoutine; // destello verde en curso

    void Awake() // prepara el singleton y esconde los paneles
    {
        if (Instance != null && Instance != this) // ya había otro reloj
        {
            Destroy(gameObject); // este duplicado no hace falta
            return; // no sigue configurando
        }

        Instance = this; // este es el reloj de la partida
        ConfigureUiInput(); // los botones usan el Input System

        if (gameOverPanel != null) // el panel existe
            gameOverPanel.SetActive(false); // empieza oculto, aunque en el editor quedara visible

        if (victoryPanel != null) // el panel existe
            victoryPanel.SetActive(false); // empieza oculto

        if (timerText != null) // hay texto de tiempo
            normalColor = timerText.color; // recuerda el blanco para después del destello

        RefreshTimerText(); // escribe el tiempo inicial
        RefreshCoins(); // escribe 0/total
    }

    void OnDestroy() // al salir de Play o al destruir el objeto
    {
        Time.timeScale = 1f; // timeScale = 0 se quedaría pegado en el editor
        if (Instance == this) // este era el singleton
            Instance = null; // lo suelta
    }

    void ConfigureUiInput() // el botón Reintentar no recibe el clic con el módulo viejo
    {
        EventSystem eventSystem = FindAnyObjectByType<EventSystem>(); // sistema de UI de la escena
        if (eventSystem == null) // no hay EventSystem
            return; // no hay nada que configurar

        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null) // falta el módulo nuevo
        {
            InputSystemUIInputModule module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>(); // lo añade
            module.AssignDefaultActions(); // acciones de ratón y teclado por defecto
        }

        StandaloneInputModule legacy = eventSystem.GetComponent<StandaloneInputModule>(); // módulo viejo
        if (legacy != null) // está en el objeto
            legacy.enabled = false; // se apaga para que no se coma los clics
    }

    void Update() // cada frame resta tiempo
    {
        if (!isRunning) // partida parada
            return; // no resta

        currentTime -= Time.deltaTime; // baja en segundos reales de juego

        if (currentTime <= 0f) // se acabó
        {
            currentTime = 0f; // no muestra números negativos
            RefreshTimerText(); // escribe 0.0
            GameOver(); // panel de derrota por tiempo
            return; // no sigue este frame
        }

        RefreshTimerText(); // actualiza el decimal
    }

    public void AddTime(float amount) // un checkpoint o una moneda suman segundos, una sola vez cada uno
    {
        if (gameEnded || amount <= 0f) // partida cerrada o bonus vacío
            return; // no suma

        currentTime += amount; // aumenta el tiempo que queda
        RefreshTimerText(); // lo muestra ya

        if (bonusRoutine != null) // había un destello a medias
            StopCoroutine(bonusRoutine); // lo corta para reiniciar el color

        bonusRoutine = StartCoroutine(FlashBonus()); // el texto se pone verde un momento
    }

    public bool HasEnded // otras scripts preguntan si la partida ya cerró
    {
        get { return gameEnded; } // true tras ganar o perder
    }

    public void SetLives(int currentHalves, int maxHalves) // 2 mitades = un corazón entero, 1 = medio
    {
        if (hearts == null) // no hay iconos
            return;

        int slots = Mathf.Max(1, (maxHalves + 1) / 2); // cuántos corazones caben
        for (int i = 0; i < hearts.Length; i++) // recorre los iconos de izquierda a derecha
        {
            if (hearts[i] == null) // hueco vacío del array
                continue; // pasa al siguiente

            hearts[i].enabled = i < slots; // esconde iconos de más
            if (heartFull == null || heartEmpty == null) // faltan sprites
                continue; // no cambia el dibujo

            int filled = currentHalves - i * 2; // mitades que le quedan a este corazón
            if (filled >= 2) // le toca entero
                hearts[i].sprite = heartFull; // corazón lleno
            else if (filled == 1 && heartHalf != null) // le queda media
                hearts[i].sprite = heartHalf; // medio corazón
            else // no le queda nada
                hearts[i].sprite = heartEmpty; // corazón vacío
        }
    }

    public void AddCoins(int amount) // suma al contador de objetos recogidos
    {
        if (gameEnded || amount <= 0) // partida cerrada o nada que sumar
            return;

        coinCount = Mathf.Clamp(coinCount + amount, 0, 99); // no pasa de 99
        RefreshCoins(); // reescribe el texto
    }

    public void CollectKey(int index) // enciende el icono de una llave; este nivel no coloca llaves
    {
        if (keyIcons == null || keyEnabled == null) // no hay hud de llaves
            return;

        if (index < 0 || index >= keyIcons.Length || index >= keyEnabled.Length) // índice imposible
            return;

        if (keyIcons[index] != null && keyEnabled[index] != null) // hay icono y sprite
            keyIcons[index].sprite = keyEnabled[index]; // cambia al sprite encendido
    }

    public void CollectGem(int index) // ilumina una gema del hud; este nivel no las usa
    {
        if (gemIcons == null || index < 0 || index >= gemIcons.Length) // no hay gema en ese hueco
            return;

        if (gemIcons[index] != null) // el icono existe
            gemIcons[index].color = Color.white; // quita el tinte apagado
    }

    public void GameOver() // para el reloj y muestra la derrota
    {
        if (gameEnded) // ya se mostró un final
            return; // no lo repite

        if (gameOverMessage != null) // hay texto en el panel
            gameOverMessage.text = currentTime <= 0f ? "Se acabó el tiempo" : "Sin vidas"; // el motivo de la derrota

        EndGame(gameOverPanel); // activa el panel y pausa
    }

    public void Win() // la meta llama aquí
    {
        if (gameEnded) // ya terminó
            return;

        EndGame(victoryPanel); // activa la victoria y pausa
    }

    public void RestartLevel() // OnClick del botón Reintentar; la escena está en Build Settings
    {
        Time.timeScale = 1f; // quita la pausa antes de cargar
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // recarga esta escena
    }

    void EndGame(GameObject panel) // cierre común de victoria y derrota
    {
        gameEnded = true; // no se puede ganar y perder a la vez
        isRunning = false; // el reloj deja de bajar

        if (panel != null) // el panel está asignado
            panel.SetActive(true); // lo muestra

        Time.timeScale = 0f; // pausa la física; los botones de UI siguen recibiendo clics
    }

    void RefreshTimerText() // escribe el tiempo con un decimal
    {
        if (timerText == null) // no hay texto
            return;

        timerText.text = "Tiempo: " + Mathf.Max(0f, currentTime).ToString("0.0"); // un decimal: baja continuo, no de segundo en segundo
    }

    void RefreshCoins() // actualiza el texto recogidos/total y, si existen, los dígitos
    {
        if (collectibleText != null) // hay contador de texto
            collectibleText.text = coinCount + "/" + collectibleTotal; // por ejemplo 3/13

        if (coinDigits == null || coinDigits.Length < 2 || digitSprites == null || digitSprites.Length < 10) // faltan dígitos
            return; // el texto ya basta

        int tens = coinCount / 10; // decena
        int ones = coinCount % 10; // unidad

        if (digitSprites[tens] != null) // hay sprite de esa decena
            coinDigits[0].sprite = digitSprites[tens]; // dígito de la izquierda

        if (digitSprites[ones] != null) // hay sprite de esa unidad
            coinDigits[1].sprite = digitSprites[ones]; // dígito de la derecha
    }

    IEnumerator FlashBonus() // pone el tiempo en verde y lo devuelve al color normal
    {
        if (timerText == null) // no hay texto que teñir
            yield break; // corta la corrutina

        timerText.color = bonusColor; // verde

        yield return new WaitForSeconds(0.35f); // espera tiempo de juego; con timeScale = 0 no avanzaría

        if (timerText != null) // el texto sigue existiendo
            timerText.color = normalColor; // vuelve al blanco
    }
}
