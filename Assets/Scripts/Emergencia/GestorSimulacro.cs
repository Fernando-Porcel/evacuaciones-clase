using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Cuenta el resultado de la evacuación y ofrece una forma clara de reiniciar.
/// </summary>
public class GestorSimulacro : MonoBehaviour
{
    const float RADIO_ZONA_SEGURA = 5f;
    const float DIFERENCIA_ALTURA_MAXIMA = 2f;
    const float ESPERA_MINIMA_GRUPO = 12f;
    const float ESPERA_MAXIMA_RESCATE = 30f;

    [Header("Objetivo")]
    [SerializeField, Min(1)] int rescatesNecesariosParaExito = 1;
    [SerializeField, Min(30f)] float limiteSegundos = 180f;
    [SerializeField, Min(0f)] float esperaEnPuntoEncuentro = 12f;

    readonly HashSet<PersonaEvacuando> personasSalvadas = new HashSet<PersonaEvacuando>();
    readonly HashSet<PersonaDesorientada> rescatesCompletados = new HashSet<PersonaDesorientada>();

    Transform jugador;
    Transform puntoEncuentro;
    SaludJugador saludJugador;
    ControladorPrimeraPersona controlador;
    HumoAmbiente humo;
    BloqueoRuta bloqueoRuta;
    PersonaEvacuando[] personas;
    int personasTotales;
    int rescatesTotales;
    bool misionExtintor;
    bool misionPulsador;
    bool emergenciaIniciada;
    bool esperandoResultado;
    bool llegadaDentroDelLimite;
    bool resultadoFinal;
    bool exito;
    string motivoResultado = string.Empty;
    float tiempoInicio;
    float tiempoLlegada;
    float tiempoFinal;
    GUIStyle estiloTitulo;
    GUIStyle estiloTexto;
    GUIStyle estiloEstado;
    GUIStyle estiloBoton;

    public int PersonasSalvadas => personasSalvadas.Count;
    public int MisionesCompletadas => rescatesCompletados.Count + (misionPulsador ? 1 : 0) + (misionExtintor ? 1 : 0);
    public int MisionesTotales => rescatesTotales + 2;

    void Awake()
    {
        saludJugador = FindAnyObjectByType<SaludJugador>();
        if (saludJugador != null)
        {
            jugador = saludJugador.transform;
            controlador = saludJugador.GetComponent<ControladorPrimeraPersona>();
        }

        GameObject objetoPunto = GameObject.Find("Punto de encuentro exterior");
        if (objetoPunto != null)
            puntoEncuentro = objetoPunto.transform;

        humo = FindAnyObjectByType<HumoAmbiente>();
        bloqueoRuta = FindAnyObjectByType<BloqueoRuta>();
        personas = FindObjectsByType<PersonaEvacuando>();
        personasTotales = personas.Length;
        rescatesTotales = FindObjectsByType<PersonaDesorientada>().Length;
    }

    /// <summary>Empieza a medir el simulacro cuando suena la alarma.</summary>
    public void IniciarSimulacro()
    {
        if (emergenciaIniciada || resultadoFinal)
            return;

        emergenciaIniciada = true;
        tiempoInicio = Time.time;
    }

    /// <summary>Cuenta una persona cuando llega de verdad al punto de encuentro.</summary>
    public void RegistrarPersonaSalvada(PersonaEvacuando persona)
    {
        if (persona == null)
            return;

        personasSalvadas.Add(persona);
    }

    /// <summary>Completa una misión de rescate cuando la persona guiada ya está a salvo.</summary>
    public void RegistrarRescate(PersonaDesorientada persona)
    {
        if (persona != null)
            rescatesCompletados.Add(persona);
    }

    /// <summary>El extintor completa la misión extra al apagar el fuego pequeño.</summary>
    public void RegistrarMisionExtintor()
    {
        misionExtintor = true;
    }

    public void RegistrarMisionPulsador()
    {
        misionPulsador = true;
    }

    public void RegistrarMuerteJugador()
    {
        Finalizar(false, "Te quedaste sin vida antes de llegar al punto de encuentro.");
    }

    void Update()
    {
        if (!emergenciaIniciada || resultadoFinal)
            return;

        RegistrarPersonasEnZonaSegura();

        float tiempoTranscurrido = Time.time - tiempoInicio;
        bool llegoAlPunto = jugador != null && puntoEncuentro != null && EstaEnZonaSegura(jugador);

        if (llegoAlPunto)
        {
            if (!esperandoResultado)
            {
                esperandoResultado = true;
                tiempoLlegada = Time.time;
                llegadaDentroDelLimite = tiempoTranscurrido <= limiteSegundos;
            }

            if (!llegadaDentroDelLimite)
            {
                Finalizar(false, "Se agotaron los tres minutos antes de llegar al punto de encuentro.");
                return;
            }

            bool rescateMinimoCumplido = rescatesCompletados.Count >= rescatesNecesariosParaExito;
            float esperaMinima = Mathf.Max(ESPERA_MINIMA_GRUPO, esperaEnPuntoEncuentro);

            // La cuenta se congela al llegar a la zona segura mientras el grupo termina de reunirse.
            if (Time.time - tiempoLlegada < esperaMinima)
                return;

            // Si una persona guiada todavía está llegando, dale tiempo a completar su recorrido.
            if (!rescateMinimoCumplido && Time.time - tiempoLlegada < ESPERA_MAXIMA_RESCATE)
                return;

            string motivo = rescateMinimoCumplido
                ? "Llegaste a salvo al punto de encuentro y rescataste a una persona."
                : "Llegaste al punto de encuentro, pero ninguna persona guiada alcanzó la zona segura.";
            Finalizar(rescateMinimoCumplido, motivo);
            return;
        }

        esperandoResultado = false;

        if (tiempoTranscurrido >= limiteSegundos)
            Finalizar(false, "Se agotaron los tres minutos de evacuación.");
    }

    void RegistrarPersonasEnZonaSegura()
    {
        if (puntoEncuentro == null || personas == null)
            return;

        foreach (PersonaEvacuando persona in personas)
        {
            if (persona == null || !EstaEnZonaSegura(persona.transform))
                continue;

            personasSalvadas.Add(persona);

            PersonaDesorientada rescatable = persona.GetComponent<PersonaDesorientada>();
            if (rescatable != null && rescatable.FueGuiada)
                rescatable.ConfirmarRescate();
        }
    }

    bool EstaEnZonaSegura(Transform objetivo)
    {
        Vector2 posicionObjetivo = new Vector2(objetivo.position.x, objetivo.position.z);
        Vector2 posicionPunto = new Vector2(puntoEncuentro.position.x, puntoEncuentro.position.z);
        return Vector2.Distance(posicionObjetivo, posicionPunto) <= RADIO_ZONA_SEGURA &&
               Mathf.Abs(objetivo.position.y - puntoEncuentro.position.y) <= DIFERENCIA_ALTURA_MAXIMA;
    }

    void Finalizar(bool fueExito, string motivo)
    {
        if (resultadoFinal)
            return;

        resultadoFinal = true;
        exito = fueExito;
        motivoResultado = motivo;
        float instanteFin = fueExito && esperandoResultado ? tiempoLlegada : Time.time;
        tiempoFinal = emergenciaIniciada ? instanteFin - tiempoInicio : 0f;

        if (controlador != null)
            controlador.enabled = false;
        if (humo != null)
            humo.Desactivar();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnGUI()
    {
        PrepararEstilos();

        if (resultadoFinal)
        {
            DibujarResultados();
            return;
        }

        if (emergenciaIniciada)
            DibujarObjetivos();
    }

    void DibujarObjetivos()
    {
        const float ancho = 360f;
        const float alto = 195f;
        Rect caja = new Rect(14f, 14f, ancho, alto);
        GUI.Box(caja, GUIContent.none);

        float instanteActual = esperandoResultado ? tiempoLlegada : Time.time;
        float tiempo = Mathf.Max(0f, instanteActual - tiempoInicio);
        GUI.Label(new Rect(caja.x + 12f, caja.y + 8f, ancho - 24f, 24f), "SIMULACRO", estiloTitulo);
        GUI.Label(new Rect(caja.x + 12f, caja.y + 34f, ancho - 24f, 20f), $"Tiempo: {FormatearTiempo(tiempo)} / {FormatearTiempo(limiteSegundos)}", estiloTexto);
        GUI.Label(new Rect(caja.x + 12f, caja.y + 55f, ancho - 24f, 20f), $"Personas a salvo: {personasSalvadas.Count}/{personasTotales}", estiloTexto);
        GUI.Label(new Rect(caja.x + 12f, caja.y + 76f, ancho - 24f, 20f), $"Rescates: {rescatesCompletados.Count}/{rescatesTotales}   Misiones: {MisionesCompletadas}/{MisionesTotales}", estiloTexto);

        string objetivo = esperandoResultado
            ? "Grupo llegando; tiempo pausado en la zona segura."
            : "Objetivo: rescata al menos a una persona y llega al punto de encuentro.";
        GUI.Label(new Rect(caja.x + 12f, caja.y + 101f, ancho - 24f, 36f), objetivo, estiloTexto);

        string estadoRuta = bloqueoRuta != null && bloqueoRuta.Bloqueado
            ? "Ruta parcialmente bloqueada: rodea los escombros."
            : "Extra: apaga el fuego pequeño con el extintor.";
        GUI.Label(new Rect(caja.x + 12f, caja.y + 146f, ancho - 24f, 32f), estadoRuta, estiloTexto);
    }

    void DibujarResultados()
    {
        float ancho = Mathf.Min(560f, Screen.width - 32f);
        float alto = 320f;
        Rect caja = new Rect((Screen.width - ancho) * 0.5f, (Screen.height - alto) * 0.5f, ancho, alto);
        GUI.Box(caja, GUIContent.none);

        GUI.Label(new Rect(caja.x + 24f, caja.y + 22f, ancho - 48f, 46f), exito ? "¡GANASTE!" : "¡PERDISTE!", estiloTitulo);
        GUI.Label(new Rect(caja.x + 24f, caja.y + 74f, ancho - 48f, 44f), motivoResultado, estiloEstado);
        GUI.Label(new Rect(caja.x + 24f, caja.y + 126f, ancho - 48f, 26f), $"Tiempo de evacuación: {FormatearTiempo(tiempoFinal)}", estiloTexto);
        GUI.Label(new Rect(caja.x + 24f, caja.y + 158f, ancho - 48f, 26f), $"Personas salvadas: {personasSalvadas.Count}/{personasTotales}", estiloTexto);
        GUI.Label(new Rect(caja.x + 24f, caja.y + 190f, ancho - 48f, 26f), $"Misiones cumplidas: {MisionesCompletadas}/{MisionesTotales}", estiloTexto);

        if (GUI.Button(new Rect(caja.x + (ancho - 250f) * 0.5f, caja.y + 258f, 250f, 44f), "Reiniciar simulacro", estiloBoton))
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    void PrepararEstilos()
    {
        if (estiloTitulo != null)
            return;

        estiloTitulo = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        estiloTexto = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true
        };
        estiloEstado = new GUIStyle(estiloTexto)
        {
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        estiloBoton = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold
        };
    }

    static string FormatearTiempo(float segundos)
    {
        int total = Mathf.FloorToInt(segundos);
        return $"{total / 60:00}:{total % 60:00}";
    }
}
