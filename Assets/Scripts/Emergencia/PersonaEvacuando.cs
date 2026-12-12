using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Recorre la planta antes de la alarma y, al empezar la emergencia,
/// se dirige al punto de encuentro usando el NavMesh.
/// </summary>
public class PersonaEvacuando : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform cuerpo;

    [Header("Actividad antes de la alarma")]
    [SerializeField, Min(2f)] float radioActividad = 8f;
    [SerializeField, Min(1f)] float distanciaMinimaDestino = 2.5f;
    [SerializeField, Min(1)] int intentosPorDestino = 20;
    [SerializeField, Min(0f)] float pausaMinima = 0.5f;
    [SerializeField, Min(0f)] float pausaMaxima = 1.5f;
    [SerializeField, Min(0.1f)] float velocidadMinima = 1.2f;
    [SerializeField, Min(0.1f)] float velocidadMaxima = 1.8f;

    [Header("Movimiento visual")]
    [SerializeField, Min(0f)] float alturaRebote = 0.12f;
    [SerializeField, Min(0f)] float pasosPorSegundo = 3f;

    NavMeshAgent agente;
    Vector3 posicionInicialCuerpo;
    float alturaPiso;
    float siguienteIntento;
    float siguienteActualizacionSeguimiento;
    float distanciaParadaOriginal;
    Transform objetivoSeguimiento;
    bool esperandoAyuda;
    bool evacuando;
    bool evacuado;

    public bool EstaEnPuntoEncuentro => evacuado;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (agente == null)
        {
            Debug.LogError("La persona necesita un NavMeshAgent para moverse.", this);
            enabled = false;
            return;
        }

        if (cuerpo != null)
            posicionInicialCuerpo = cuerpo.localPosition;

        alturaPiso = transform.position.y;
        distanciaParadaOriginal = agente.stoppingDistance;
        float velocidadBaja = Mathf.Max(0.1f, Mathf.Min(velocidadMinima, velocidadMaxima));
        float velocidadAlta = Mathf.Max(velocidadBaja, Mathf.Max(velocidadMinima, velocidadMaxima));
        agente.speed = Random.Range(velocidadBaja, velocidadAlta);
        agente.autoBraking = false;
    }

    void Start()
    {
        if (!agente.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit puntoCercano, 0.75f, agente.areaMask))
        {
            agente.Warp(puntoCercano.position);
            alturaPiso = puntoCercano.position.y;
        }

        siguienteIntento = Time.time + Random.Range(0f, 0.8f);
    }

    /// <summary>
    /// Permite que el gestor asigne el mismo punto a las instancias nuevas del prefab.
    /// </summary>
    public void ConfigurarPuntoEncuentro(Transform destino)
    {
        if (destino != null)
            puntoEncuentro = destino;
    }

    /// <summary>
    /// Detiene a esta persona hasta que el jugador se acerque y la ayude.
    /// </summary>
    public void EsperarAyuda()
    {
        if (agente == null)
            return;

        esperandoAyuda = true;
        evacuando = false;
        objetivoSeguimiento = null;

        if (agente.enabled && agente.isOnNavMesh)
        {
            agente.isStopped = true;
            agente.ResetPath();
        }
    }

    /// <summary>
    /// Sigue al jugador hasta llegar al punto de encuentro.
    /// </summary>
    public void SeguirJugador(Transform jugador)
    {
        if (agente == null || jugador == null)
            return;

        esperandoAyuda = false;
        evacuando = false;
        objetivoSeguimiento = jugador;
        siguienteActualizacionSeguimiento = 0f;
        agente.stoppingDistance = 1.1f;
        agente.autoBraking = false;
        agente.isStopped = false;
    }

    /// <summary>
    /// Deja la actividad previa y empieza la evacuación.
    /// </summary>
    public void Evacuar()
    {
        if (evacuando || evacuado || agente == null)
            return;

        if (puntoEncuentro == null)
        {
            GameObject objetoPuntoEncuentro = GameObject.Find("Punto de encuentro exterior");
            if (objetoPuntoEncuentro != null)
                puntoEncuentro = objetoPuntoEncuentro.transform;
        }

        if (puntoEncuentro == null)
        {
            Debug.LogWarning("No se encontró la plataforma Punto de encuentro exterior para evacuar a esta persona.", this);
            return;
        }

        if (!agente.isOnNavMesh)
        {
            Debug.LogWarning("La persona no está sobre el NavMesh y no puede iniciar la evacuación.", this);
            return;
        }

        esperandoAyuda = false;
        objetivoSeguimiento = null;
        Vector3 destino = puntoEncuentro.position;
        if (NavMesh.SamplePosition(destino, out NavMeshHit puntoNavMesh, 3f, agente.areaMask))
            destino = puntoNavMesh.position;

        evacuando = true;
        agente.stoppingDistance = distanciaParadaOriginal;
        agente.isStopped = false;
        agente.autoBraking = true;
        if (!agente.SetDestination(destino))
        {
            evacuando = false;
            agente.autoBraking = false;
            Debug.LogWarning("No se pudo calcular el destino de evacuación para esta persona.", this);
        }
    }

    void Update()
    {
        ActualizarRebote();

        if (agente == null || !agente.enabled || !agente.isOnNavMesh)
            return;

        if (esperandoAyuda)
            return;

        if (objetivoSeguimiento != null)
        {
            ActualizarSeguimiento();
            return;
        }

        if (evacuando)
        {
            RevisarLlegadaAlPuntoEncuentro();
            return;
        }

        if (Time.time < siguienteIntento || agente.pathPending)
            return;

        if (agente.hasPath && agente.remainingDistance > Mathf.Max(agente.stoppingDistance, 0.6f))
            return;

        if (!ElegirDestinoActividad())
            siguienteIntento = Time.time + 1f;
    }

    void ActualizarSeguimiento()
    {
        if (puntoEncuentro != null &&
            Vector3.Distance(transform.position, puntoEncuentro.position) <= 2.5f)
        {
            objetivoSeguimiento = null;
            Evacuar();
            return;
        }

        if (Time.time < siguienteActualizacionSeguimiento || agente.pathPending)
            return;

        siguienteActualizacionSeguimiento = Time.time + 0.35f;
        if (!NavMesh.SamplePosition(objetivoSeguimiento.position, out NavMeshHit puntoJugador, 2f, agente.areaMask))
            return;

        NavMeshPath ruta = new NavMeshPath();
        if (agente.CalculatePath(puntoJugador.position, ruta) &&
            ruta.status == NavMeshPathStatus.PathComplete)
        {
            agente.SetDestination(puntoJugador.position);
        }
    }

    void RevisarLlegadaAlPuntoEncuentro()
    {
        if (puntoEncuentro == null || agente.pathPending)
            return;

        if (agente.hasPath && agente.remainingDistance > Mathf.Max(agente.stoppingDistance + 0.2f, 0.6f))
            return;

        Vector2 posicionPersona = new Vector2(transform.position.x, transform.position.z);
        Vector2 posicionPunto = new Vector2(puntoEncuentro.position.x, puntoEncuentro.position.z);
        if (Vector2.Distance(posicionPersona, posicionPunto) > 5f ||
            Mathf.Abs(transform.position.y - puntoEncuentro.position.y) > 2f)
            return;

        evacuando = false;
        evacuado = true;
        agente.isStopped = true;
        agente.ResetPath();

        PersonaDesorientada rescatable = GetComponent<PersonaDesorientada>();
        if (rescatable != null)
            rescatable.ConfirmarRescate();

        GestorSimulacro gestor = FindAnyObjectByType<GestorSimulacro>();
        if (gestor != null)
            gestor.RegistrarPersonaSalvada(this);
    }

    bool ElegirDestinoActividad()
    {
        for (int intento = 0; intento < intentosPorDestino; intento++)
        {
            Vector2 desplazamiento = Random.insideUnitCircle * radioActividad;
            if (desplazamiento.magnitude < distanciaMinimaDestino)
                continue;

            Vector3 candidato = transform.position + new Vector3(desplazamiento.x, 0f, desplazamiento.y);
            if (!NavMesh.SamplePosition(candidato, out NavMeshHit puntoMuestreado, 2f, agente.areaMask))
                continue;

            // Mantiene la actividad en el piso donde empezó esta persona.
            if (Mathf.Abs(puntoMuestreado.position.y - alturaPiso) > 0.75f)
                continue;

            if (Vector3.Distance(transform.position, puntoMuestreado.position) < distanciaMinimaDestino)
                continue;

            NavMeshPath ruta = new NavMeshPath();
            if (!agente.CalculatePath(puntoMuestreado.position, ruta) || ruta.status != NavMeshPathStatus.PathComplete)
                continue;

            if (agente.SetDestination(puntoMuestreado.position))
            {
                float pausaAlta = Mathf.Max(pausaMinima, pausaMaxima);
                siguienteIntento = Time.time + Random.Range(pausaMinima, pausaAlta);
                return true;
            }
        }

        return false;
    }

    void ActualizarRebote()
    {
        if (cuerpo == null || agente == null || agente.speed <= 0f)
            return;

        float rapidezRelativa = Mathf.Clamp01(agente.velocity.magnitude / agente.speed);
        float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidezRelativa;
        cuerpo.localPosition = posicionInicialCuerpo + Vector3.up * rebote;
    }
}
