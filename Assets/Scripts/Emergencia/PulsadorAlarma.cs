using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Permite activar la alarma manualmente como misión extra antes del aviso automático.
/// </summary>
public class PulsadorAlarma : MonoBehaviour
{
    [SerializeField, Min(0.5f)] float alcance = 1.8f;

    Transform jugador;
    GestorEmergencia gestorEmergencia;
    GestorSimulacro gestorSimulacro;
    bool activado;
    bool jugadorCerca;
    GUIStyle estiloAviso;

    void Awake()
    {
        SaludJugador salud = FindAnyObjectByType<SaludJugador>();
        if (salud != null)
            jugador = salud.transform;

        gestorEmergencia = FindAnyObjectByType<GestorEmergencia>();
        gestorSimulacro = FindAnyObjectByType<GestorSimulacro>();
    }

    void Update()
    {
        if (activado || jugador == null)
            return;

        if (gestorEmergencia != null && gestorEmergencia.EmergenciaIniciada)
        {
            jugadorCerca = false;
            return;
        }

        jugadorCerca = Vector3.Distance(transform.position, jugador.position + Vector3.up * 0.6f) <= alcance;
        if (!jugadorCerca || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        activado = true;
        if (gestorSimulacro != null)
            gestorSimulacro.RegistrarMisionPulsador();

        if (gestorEmergencia != null)
            gestorEmergencia.IniciarEmergencia();
    }

    void OnGUI()
    {
        if (!jugadorCerca || activado)
            return;

        InterfazJugador.Aplicar();
        if (estiloAviso == null)
        {
            estiloAviso = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16
            };
        }

        GUI.Box(new Rect(InterfazJugador.Ancho * 0.5f - 190f, InterfazJugador.Alto - 84f, 380f, 40f),
            "E: activar alarma (misión opcional)", estiloAviso);
    }
}
