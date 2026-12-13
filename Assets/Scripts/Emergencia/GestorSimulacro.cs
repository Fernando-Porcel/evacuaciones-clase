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

    [Header("Objetivo")]
    [SerializeField, Min(1)] int rescatesNecesariosParaExito = 6;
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
    PersonaDesorientada[] objetivosRescate;
    int personasTotales;
    int rescatesTotales;
    int puntajeTotal;
    int puntajeMaximo;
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
    GUIStyle estiloHud;
    GUIStyle estiloEstado;
    GUIStyle estiloBoton;

    public int PersonasSalvadas => personasSalvadas.Count;
    public int MisionesCompletadas => rescatesCompletados.Count + (misionPulsador ? 1 : 0) + (misionExtintor ? 1 : 0);
    public int MisionesTotales => rescatesTotales + 2;
    public int PuntajeTotal => puntajeTotal;
    public int PuntajeMaximo => puntajeMaximo;

    void Awake()
    {
        // Las personas están repartidas en 4 pisos: hacen falta al menos 6 minutos.
        limiteSegundos = Mathf.Max(limiteSegundos, 360f);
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
        objetivosRescate = FindObjectsByType<PersonaDesorientada>();
        rescatesTotales = objetivosRescate.Length;
        rescatesNecesariosParaExito = Mathf.Max(1, rescatesTotales);
        foreach (PersonaDesorientada objetivo in objetivosRescate)
        {
            if (objetivo != null)
                puntajeMaximo += objetivo.PuntosRescate;
        }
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
        if (persona == null || !rescatesCompletados.Add(persona))
            return;

        puntajeTotal += persona.PuntosRescate;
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
        bool todosRescatados = rescatesTotales > 0 &&
                               rescatesCompletados.Count >= rescatesNecesariosParaExito;

        // Cada entrega aumenta el avance, pero el resultado solo aparece al completar las seis.
        if (llegoAlPunto && todosRescatados)
        {
            if (!esperandoResultado)
            {
                esperandoResultado = true;
                tiempoLlegada = Time.time;
                llegadaDentroDelLimite = tiempoTranscurrido <= limiteSegundos;
            }

            if (!llegadaDentroDelLimite)
            {
                Finalizar(false, "Se agotó el tiempo antes de llegar al punto de encuentro.");
                return;
            }

            float esperaMinima = Mathf.Max(ESPERA_MINIMA_GRUPO, esperaEnPuntoEncuentro);

            // La cuenta se congela al completar el objetivo y llegar con todo el grupo.
            if (Time.time - tiempoLlegada < esperaMinima)
                return;

            Finalizar(true, "Llegaste al punto de encuentro con las seis personas a salvo.");
            return;
        }

        esperandoResultado = false;

        if (tiempoTranscurrido >= limiteSegundos)
        {
            int personasPendientes = Mathf.Max(0, rescatesNecesariosParaExito - rescatesCompletados.Count);
            string motivo = personasPendientes > 0
                ? $"Se agotó el tiempo; faltaron {personasPendientes} personas por rescatar."
                : "Se agotó el tiempo antes de llegar al punto de encuentro.";
            Finalizar(false, motivo);
        }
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
        InterfazJugador.Aplicar();
        PrepararEstilos();

        if (resultadoFinal)
        {
            DibujarResultados();
            return;
        }

        if (emergenciaIniciada)
        {
            DibujarObjetivos();
            DibujarMision();
        }
    }

    /// <summary>Lista dónde está cada persona que falta por rescatar.</summary>
    void DibujarMision()
    {
        SortedDictionary<string, int> pendientes = new SortedDictionary<string, int>();
        int siguiendo = 0;
        foreach (PersonaDesorientada persona in objetivosRescate)
        {
            if (persona == null || rescatesCompletados.Contains(persona))
                continue;

            if (persona.FueGuiada)
            {
                siguiendo++;
                continue;
            }

            pendientes.TryGetValue(persona.Lugar, out int cantidad);
            pendientes[persona.Lugar] = cantidad + 1;
        }

        string texto = "MISIÓN";
        foreach (KeyValuePair<string, int> lugar in pendientes)
            texto += $"\n• {lugar.Key} ({lugar.Value})";

        if (siguiendo > 0)
            texto += $"\nTe siguen: {siguiendo}";
        else if (pendientes.Count == 0)
            texto = "¡Todos a salvo!";

        const float ancho = 220f;
        float alto = estiloHud.CalcHeight(new GUIContent(texto), ancho - 16f) + 10f;
        Rect caja = new Rect(InterfazJugador.Ancho - ancho - 8f, 8f, ancho, alto);
        GUI.Box(caja, GUIContent.none);
        GUI.Label(new Rect(caja.x + 8f, caja.y + 5f, ancho - 16f, alto - 10f), texto, estiloHud);
    }

    void DibujarObjetivos()
    {
        float instanteActual = esperandoResultado ? tiempoLlegada : Time.time;
        float tiempo = Mathf.Max(0f, instanteActual - tiempoInicio);

        string texto = $"Tiempo {FormatearTiempo(tiempo)} / {FormatearTiempo(limiteSegundos)}" +
                       $"\nRescates {rescatesCompletados.Count}/{rescatesTotales}   Puntos {puntajeTotal}" +
                       $"\nA salvo {personasSalvadas.Count}/{personasTotales}";

        // Las indicaciones solo aparecen cuando hacen falta, para no tapar la vista.
        if (esperandoResultado)
            texto += "\nConfirmando llegada...";
        else if (rescatesCompletados.Count >= rescatesNecesariosParaExito)
            texto += "\nVuelve al punto de encuentro";
        if (bloqueoRuta != null && bloqueoRuta.Bloqueado)
            texto += "\nRuta bloqueada: rodea";

        const float ancho = 200f;
        float alto = estiloHud.CalcHeight(new GUIContent(texto), ancho - 16f) + 10f;
        // Debajo de la barra de vida.
        Rect caja = new Rect(8f, 44f, ancho, alto);
        GUI.Box(caja, GUIContent.none);
        GUI.Label(new Rect(caja.x + 8f, caja.y + 5f, ancho - 16f, alto - 10f), texto, estiloHud);
    }

    void DibujarResultados()
    {
        float ancho = Mathf.Min(560f, InterfazJugador.Ancho - 32f);
        float alto = 344f;
        Rect caja = new Rect((InterfazJugador.Ancho - ancho) * 0.5f, (InterfazJugador.Alto - alto) * 0.5f, ancho, alto);
        GUI.Box(caja, GUIContent.none);

        GUI.Label(new Rect(caja.x + 24f, caja.y + 22f, ancho - 48f, 46f), exito ? "¡GANASTE!" : "¡PERDISTE!", estiloTitulo);
        GUI.Label(new Rect(caja.x + 24f, caja.y + 74f, ancho - 48f, 44f), motivoResultado, estiloEstado);
        GUI.Label(new Rect(caja.x + 24f, caja.y + 126f, ancho - 48f, 26f), $"Tiempo de evacuación: {FormatearTiempo(tiempoFinal)}", estiloTexto);
        GUI.Label(new Rect(caja.x + 24f, caja.y + 158f, ancho - 48f, 26f), $"Personas salvadas: {personasSalvadas.Count}/{personasTotales}", estiloTexto);
        GUI.Label(new Rect(caja.x + 24f, caja.y + 190f, ancho - 48f, 26f), $"Misiones cumplidas: {MisionesCompletadas}/{MisionesTotales}", estiloTexto);
        GUI.Label(new Rect(caja.x + 24f, caja.y + 222f, ancho - 48f, 26f), $"Rescates: {rescatesCompletados.Count}/{rescatesTotales}   Puntaje: {puntajeTotal}/{puntajeMaximo}", estiloTexto);

        if (GUI.Button(new Rect(caja.x + (ancho - 250f) * 0.5f, caja.y + 276f, 250f, 44f), "Reiniciar simulacro (R)", estiloBoton))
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
        estiloHud = new GUIStyle(estiloTexto)
        {
            fontSize = 13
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
