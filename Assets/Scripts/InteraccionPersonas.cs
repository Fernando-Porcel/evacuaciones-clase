using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Permite ayudar con E a una persona desorientada que el jugador está mirando.
/// </summary>
public class InteraccionPersonas : MonoBehaviour
{
    [SerializeField] Camera camara;
    [SerializeField, Min(0.5f)] float alcance = 3f;

    PersonaDesorientada objetivo;
    int mascaraRaycast;
    GUIStyle estiloAviso;

    void Awake()
    {
        if (camara == null)
            camara = GetComponentInChildren<Camera>();

        mascaraRaycast = Physics.DefaultRaycastLayers;
        int capaJugador = LayerMask.NameToLayer("Jugador");
        if (capaJugador >= 0)
            mascaraRaycast &= ~(1 << capaJugador);
    }

    void Update()
    {
        objetivo = null;
        if (camara == null)
            return;

        Ray rayo = new Ray(camara.transform.position, camara.transform.forward);
        if (Physics.Raycast(rayo, out RaycastHit impacto, alcance, mascaraRaycast, QueryTriggerInteraction.Ignore))
        {
            PersonaDesorientada persona = impacto.collider.GetComponentInParent<PersonaDesorientada>();
            if (persona != null && persona.EsperandoAyuda)
                objetivo = persona;
        }

        if (objetivo != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            objetivo.AceptarAyuda(transform);
            objetivo = null;
        }
    }

    void OnGUI()
    {
        if (objetivo == null || !objetivo.EsperandoAyuda)
            return;

        InterfazJugador.Aplicar();
        if (estiloAviso == null)
        {
            estiloAviso = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                wordWrap = true
            };
        }

        Rect aviso = new Rect(InterfazJugador.Ancho * 0.5f - 260f, InterfazJugador.Alto - 96f, 520f, 48f);
        string mensaje = $"Presiona E para guiar a {objetivo.Cargo} (+{objetivo.PuntosRescate} puntos)";
        GUI.Box(aviso, mensaje, estiloAviso);
    }
}
