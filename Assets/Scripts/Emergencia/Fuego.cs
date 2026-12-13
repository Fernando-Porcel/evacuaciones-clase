using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Controla un foco de fuego, su crecimiento, daño y propagación a otro foco.
/// </summary>
public class Fuego : MonoBehaviour
{
    const float MAXIMO_SEGUNDOS_ENTRE_PROPAGACIONES = 10f;
    const float LIMITE_Z_PASILLO = 1.5f;
    const float DESPLAZAMIENTO_Z_PASILLO = 0.85f;
    const float MULTIPLICADOR_VOLUMEN_SONIDO_FUEGO = 0.4f;

    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;
    [SerializeField] Collider zonaDano;
    [SerializeField] NavMeshObstacle obstaculo;

    [Header("Tamaño y propagación")]
    [SerializeField] bool esExtinguible = true;
    [SerializeField, Min(1f)] float segundosParaCrecer = 100f;
    [SerializeField, Min(1f)] float escalaMaxima = 1.25f;
    [SerializeField] Fuego fuegoSiguiente;
    [SerializeField, Min(0f)] float segundosHastaPropagar = 25f;

    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;

    bool encendido;
    bool apagado;
    bool yaPropago;
    float tiempoEncendido;
    Vector3 escalaInicial;
    SaludJugador jugadorDentro;

    public bool Encendido => encendido;
    public bool EsExtinguible => esExtinguible;
    public float NivelHumo => encendido
        ? Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(tiempoEncendido / Mathf.Max(1f, segundosParaCrecer)))
        : 0f;

    void Awake()
    {
        escalaInicial = transform.localScale;

        // Los focos encadenados se muestran en el pasillo para que se vean
        // desde la circulación y no queden ocultos dentro de las aulas.
        UbicarEnPasillo();

        if (zonaDano == null)
            zonaDano = GetComponent<Collider>();
        if (obstaculo == null)
            obstaculo = GetComponent<NavMeshObstacle>();

        if (llamas != null)
            llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (humo != null)
            humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (luz != null)
            luz.enabled = false;
        if (sonido != null)
        {
            sonido.volume *= MULTIPLICADOR_VOLUMEN_SONIDO_FUEGO;
            sonido.Stop();
        }
        if (zonaDano != null)
            zonaDano.enabled = false;
        if (obstaculo != null)
            obstaculo.enabled = false;
    }

    /// <summary>
    /// Prepara una copia creada por DistribuidorEmergencia: es un foco suelto,
    /// sin cadena de propagación y sin cortar el camino de las personas.
    /// </summary>
    public void ConfigurarComoExtra(float factorEscala)
    {
        fuegoSiguiente = null;
        escalaInicial *= factorEscala;
        transform.localScale = escalaInicial;

        if (obstaculo != null)
        {
            obstaculo.enabled = false;
            obstaculo = null;
        }

        if (sonido != null)
        {
            sonido.spatialBlend = 1f;
            sonido.maxDistance = 12f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
        }
    }

    /// <summary>
    /// La llama el evento "Al Iniciar Emergencia" del GestorEmergencia.
    /// </summary>
    public void Encender()
    {
        if (encendido || apagado)
            return;

        encendido = true;
        tiempoEncendido = 0f;

        if (llamas != null)
            llamas.Play(true);
        if (humo != null)
            humo.Play(true);
        if (luz != null)
            luz.enabled = true;
        if (sonido != null && !sonido.isPlaying)
            sonido.Play();
        if (zonaDano != null)
            zonaDano.enabled = true;
        if (obstaculo != null)
            obstaculo.enabled = true;

        float demoraPropagacion = Mathf.Min(segundosHastaPropagar, MAXIMO_SEGUNDOS_ENTRE_PROPAGACIONES);
        if (fuegoSiguiente != null && demoraPropagacion > 0f)
            Invoke(nameof(Propagar), demoraPropagacion);
    }

    void Update()
    {
        if (!encendido)
            return;

        tiempoEncendido += Time.deltaTime;

        float progreso = Mathf.Clamp01(tiempoEncendido / Mathf.Max(1f, segundosParaCrecer));
        float escala = Mathf.Lerp(1f, Mathf.Max(1f, escalaMaxima), progreso);
        transform.localScale = escalaInicial * escala;

        if (luz != null)
        {
            float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
            luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido);
        }

        if (jugadorDentro != null)
            jugadorDentro.Prender();
    }

    /// <summary>
    /// Apaga este foco cuando está encendido y admite extinción.
    /// </summary>
    public bool IntentarApagar()
    {
        if (!encendido || !esExtinguible)
            return false;

        encendido = false;
        apagado = true;
        CancelInvoke(nameof(Propagar));
        jugadorDentro = null;
        transform.localScale = escalaInicial;

        if (llamas != null)
            llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (humo != null)
            humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (luz != null)
            luz.enabled = false;
        if (sonido != null)
            sonido.Stop();
        if (zonaDano != null)
            zonaDano.enabled = false;
        if (obstaculo != null)
            obstaculo.enabled = false;

        GestorSimulacro gestor = FindAnyObjectByType<GestorSimulacro>();
        if (gestor != null)
            gestor.RegistrarMisionExtintor();

        return true;
    }

    void Propagar()
    {
        if (!encendido || yaPropago || fuegoSiguiente == null)
            return;

        yaPropago = true;
        fuegoSiguiente.Encender();
        Debug.Log($"El fuego se propagó desde {name} hacia {fuegoSiguiente.name}.", fuegoSiguiente);
    }

    void UbicarEnPasillo()
    {
        bool perteneceACadena = fuegoSiguiente != null;
        if (!perteneceACadena)
        {
            Fuego[] focos = FindObjectsByType<Fuego>();
            foreach (Fuego foco in focos)
            {
                if (foco != this && foco.fuegoSiguiente == this)
                {
                    perteneceACadena = true;
                    break;
                }
            }
        }

        if (!perteneceACadena)
            return;

        Vector3 posicion = transform.position;
        GameObject pasillo = GameObject.Find("Pasillo central 3 m - nivel 1");
        float centroZ = pasillo != null ? pasillo.transform.position.z : 0f;
        float distancia = posicion.z - centroZ;
        if (Mathf.Abs(distancia) <= LIMITE_Z_PASILLO)
            return;

        posicion.z = centroZ + Mathf.Sign(distancia) * DESPLAZAMIENTO_Z_PASILLO;
        transform.position = posicion;
    }

    void OnTriggerEnter(Collider otro)
    {
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        if (encendido && salud != null)
            jugadorDentro = salud;
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
            jugadorDentro = null;
    }
}
