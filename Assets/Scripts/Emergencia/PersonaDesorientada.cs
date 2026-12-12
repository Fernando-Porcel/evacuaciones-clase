using UnityEngine;

/// <summary>
/// Hace que una persona espere ayuda al sonar la alarma y destaque visualmente.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PersonaEvacuando))]
public class PersonaDesorientada : MonoBehaviour
{
    [SerializeField] Renderer cuerpo;
    [SerializeField] Color colorNecesitaAyuda = new Color(1f, 0.48f, 0.08f, 1f);

    PersonaEvacuando persona;
    MaterialPropertyBlock bloqueMaterial;
    bool esperandoAyuda;
    bool ayudaAceptada;
    bool rescateConfirmado;

    public bool EsperandoAyuda => esperandoAyuda;
    public bool FueGuiada => ayudaAceptada;

    void Awake()
    {
        persona = GetComponent<PersonaEvacuando>();
        if (cuerpo == null)
            cuerpo = GetComponentInChildren<Renderer>(true);

        bloqueMaterial = new MaterialPropertyBlock();
    }

    /// <summary>
    /// La alarma detiene a esta persona hasta que el jugador la guíe.
    /// </summary>
    public void IniciarEmergencia(Transform puntoEncuentro)
    {
        if (persona == null)
            persona = GetComponent<PersonaEvacuando>();

        persona.ConfigurarPuntoEncuentro(puntoEncuentro);
        persona.EsperarAyuda();
        esperandoAyuda = true;
        Resaltar();
    }

    /// <summary>
    /// Empieza a seguir al jugador que se acercó y pulsó E.
    /// </summary>
    public bool AceptarAyuda(Transform jugador)
    {
        if (!esperandoAyuda || jugador == null || persona == null)
            return false;

        esperandoAyuda = false;
        ayudaAceptada = true;
        persona.SeguirJugador(jugador);
        return true;
    }

    /// <summary>Registra el rescate cuando esta persona guiada alcanza el punto seguro.</summary>
    public void ConfirmarRescate()
    {
        if (!ayudaAceptada || rescateConfirmado)
            return;

        rescateConfirmado = true;
        GestorSimulacro gestor = FindAnyObjectByType<GestorSimulacro>();
        if (gestor != null)
            gestor.RegistrarRescate(this);
    }

    void Resaltar()
    {
        if (cuerpo == null)
            return;

        cuerpo.GetPropertyBlock(bloqueMaterial);
        bloqueMaterial.SetColor("_BaseColor", colorNecesitaAyuda);
        bloqueMaterial.SetColor("_Color", colorNecesitaAyuda);
        cuerpo.SetPropertyBlock(bloqueMaterial);
    }
}
