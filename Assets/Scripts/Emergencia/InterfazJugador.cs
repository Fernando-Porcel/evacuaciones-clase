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

    // Tamaño de la pantalla medido con la escala ya aplicada.
    public static float Ancho => Screen.width / Escala;
    public static float Alto => Screen.height / Escala;

    /// <summary>Debe llamarse al principio de cada OnGUI que muestre texto.</summary>
    public static void Aplicar()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1f));
    }

    // Con la tecla R se reinicia el simulacro en cualquier momento.
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    void OnGUI()
    {
        // Sin punto cuando el ratón está libre, por ejemplo en la pantalla de resultados.
        if (Cursor.lockState != CursorLockMode.Locked)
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
