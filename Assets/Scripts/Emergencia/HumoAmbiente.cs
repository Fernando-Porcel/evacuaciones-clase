using UnityEngine;

/// <summary>
/// Calcula el daño local del humo que emiten los focos activos.
/// Los focos ya muestran sus propias partículas; no se cubre toda la escena con niebla global.
/// </summary>
public class HumoAmbiente : MonoBehaviour
{
    [Header("Alcance del humo")]
    [SerializeField, Min(1f)] float radioDanino = 10f;

    [Header("Daño por humo (vida por segundo)")]
    [SerializeField, Min(0f)] float danoDePie = 0.55f;
    [SerializeField, Min(0f)] float danoAgachado = 0.12f;
    [SerializeField] SaludJugador saludJugador;

    Fuego[] focos;
    bool activo;

    void Awake()
    {
        if (saludJugador == null)
            saludJugador = FindAnyObjectByType<SaludJugador>();

        focos = FindObjectsByType<Fuego>();
        // Las partículas locales de cada fuego muestran el humo sin teñir todo el edificio.
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;
    }

    /// <summary>Vuelve a buscar los focos para incluir los creados al cargar la escena.</summary>
    public void RefrescarFocos()
    {
        focos = FindObjectsByType<Fuego>();
    }

    public void Activar()
    {
        activo = true;
    }

    public void Desactivar()
    {
        activo = false;
    }

    void Update()
    {
        if (!activo)
            return;

        if (saludJugador == null || focos == null)
            return;

        float nivelHumo = 0f;
        foreach (Fuego foco in focos)
        {
            if (foco == null || !foco.Encendido)
                continue;

            float distancia = Vector3.Distance(saludJugador.transform.position, foco.transform.position);
            float nivelLocal = Mathf.Clamp01(1f - distancia / radioDanino) * foco.NivelHumo;
            nivelHumo = Mathf.Max(nivelHumo, nivelLocal);
        }

        if (nivelHumo <= 0f)
            return;

        ControladorPrimeraPersona controlador = saludJugador.GetComponent<ControladorPrimeraPersona>();
        float dano = controlador != null && controlador.EstaAgachado ? danoAgachado : danoDePie;
        saludJugador.RecibirDano(dano * nivelHumo * Time.deltaTime);
    }
}
