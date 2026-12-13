using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Recorre la planta antes de la alarma y, al empezar la emergencia,
/// se dirige al punto de encuentro usando el NavMesh.
/// </summary>
public class PersonaEvacuando : MonoBehaviour
{
    const float VELOCIDAD_SEGUIMIENTO = 3f;
    const float VELOCIDAD_EVACUACION = 2f;
    const float FACTOR_VELOCIDAD_ACTIVIDAD = 0.75f;
    const float INTERVALO_ACTUALIZACION_SEGUIMIENTO = 0.2f;
    const float INTERVALO_REINTENTO_RUTA = 1f;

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
    [SerializeField] bool actividadLimitada;
    [SerializeField] Vector3 centroZonaActividad;
    [SerializeField] Vector3 tamanoZonaActividad = new Vector3(6f, 2f, 6f);

    [Header("Movimiento visual")]
    [SerializeField, Min(0f)] float alturaRebote = 0.12f;
    [SerializeField, Min(0f)] float pasosPorSegundo = 3f;

    NavMeshAgent agente;
    Vector3 posicionInicialCuerpo;
    float alturaPiso;
    float siguienteIntento;
    float siguienteActualizacionSeguimiento;
    float siguienteReintentoNavMesh;
    float siguienteReintentoEvacuacion;
    float distanciaParadaOriginal;
    Transform objetivoSeguimiento;
    Vector3 destinoEvacuacion;
    bool tieneDestinoEvacuacion;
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
        agente.speed = Random.Range(velocidadBaja, velocidadAlta) * FACTOR_VELOCIDAD_ACTIVIDAD;
        agente.autoBraking = false;
        agente.autoRepath = true;
        agente.avoidancePriority = Random.Range(25, 76);
    }

    void Start()
    {
        IgnorarColisionFisicaConJugador();
        AsegurarNavMesh();

        siguienteIntento = Time.time + Random.Range(0f, 0.8f);
    }

    void IgnorarColisionFisicaConJugador()
    {
        ControladorPrimeraPersona controladorJugador = FindAnyObjectByType<ControladorPrimeraPersona>();
        CharacterController colisionadorJugador = controladorJugador != null
            ? controladorJugador.GetComponent<CharacterController>()
            : null;

        if (colisionadorJugador == null)
            return;

        foreach (Collider colisionadorPersona in GetComponentsInChildren<Collider>(true))
        {
            if (colisionadorPersona == null || !colisionadorPersona.enabled || colisionadorPersona.isTrigger)
                continue;

            Physics.IgnoreCollision(colisionadorJugador, colisionadorPersona, true);
        }
    }

    /// <summary>
    /// Permite que el gestor asigne el mismo punto a las instancias nuevas del prefab.
    /// </summary>
    public void ConfigurarPuntoEncuentro(Transform destino)
    {
        if (destino != null)
            puntoEncuentro = destino;
    }

    /// <summary>Asigna una posición propia dentro de la plataforma para evitar que todos se amontonen.</summary>
    public void ConfigurarDestinoEvacuacion(Vector3 destino)
    {
        destinoEvacuacion = destino;
        tieneDestinoEvacuacion = true;
    }

    /// <summary>Restringe los paseos previos a la alarma al interior de la oficina.</summary>
    public void ConfigurarZonaActividad(Vector3 centro, Vector3 tamano)
    {
        actividadLimitada = true;
        centroZonaActividad = centro;
        tamanoZonaActividad = tamano;
    }

    /// <summary>Cambia a la persona de sitio y limita sus paseos previos a esa zona.</summary>
    public void Reubicar(Vector3 posicion, Vector3 tamanoZona)
    {
        if (agente == null)
            return;

        if (NavMesh.SamplePosition(posicion, out NavMeshHit punto, 1f, agente.areaMask))
            posicion = punto.position;

        if (!agente.enabled || !agente.Warp(posicion))
            transform.position = posicion;

        alturaPiso = posicion.y;
        ConfigurarZonaActividad(posicion, tamanoZona);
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
        agente.speed = VELOCIDAD_SEGUIMIENTO;
        agente.acceleration = Mathf.Max(agente.acceleration, 18f);
        agente.stoppingDistance = 1.35f;
        agente.autoBraking = false;
        if (agente.isOnNavMesh)
            agente.isStopped = false;
    }

    /// <summary>
    /// Deja la actividad previa y empieza la evacuación.
    /// </summary>
    public void Evacuar()
    {
        if (evacuado || agente == null)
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

        esperandoAyuda = false;
        objetivoSeguimiento = null;
        evacuando = true;
        agente.stoppingDistance = Mathf.Min(distanciaParadaOriginal, 0.15f);
        agente.speed = VELOCIDAD_EVACUACION;
        if (agente.isOnNavMesh)
            agente.isStopped = false;
        agente.autoBraking = true;
        siguienteReintentoEvacuacion = 0f;
        IntentarRutaEvacuacion();
    }

    void Update()
    {
        ActualizarRebote();

        if (agente == null || !agente.enabled)
            return;

        if (!AsegurarNavMesh())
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
            if (Time.time >= siguienteReintentoEvacuacion &&
                (!agente.hasPath || agente.pathStatus != NavMeshPathStatus.PathComplete))
                IntentarRutaEvacuacion();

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

        siguienteActualizacionSeguimiento = Time.time + INTERVALO_ACTUALIZACION_SEGUIMIENTO;
        if (!NavMesh.SamplePosition(objetivoSeguimiento.position, out NavMeshHit puntoJugador, 2f, agente.areaMask))
            return;

        NavMeshPath ruta = new NavMeshPath();
        if (!agente.CalculatePath(puntoJugador.position, ruta) ||
            ruta.status == NavMeshPathStatus.PathInvalid || ruta.corners.Length == 0)
            return;

        // Si el jugador cruza una escalera o un giro sin conexión temporal, la persona
        // avanza hasta donde llega la ruta parcial y vuelve a calcular en el siguiente tramo.
        Vector3 destino = ruta.status == NavMeshPathStatus.PathComplete
            ? puntoJugador.position
            : ruta.corners[ruta.corners.Length - 1];
        if (!agente.hasPath || Vector3.Distance(agente.destination, destino) > 0.2f)
            agente.SetDestination(destino);
    }

    bool IntentarRutaEvacuacion()
    {
        siguienteReintentoEvacuacion = Time.time + INTERVALO_REINTENTO_RUTA;
        if (puntoEncuentro == null || !AsegurarNavMesh())
            return false;

        Vector3 destino = tieneDestinoEvacuacion ? destinoEvacuacion : puntoEncuentro.position;
        if (!NavMesh.SamplePosition(destino, out NavMeshHit puntoNavMesh, 1.25f, agente.areaMask) &&
            !NavMesh.SamplePosition(puntoEncuentro.position, out puntoNavMesh, 3f, agente.areaMask))
            return false;

        NavMeshPath ruta = new NavMeshPath();
        if (!agente.CalculatePath(puntoNavMesh.position, ruta) ||
            ruta.status == NavMeshPathStatus.PathInvalid || ruta.corners.Length == 0)
            return false;

        Vector3 destinoRuta = ruta.status == NavMeshPathStatus.PathComplete
            ? puntoNavMesh.position
            : ruta.corners[ruta.corners.Length - 1];
        if (!agente.SetDestination(destinoRuta))
            return false;

        // Una ruta completa no necesita recalcularse salvo que el agente pierda el camino.
        siguienteReintentoEvacuacion = Time.time + (ruta.status == NavMeshPathStatus.PathComplete ? 3f : 0.5f);
        return true;
    }

    bool AsegurarNavMesh()
    {
        if (agente.isOnNavMesh)
            return true;

        if (Time.time < siguienteReintentoNavMesh)
            return false;

        siguienteReintentoNavMesh = Time.time + 0.75f;
        if (!BuscarPuntoNavMeshSeguro(out NavMeshHit puntoCercano))
            return false;

        if (!agente.Warp(puntoCercano.position))
            return false;

        alturaPiso = puntoCercano.position.y;
        if (evacuando || objetivoSeguimiento != null)
            agente.isStopped = false;
        return agente.isOnNavMesh;
    }

    bool BuscarPuntoNavMeshSeguro(out NavMeshHit mejorPunto)
    {
        mejorPunto = default;
        float mejorDistancia = float.PositiveInfinity;
        Vector3 origen = transform.position;
        const float distanciaMaxima = 2.5f;
        const float pasoRadio = 0.25f;
        const int muestrasPorAnillo = 16;

        for (float radio = 0f; radio <= distanciaMaxima; radio += pasoRadio)
        {
            int muestras = radio < 0.01f ? 1 : muestrasPorAnillo;
            for (int i = 0; i < muestras; i++)
            {
                float angulo = i * (Mathf.PI * 2f / muestrasPorAnillo);
                Vector3 candidato = origen + new Vector3(Mathf.Cos(angulo) * radio, 0f, Mathf.Sin(angulo) * radio);
                if (!NavMesh.SamplePosition(candidato, out NavMeshHit punto, 0.18f, agente.areaMask))
                    continue;

                if (Mathf.Abs(punto.position.y - origen.y) > 0.75f)
                    continue;

                NavMeshHit borde;
                if (!NavMesh.FindClosestEdge(punto.position, out borde, agente.areaMask) ||
                    borde.distance < agente.radius + 0.1f)
                    continue;

                Vector3 baseCapsula = punto.position + Vector3.up * agente.baseOffset;
                float radioCapsula = Mathf.Max(0.05f, agente.radius * 0.9f);
                Vector3 extremoInferior = baseCapsula + Vector3.up * radioCapsula;
                Vector3 extremoSuperior = baseCapsula + Vector3.up * Mathf.Max(radioCapsula, agente.height - radioCapsula);
                Collider[] colisiones = Physics.OverlapCapsule(extremoInferior, extremoSuperior, radioCapsula,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

                bool bloqueado = false;
                foreach (Collider colision in colisiones)
                {
                    if (colision.transform != transform && !colision.transform.IsChildOf(transform))
                    {
                        bloqueado = true;
                        break;
                    }
                }

                if (bloqueado)
                    continue;

                Vector3 origenRayo = origen + Vector3.up * Mathf.Min(0.6f, agente.height * 0.5f);
                Vector3 destinoRayo = punto.position + Vector3.up * Mathf.Min(0.6f, agente.height * 0.5f);
                if (Physics.Linecast(origenRayo, destinoRayo, out RaycastHit impacto,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    impacto.collider.transform != transform && !impacto.collider.transform.IsChildOf(transform))
                    continue;

                float distancia = (punto.position - origen).sqrMagnitude;
                if (distancia >= mejorDistancia)
                    continue;

                mejorDistancia = distancia;
                mejorPunto = punto;
            }
        }

        return !float.IsPositiveInfinity(mejorDistancia);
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

            if (!EstaDentroDeZonaActividad(puntoMuestreado.position))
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

    bool EstaDentroDeZonaActividad(Vector3 posicion)
    {
        if (!actividadLimitada)
            return true;

        return Mathf.Abs(posicion.x - centroZonaActividad.x) <= tamanoZonaActividad.x * 0.5f &&
               Mathf.Abs(posicion.z - centroZonaActividad.z) <= tamanoZonaActividad.z * 0.5f;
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
