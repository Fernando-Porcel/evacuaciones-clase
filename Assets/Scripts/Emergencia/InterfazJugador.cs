using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Agranda los textos de OnGUI según la resolución y dibuja el punto de mira.
/// </summary>
public class InterfazJugador : MonoBehaviour
{
    // Sube este número si quieres las letras todavía más grandes.
    const float AUMENTO = 1.35f;

    static float Escala => Mathf.Max(1f, Screen.height / 720f * AUMENTO);
    GestorSimulacro gestorSimulacro;

    // Tamaño de la pantalla medido con la escala ya aplicada.
    public static float Ancho => Screen.width / Escala;
    public static float Alto => Screen.height / Escala;

    void Awake()
    {
        gestorSimulacro = FindAnyObjectByType<GestorSimulacro>();
    }

    void Start()
    {
        ActualizarCursor(Screen.fullScreenMode);
    }

    /// <summary>Debe llamarse al principio de cada OnGUI que muestre texto.</summary>
    public static void Aplicar()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1f));
    }

    // Con la tecla R se reinicia el simulacro en cualquier momento.
    void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            AlternarModoPantalla();

        if (Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    void AlternarModoPantalla()
    {
        FullScreenMode modoDestino;
        if (Screen.fullScreenMode == FullScreenMode.Windowed)
        {
            Resolution resolucionMonitor = Screen.currentResolution;
            modoDestino = FullScreenMode.FullScreenWindow;
            Screen.SetResolution(resolucionMonitor.width, resolucionMonitor.height, modoDestino);
        }
        else
        {
            // Mantiene la ventana dentro de la pantalla y limita su tamaño a 1280 x 720.
            Resolution monitor = Screen.currentResolution;
            const float anchoObjetivo = 1280f;
            const float altoObjetivo = 720f;
            float escala = Mathf.Min(1f, monitor.width * 0.9f / anchoObjetivo, monitor.height * 0.85f / altoObjetivo);
            int ancho = Mathf.Max(640, Mathf.RoundToInt(anchoObjetivo * escala));
            int alto = Mathf.Max(360, Mathf.RoundToInt(altoObjetivo * escala));
            modoDestino = FullScreenMode.Windowed;
            Screen.SetResolution(ancho, alto, modoDestino);
        }

        ActualizarCursor(modoDestino);
    }

    void ActualizarCursor(FullScreenMode modo)
    {
        bool mostrarCursor = modo == FullScreenMode.Windowed ||
                             (gestorSimulacro != null && gestorSimulacro.ResultadoFinalizado);
        Cursor.lockState = mostrarCursor ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = mostrarCursor;
    }

    void OnGUI()
    {
        // El punto de mira permanece durante el simulacro aunque el cursor esté visible en ventana.
        if (gestorSimulacro != null && gestorSimulacro.ResultadoFinalizado)
            return;

        GUI.matrix = Matrix4x4.identity;
        float lado = Mathf.Max(5f, Screen.height / 150f);
        DibujarCuadro(lado + 2f, Color.black);
        DibujarCuadro(lado, Color.white);
        GUI.color = Color.white;
    }

    static void DibujarCuadro(float lado, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect((Screen.width - lado) * 0.5f, (Screen.height - lado) * 0.5f, lado, lado),
            Texture2D.whiteTexture);
    }
}
