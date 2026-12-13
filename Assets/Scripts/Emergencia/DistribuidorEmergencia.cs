using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Al cargar la escena copia el fuego y el extintor que ya existen y los reparte por el edificio.
/// No hay que colocarlo ni configurarlo en el editor: se crea solo al darle a Play.
/// </summary>
public class DistribuidorEmergencia : MonoBehaviour
{
    const float ALTURA_NIVEL = 3.2f;
    const float ESCALA_FUEGO_EXTRA = 0.75f;
    const float DISTANCIA_MINIMA_JUGADOR = 7f;

    // Cada foco: piso (1 a 4), posición X, lado del pasillo (Z) y segundos tras la alarma.
    static readonly Vector4[] FOCOS =
    {
        new Vector4(1, 24f,  1.0f, 8f),
        new Vector4(2,  2f, -1.0f, 14f),
        new Vector4(2, 28f,  1.0f, 26f),
        new Vector4(3, 14f,  1.0f, 20f),
        new Vector4(3, -1f, -1.0f, 34f),
        new Vector4(4, 20f, -1.0f, 30f),
        new Vector4(4,  4f,  1.0f, 42f),
        new Vector4(1,  4f, -1.0f, 6f),
        new Vector4(1, 14f,  1.0f, 18f),
        new Vector4(1, 31f, -1.0f, 36f),
        new Vector4(2, 16f,  1.0f, 10f),
        new Vector4(2, 23f, -1.0f, 38f),
        new Vector4(3,  5f,  1.0f, 16f),
        new Vector4(3, 25f, -1.0f, 40f),
        new Vector4(4, 12f, -1.0f, 24f),
        new Vector4(4, 30f,  1.0f, 46f),
    };

    // Dos extintores por piso (1 a 4): piso, posición X y distancia al centro del pasillo.
    // Uno en cada pared, en tramos lisos (las puertas están en X = 0, 8, 16 y 24).
    static readonly Vector3[] EXTINTORES =
    {
        new Vector3(1, 10f,  1.28f),
        new Vector3(1, 18f, -1.28f),
        new Vector3(2, 10f,  1.28f),
        new Vector3(2, 18f, -1.28f),
        new Vector3(3, 10f,  1.28f),
        new Vector3(3, 18f, -1.28f),
        new Vector3(4, 10f,  1.28f),
        new Vector3(4, 18f, -1.28f),
    };

    // Altura a la que cuelga la base del extintor sobre el suelo.
    const float ALTURA_EN_PARED = 0.9f;

    // Colaboradores que salen de la oficina: piso, posición X y dónde decir que están.
    // El decano y un colaborador se quedan en la oficina del piso 1.
    static readonly (int piso, float x, string lugar)[] PERSONAS =
    {
        (2,  8.6f, "Piso 2, aula 22"),
        (2, 24.6f, "Piso 2, aula 24"),
        (3, 16.6f, "Piso 3, aula 33"),
        (4, 24.6f, "Piso 4, aula 44"),
    };

    // Derrumbes extra, dos por piso: piso, posición X y lado del pasillo (-1 o 1).
    static readonly Vector3[] DERRUMBES =
    {
        new Vector3(1,  9f, -1f), new Vector3(1, 28f,  1f),
        new Vector3(2,  5f,  1f), new Vector3(2, 31f, -1f),
        new Vector3(3, 10f, -1f), new Vector3(3, 29f,  1f),
        new Vector3(4,  8f, -1f), new Vector3(4, 16f,  1f),
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (FindAnyObjectByType<GestorEmergencia>() != null)
            new GameObject("DistribuidorEmergencia").AddComponent<DistribuidorEmergencia>();
    }

    void Awake()
    {
        gameObject.AddComponent<InterfazJugador>();
        Physics.SyncTransforms();
        RotulosAulas.Crear();
        RepartirPersonas();
        RepartirExtintores();
        List<KeyValuePair<Fuego, float>> focos = CrearFocos();
        StartCoroutine(DerrumbarConLaAlarma(CrearDerrumbes()));

        HumoAmbiente humo = FindAnyObjectByType<HumoAmbiente>();
        if (humo != null)
            humo.RefrescarFocos();

        StartCoroutine(EncenderConLaAlarma(focos));
    }

    List<KeyValuePair<Fuego, float>> CrearFocos()
    {
        List<KeyValuePair<Fuego, float>> creados = new List<KeyValuePair<Fuego, float>>();

        Fuego original = null;
        foreach (Fuego foco in FindObjectsByType<Fuego>())
        {
            if (foco.EsExtinguible)
            {
                original = foco;
                break;
            }
        }

        if (original == null)
        {
            Debug.LogWarning("No hay un foco de fuego en la escena para copiar.", this);
            return creados;
        }

        SaludJugador jugador = FindAnyObjectByType<SaludJugador>();
        float alturaRelativa = original.transform.position.y -
            Mathf.Floor((original.transform.position.y + 0.5f) / ALTURA_NIVEL) * ALTURA_NIVEL;

        float centroZ = CentroPasilloZ();
        foreach (Vector4 dato in FOCOS)
        {
            float z = centroZ + dato.z;
            float suelo = BuscarSuelo((int)dato.x, dato.y, z);
            Vector3 posicion = new Vector3(dato.y, suelo + alturaRelativa, z);

            // Evita que un foco aparezca encima del punto de inicio del jugador.
            if (jugador != null && Vector3.Distance(jugador.transform.position, posicion) < DISTANCIA_MINIMA_JUGADOR)
                posicion.x += DISTANCIA_MINIMA_JUGADOR;

            Fuego copia = Instantiate(original, posicion, original.transform.rotation);
            copia.name = $"Foco extra - piso {(int)dato.x} ({creados.Count + 1})";
            copia.ConfigurarComoExtra(ESCALA_FUEGO_EXTRA);
            creados.Add(new KeyValuePair<Fuego, float>(copia, dato.w));
        }

        return creados;
    }

    IEnumerator EncenderConLaAlarma(List<KeyValuePair<Fuego, float>> focos)
    {
        GestorEmergencia gestor = FindAnyObjectByType<GestorEmergencia>();
        yield return new WaitUntil(() => gestor.EmergenciaIniciada);

        focos.Sort((a, b) => a.Value.CompareTo(b.Value));
        float transcurrido = 0f;
        foreach (KeyValuePair<Fuego, float> foco in focos)
        {
            yield return new WaitForSeconds(foco.Value - transcurrido);
            transcurrido = foco.Value;
            foco.Key.Encender();
        }
    }

    List<GameObject> CrearDerrumbes()
    {
        List<GameObject> creados = new List<GameObject>();
        BloqueoRuta bloqueo = FindAnyObjectByType<BloqueoRuta>();
        if (bloqueo == null || bloqueo.Restos == null)
        {
            Debug.LogWarning("No hay un derrumbe en la escena para copiar.", this);
            return creados;
        }

        float centroZ = CentroPasilloZ();
        foreach (Vector3 dato in DERRUMBES)
        {
            float z = centroZ + dato.z * 0.9f;
            float suelo = BuscarSuelo((int)dato.x, dato.y, z);

            GameObject copia = Instantiate(bloqueo.Restos);
            copia.name = $"Derrumbe - piso {(int)dato.x} ({creados.Count + 1})";
            copia.transform.localScale = bloqueo.Restos.transform.lossyScale;
            copia.SetActive(true);

            Renderer[] partes = copia.GetComponentsInChildren<Renderer>();
            if (partes.Length == 0)
            {
                Destroy(copia);
                continue;
            }

            // Se achica para ocupar como mucho 1,2 m: el resto del pasillo queda libre.
            Bounds limites = Medir(partes);
            float mayor = Mathf.Max(limites.size.x, limites.size.z);
            if (mayor > 1.2f)
                copia.transform.localScale *= 1.2f / mayor;

            limites = Medir(partes);
            copia.transform.position += new Vector3(dato.y - limites.center.x, suelo - limites.min.y, z - limites.center.z);
            limites = Medir(partes);

            // Obstáculo aparte para que las personas rodeen los escombros.
            GameObject obstaculo = new GameObject("Obstaculo");
            obstaculo.transform.position = limites.center;
            obstaculo.transform.SetParent(copia.transform, true);
            foreach (NavMeshObstacle anterior in copia.GetComponentsInChildren<NavMeshObstacle>())
                anterior.enabled = false;
            NavMeshObstacle nuevo = obstaculo.AddComponent<NavMeshObstacle>();
            Vector3 escala = obstaculo.transform.lossyScale;
            nuevo.size = new Vector3(limites.size.x / Mathf.Abs(escala.x), limites.size.y / Mathf.Abs(escala.y),
                limites.size.z / Mathf.Abs(escala.z));
            nuevo.carving = true;

            copia.SetActive(false);
            creados.Add(copia);
        }

        return creados;
    }

    static Bounds Medir(Renderer[] partes)
    {
        Bounds limites = partes[0].bounds;
        foreach (Renderer parte in partes)
            limites.Encapsulate(parte.bounds);
        return limites;
    }

    // Los derrumbes van cayendo uno tras otro, desde 20 segundos después de la alarma.
    IEnumerator DerrumbarConLaAlarma(List<GameObject> derrumbes)
    {
        GestorEmergencia gestor = FindAnyObjectByType<GestorEmergencia>();
        yield return new WaitUntil(() => gestor.EmergenciaIniciada);
        yield return new WaitForSeconds(20f);

        foreach (GameObject derrumbe in derrumbes)
        {
            derrumbe.SetActive(true);
            yield return new WaitForSeconds(6f);
        }
    }

    void RepartirPersonas()
    {
        List<PersonaDesorientada> colaboradores = new List<PersonaDesorientada>();
        foreach (PersonaDesorientada persona in FindObjectsByType<PersonaDesorientada>())
        {
            if (!persona.EsDecano)
                colaboradores.Add(persona);
        }

        colaboradores.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        float centroZ = CentroPasilloZ();
        // El primer colaborador se queda en la oficina junto al decano.
        for (int i = 0; i < PERSONAS.Length && i + 1 < colaboradores.Count; i++)
        {
            (int piso, float x, string lugar) = PERSONAS[i];
            // Dentro del aula, justo pasando la puerta y antes de los pupitres.
            float z = centroZ + 2.4f;
            Vector3 posicion = new Vector3(x, BuscarSuelo(piso, x, z) + 0.05f, z);

            PersonaDesorientada persona = colaboradores[i + 1];
            persona.Lugar = lugar;
            persona.GetComponent<PersonaEvacuando>().Reubicar(posicion, new Vector3(2f, 1.5f, 0.8f));
        }
    }

    public const string GRUPO_EXTINTORES = "Extintores en pared";

    void RepartirExtintores()
    {
        ExtintorJugador jugador = FindAnyObjectByType<ExtintorJugador>();
        if (jugador == null || jugador.ExtintorOriginal == null)
        {
            Debug.LogWarning("No hay un extintor en la escena para copiar.", this);
            return;
        }

        // Si ya se colocaron desde el menú FICCT se usan esos; si no, se crean ahora.
        GameObject grupo = GameObject.Find(GRUPO_EXTINTORES);
        if (grupo == null)
            grupo = CrearExtintores(jugador.ExtintorOriginal);

        foreach (Transform extintor in grupo.transform)
            jugador.RegistrarExtintor(extintor.gameObject);
    }

    public static GameObject CrearExtintores(GameObject original)
    {
        GameObject grupo = new GameObject(GRUPO_EXTINTORES);
        float centroZ = CentroPasilloZ();
        foreach (Vector3 dato in EXTINTORES)
        {
            float z = centroZ + dato.z;
            float suelo = BuscarSuelo((int)dato.x, dato.y, z);
            GameObject copia = Instantiate(original, new Vector3(dato.y, suelo + ALTURA_EN_PARED, z), original.transform.rotation);
            copia.name = $"Extintor - piso {(int)dato.x}";
            // En la pared de enfrente se gira para que mire hacia el pasillo.
            if (dato.z < 0f)
                copia.transform.Rotate(0f, 180f, 0f, Space.World);

            copia.transform.SetParent(grupo.transform, true);
        }

        return grupo;
    }

    static float CentroPasilloZ()
    {
        GameObject pasillo = GameObject.Find("Pasillo central 3 m - nivel 1");
        return pasillo != null ? pasillo.transform.position.z : 0f;
    }

    static float BuscarSuelo(int piso, float x, float z)
    {
        float alturaTeorica = piso * ALTURA_NIVEL;
        Vector3 origen = new Vector3(x, alturaTeorica + 1.2f, z);
        if (Physics.Raycast(origen, Vector3.down, out RaycastHit impacto, 2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return impacto.point.y;

        return alturaTeorica;
    }
}
