using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Construye la oficina del decanato, crea sus seis objetivos y amplía el prefab humanoide.
/// </summary>
public static class GenerarOficinaDecanatoFICCT
{
    const string RUTA_PERSONA = "Assets/Prefabs/Persona.prefab";
    const string RUTA_OFICINA = "Assets/Prefabs/OficinaDecanatoFICCT.prefab";
    const string RUTA_MATERIAL_PIEL = "Assets/Materiales/Mat_PersonaPiel.mat";
    const string RUTA_MATERIAL_CABELLO = "Assets/Materiales/Mat_PersonaCabello.mat";
    const string RUTA_MATERIAL_PANTALON = "Assets/Materiales/Mat_PersonaPantalon.mat";
    const string RUTA_MATERIAL_ZAPATO = "Assets/Materiales/Mat_PersonaZapato.mat";
    const string RUTA_MATERIAL_CORBATA = "Assets/Materiales/Mat_PersonaCorbata.mat";

    const string NOMBRE_GRUPO_PERSONAL = "Personal oficina Decanato";
    const string NOMBRE_INSTANCIA_OFICINA = "Oficina del Decanato";
    const float ANCHO_OFICINA = 6f;
    const float FONDO_OFICINA = 7.5f;
    const float ALTO_MUROS = 3f;

    static readonly Vector3 TamanoActividad = new Vector3(5.4f, 1.5f, 6.8f);

    // El centro se calcula con el pasillo real del piso 1: la oficina empieza en su borde
    // y ocupa los primeros 6 m del edificio (la zona de acceso).
    static Vector3 CentroOficina
    {
        get
        {
            GameObject pasillo = GameObject.Find("Pasillo central 3 m - nivel 1");
            if (pasillo == null)
                return new Vector3(-15f, 3.2f, 8.25f);

            Bounds limites = pasillo.GetComponent<Renderer>().bounds;
            return new Vector3(limites.min.x + ANCHO_OFICINA * 0.5f, 3.2f, limites.max.z + FONDO_OFICINA * 0.5f);
        }
    }

    static Vector3 CentroActividad => CentroOficina;

    /// <summary>Cambia solo la oficina y recoloca a sus seis personas; no toca el resto.</summary>
    [MenuItem("FICCT/Ajustar tamaño de la oficina del decanato")]
    public static void Ajustar()
    {
        GameObject oficina = GameObject.Find(NOMBRE_INSTANCIA_OFICINA);
        Material pared = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_EstructuraFICCT.mat");
        Material ventana = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AulaVentana.mat");
        Material madera = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AulaMesa.mat");
        Material silla = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AulaSilla.mat");
        if (oficina == null || pared == null || ventana == null || madera == null || silla == null)
        {
            Debug.LogError("Falta la oficina en la escena o alguno de sus materiales.");
            return;
        }

        CrearPrefabOficina(pared, ventana, madera, silla);
        Undo.RecordObject(oficina.transform, "Ajustar oficina");
        oficina.transform.position = CentroOficina;
        PrefabUtility.RecordPrefabInstancePropertyModifications(oficina.transform);

        Vector3[] posiciones =
        {
            new Vector3(-1.55f, 0.055f, -1.75f),
            new Vector3(0f, 0.055f, -1.75f),
            new Vector3(1.55f, 0.055f, -1.75f),
            new Vector3(-1.35f, 0.055f, -0.75f),
            new Vector3(1.35f, 0.055f, -0.75f)
        };

        int siguiente = 0;
        foreach (PersonaDesorientada persona in Object.FindObjectsByType<PersonaDesorientada>())
        {
            if (!persona.EsDecano && siguiente >= posiciones.Length)
                continue;

            Vector3 desplazamiento = persona.EsDecano ? new Vector3(0f, 0.055f, 2f) : posiciones[siguiente++];
            ConfigurarPersona(persona, persona.transform.parent, persona.name,
                CentroOficina + desplazamiento, persona.EsDecano);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("Oficina ajustada a 6 x 7,5 m. Falta volver a hacer Bake del NavMesh.");
    }

    [MenuItem("FICCT/Generar oficina del decanato y rescates")]
    public static void Generar()
    {
        GameObject edificio = GameObject.Find("EdificioFICCT");
        if (edificio == null)
        {
            Debug.LogError("No se encontró EdificioFICCT en la escena activa.");
            return;
        }

        GameObject prefabPersona = AssetDatabase.LoadAssetAtPath<GameObject>(RUTA_PERSONA);
        if (prefabPersona == null)
        {
            Debug.LogError("No se encontró Assets/Prefabs/Persona.prefab.");
            return;
        }

        Material materialPared = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_EstructuraFICCT.mat");
        Material materialVentana = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AulaVentana.mat");
        Material materialMadera = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AulaMesa.mat");
        Material materialSilla = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AulaSilla.mat");
        Material materialPiel = ObtenerOCrearMaterial(RUTA_MATERIAL_PIEL, new Color(0.76f, 0.57f, 0.43f));
        Material materialCabello = ObtenerOCrearMaterial(RUTA_MATERIAL_CABELLO, new Color(0.12f, 0.09f, 0.07f));
        Material materialPantalon = ObtenerOCrearMaterial(RUTA_MATERIAL_PANTALON, new Color(0.16f, 0.19f, 0.24f));
        Material materialZapato = ObtenerOCrearMaterial(RUTA_MATERIAL_ZAPATO, new Color(0.07f, 0.06f, 0.05f));
        Material materialCorbata = ObtenerOCrearMaterial(RUTA_MATERIAL_CORBATA, new Color(0.72f, 0.12f, 0.12f));
        Material materialRopa = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Persona.mat");

        if (materialPared == null || materialVentana == null || materialMadera == null ||
            materialSilla == null || materialRopa == null)
        {
            Debug.LogError("Falta un material existente necesario para la oficina o las personas.");
            return;
        }

        ActualizarPrefabPersona(prefabPersona, materialRopa, materialPiel, materialCabello,
            materialPantalon, materialZapato, materialCorbata);
        CrearPrefabOficina(materialPared, materialVentana, materialMadera, materialSilla);

        Transform anterior = edificio.transform.Find(NOMBRE_GRUPO_PERSONAL);
        GameObject grupoPersonal = anterior != null ? anterior.gameObject : new GameObject(NOMBRE_GRUPO_PERSONAL);
        if (anterior == null)
        {
            grupoPersonal.transform.position = Vector3.zero;
            grupoPersonal.transform.SetParent(edificio.transform, true);
            Undo.RegisterCreatedObjectUndo(grupoPersonal, "Crear grupo de personal del decanato");
        }

        GameObject oficinaAnterior = GameObject.Find(NOMBRE_INSTANCIA_OFICINA);
        if (oficinaAnterior != null)
            Undo.DestroyObjectImmediate(oficinaAnterior);

        GameObject prefabOficina = AssetDatabase.LoadAssetAtPath<GameObject>(RUTA_OFICINA);
        GameObject oficina = PrefabUtility.InstantiatePrefab(prefabOficina, SceneManager.GetActiveScene()) as GameObject;
        if (oficina == null)
        {
            Debug.LogError("No se pudo instanciar el prefab de la oficina.");
            return;
        }

        Undo.RegisterCreatedObjectUndo(oficina, "Colocar oficina del decanato");
        oficina.name = NOMBRE_INSTANCIA_OFICINA;
        oficina.transform.SetParent(edificio.transform, true);
        oficina.transform.position = CentroOficina;

        List<PersonaDesorientada> rescatables = Object.FindObjectsByType<PersonaDesorientada>().ToList();
        if (rescatables.Count > 6)
        {
            Debug.LogError($"Se encontraron {rescatables.Count} personas rescatables; la oficina requiere exactamente seis.");
            return;
        }

        while (rescatables.Count < 6)
        {
            GameObject personaNueva = PrefabUtility.InstantiatePrefab(prefabPersona, SceneManager.GetActiveScene()) as GameObject;
            if (personaNueva == null)
            {
                Debug.LogError("No se pudo crear una persona nueva desde Persona.prefab.");
                return;
            }

            Undo.RegisterCreatedObjectUndo(personaNueva, "Agregar colaborador del decanato");
            PersonaDesorientada componenteRescate = personaNueva.AddComponent<PersonaDesorientada>();
            bool asignarDecano = !rescatables.Any(persona => persona != null && persona.EsDecano);
            componenteRescate.ConfigurarComoDecano(asignarDecano);
            EditorUtility.SetDirty(componenteRescate);
            rescatables.Add(componenteRescate);
        }

        PersonaDesorientada decano = rescatables.FirstOrDefault(persona => persona != null && persona.EsDecano);
        if (decano == null)
        {
            decano = rescatables[rescatables.Count - 1];
            decano.ConfigurarComoDecano(true);
            EditorUtility.SetDirty(decano);
            PrefabUtility.RecordPrefabInstancePropertyModifications(decano);
        }

        List<PersonaDesorientada> colaboradores = rescatables
            .Where(persona => persona != null && persona != decano)
            .OrderBy(persona => persona.name)
            .ToList();

        Vector3 posicionDecano = new Vector3(CentroOficina.x, 3.255f, CentroOficina.z + 1.55f);
        ConfigurarPersona(decano, grupoPersonal.transform, "Decano FICCT", posicionDecano, true);

        Vector3[] posicionesColaboradores =
        {
            new Vector3(CentroOficina.x - 1.55f, 3.255f, CentroOficina.z - 1.75f),
            new Vector3(CentroOficina.x, 3.255f, CentroOficina.z - 1.75f),
            new Vector3(CentroOficina.x + 1.55f, 3.255f, CentroOficina.z - 1.75f),
            new Vector3(CentroOficina.x - 1.35f, 3.255f, CentroOficina.z - 0.75f),
            new Vector3(CentroOficina.x + 1.35f, 3.255f, CentroOficina.z - 0.75f)
        };

        for (int i = 0; i < colaboradores.Count; i++)
            ConfigurarPersona(colaboradores[i], grupoPersonal.transform,
                $"Colaborador oficina {i + 1}", posicionesColaboradores[i], false);

        NavMeshSurface superficie = Object.FindAnyObjectByType<NavMeshSurface>();
        if (superficie != null)
        {
            superficie.BuildNavMesh();
            EditorUtility.SetDirty(superficie);
        }
        else
        {
            Debug.LogError("No se encontró una NavMeshSurface para incluir el interior de la oficina.");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        Debug.Log("Oficina del Decanato creada. Hay seis objetivos: el decano vale 100 puntos y los cinco colaboradores 10 puntos cada uno. NavMesh reconstruido.");
    }

    static void ConfigurarPersona(PersonaDesorientada rescatable, Transform padre, string nombre,
        Vector3 posicion, bool esDecano)
    {
        if (rescatable == null)
            return;

        Undo.RecordObject(rescatable.transform, "Ubicar persona del decanato");
        Undo.RecordObject(rescatable, "Configurar rol de rescate");
        rescatable.ConfigurarComoDecano(esDecano);
        rescatable.name = nombre;
        rescatable.transform.SetParent(padre, true);
        rescatable.transform.position = posicion;

        PersonaEvacuando persona = rescatable.GetComponent<PersonaEvacuando>();
        if (persona != null)
        {
            Undo.RecordObject(persona, "Limitar actividad al interior de la oficina");
            persona.ConfigurarZonaActividad(CentroActividad, TamanoActividad);
            EditorUtility.SetDirty(persona);
            PrefabUtility.RecordPrefabInstancePropertyModifications(persona);
        }

        EditorUtility.SetDirty(rescatable);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rescatable);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rescatable.transform);
    }

    static void ActualizarPrefabPersona(GameObject prefab, Material ropa, Material piel,
        Material cabello, Material pantalon, Material zapatos, Material corbata)
    {
        GameObject contenido = PrefabUtility.LoadPrefabContents(RUTA_PERSONA);
        try
        {
            Transform cuerpo = contenido.transform.Find("Cuerpo");
            if (cuerpo == null)
                throw new System.InvalidOperationException("El prefab Persona necesita un hijo llamado Cuerpo.");

            while (cuerpo.childCount > 0)
                Object.DestroyImmediate(cuerpo.GetChild(0).gameObject);

            cuerpo.localPosition = new Vector3(0f, 0.75f, 0f);
            cuerpo.localScale = Vector3.one;

            MeshRenderer rendererCapsula = cuerpo.GetComponent<MeshRenderer>();
            if (rendererCapsula != null)
                rendererCapsula.enabled = false;

            CapsuleCollider colision = cuerpo.GetComponent<CapsuleCollider>();
            if (colision != null)
            {
                colision.height = 1.5f;
                colision.radius = 0.3f;
                colision.center = Vector3.zero;
            }

            CrearPiezaHumanoide(cuerpo, "Torso", PrimitiveType.Capsule,
                new Vector3(0f, 0f, 0f), new Vector3(0.34f, 0.37f, 0.23f), ropa);
            CrearPiezaHumanoide(cuerpo, "Cuello", PrimitiveType.Cylinder,
                new Vector3(0f, 0.36f, 0f), new Vector3(0.09f, 0.09f, 0.09f), piel);
            CrearPiezaHumanoide(cuerpo, "Cabeza", PrimitiveType.Sphere,
                new Vector3(0f, 0.50f, 0f), new Vector3(0.26f, 0.29f, 0.25f), piel);
            CrearPiezaHumanoide(cuerpo, "Cabello", PrimitiveType.Sphere,
                new Vector3(0f, 0.63f, 0.01f), new Vector3(0.27f, 0.12f, 0.27f), cabello);

            CrearPiezaHumanoide(cuerpo, "Brazo izquierdo", PrimitiveType.Capsule,
                new Vector3(-0.27f, -0.04f, 0f), new Vector3(0.115f, 0.29f, 0.115f), ropa,
                Quaternion.Euler(0f, 0f, -12f));
            CrearPiezaHumanoide(cuerpo, "Brazo derecho", PrimitiveType.Capsule,
                new Vector3(0.27f, -0.04f, 0f), new Vector3(0.115f, 0.29f, 0.115f), ropa,
                Quaternion.Euler(0f, 0f, 12f));
            CrearPiezaHumanoide(cuerpo, "Mano izquierda", PrimitiveType.Sphere,
                new Vector3(-0.31f, -0.31f, 0f), new Vector3(0.12f, 0.12f, 0.12f), piel);
            CrearPiezaHumanoide(cuerpo, "Mano derecha", PrimitiveType.Sphere,
                new Vector3(0.31f, -0.31f, 0f), new Vector3(0.12f, 0.12f, 0.12f), piel);

            CrearPiezaHumanoide(cuerpo, "Pierna izquierda", PrimitiveType.Capsule,
                new Vector3(-0.10f, -0.42f, 0f), new Vector3(0.13f, 0.30f, 0.13f), pantalon);
            CrearPiezaHumanoide(cuerpo, "Pierna derecha", PrimitiveType.Capsule,
                new Vector3(0.10f, -0.42f, 0f), new Vector3(0.13f, 0.30f, 0.13f), pantalon);
            CrearPiezaHumanoide(cuerpo, "Zapato izquierdo", PrimitiveType.Cube,
                new Vector3(-0.10f, -0.68f, -0.035f), new Vector3(0.18f, 0.09f, 0.30f), zapatos);
            CrearPiezaHumanoide(cuerpo, "Zapato derecho", PrimitiveType.Cube,
                new Vector3(0.10f, -0.68f, -0.035f), new Vector3(0.18f, 0.09f, 0.30f), zapatos);

            CrearPiezaHumanoide(cuerpo, "Ojo izquierdo", PrimitiveType.Sphere,
                new Vector3(-0.055f, 0.51f, -0.115f), new Vector3(0.035f, 0.035f, 0.025f), zapatos);
            CrearPiezaHumanoide(cuerpo, "Ojo derecho", PrimitiveType.Sphere,
                new Vector3(0.055f, 0.51f, -0.115f), new Vector3(0.035f, 0.035f, 0.025f), zapatos);
            GameObject piezaCorbata = CrearPiezaHumanoide(cuerpo, "Corbata", PrimitiveType.Cube,
                new Vector3(0f, 0.02f, -0.13f), new Vector3(0.075f, 0.31f, 0.035f), corbata);
            piezaCorbata.SetActive(false);

            AparienciaPersona apariencia = contenido.GetComponent<AparienciaPersona>();
            if (apariencia == null)
                contenido.AddComponent<AparienciaPersona>();

            PersonaEvacuando movimiento = contenido.GetComponent<PersonaEvacuando>();
            if (movimiento != null)
            {
                SerializedObject serializado = new SerializedObject(movimiento);
                serializado.FindProperty("cuerpo").objectReferenceValue = cuerpo;
                serializado.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(contenido, RUTA_PERSONA);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contenido);
        }

        AssetDatabase.ImportAsset(RUTA_PERSONA, ImportAssetOptions.ForceUpdate);
    }

    static GameObject CrearPiezaHumanoide(Transform padre, string nombre, PrimitiveType forma,
        Vector3 posicion, Vector3 escala, Material material, Quaternion rotacion = default)
    {
        GameObject pieza = GameObject.CreatePrimitive(forma);
        pieza.name = nombre;
        pieza.transform.SetParent(padre, false);
        pieza.transform.localPosition = posicion;
        pieza.transform.localRotation = rotacion == default ? Quaternion.identity : rotacion;
        pieza.transform.localScale = escala;

        Collider colision = pieza.GetComponent<Collider>();
        if (colision != null)
            Object.DestroyImmediate(colision);

        Renderer renderer = pieza.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;

        return pieza;
    }

    static void CrearPrefabOficina(Material pared, Material ventana, Material madera, Material silla)
    {
        GameObject raiz = new GameObject("OficinaDecanatoFICCT");
        try
        {
            float mitadAncho = ANCHO_OFICINA * 0.5f;
            float mitadFondo = FONDO_OFICINA * 0.5f;

            // Muros laterales y posterior, con una franja de vidrio en la parte posterior.
            CrearCaja(raiz.transform, "Muro oeste", new Vector3(-mitadAncho + 0.075f, ALTO_MUROS * 0.5f, 0f),
                new Vector3(0.15f, ALTO_MUROS, FONDO_OFICINA), pared);
            CrearCaja(raiz.transform, "Muro este", new Vector3(mitadAncho - 0.075f, ALTO_MUROS * 0.5f, 0f),
                new Vector3(0.15f, ALTO_MUROS, FONDO_OFICINA), pared);

            CrearCaja(raiz.transform, "Muro posterior inferior", new Vector3(0f, 0.4875f, mitadFondo - 0.075f),
                new Vector3(ANCHO_OFICINA, 0.975f, 0.15f), pared);
            CrearCaja(raiz.transform, "Muro posterior superior", new Vector3(0f, 2.5625f, mitadFondo - 0.075f),
                new Vector3(ANCHO_OFICINA, 0.875f, 0.15f), pared);
            CrearCaja(raiz.transform, "Pilar vidrio posterior central", new Vector3(0f, 1.55f, mitadFondo - 0.075f),
                new Vector3(2.6f, 1.15f, 0.15f), pared);
            CrearCaja(raiz.transform, "Pilar vidrio posterior izquierdo", new Vector3(-2.65f, 1.55f, mitadFondo - 0.075f),
                new Vector3(0.7f, 1.15f, 0.15f), pared);
            CrearCaja(raiz.transform, "Pilar vidrio posterior derecho", new Vector3(2.65f, 1.55f, mitadFondo - 0.075f),
                new Vector3(0.7f, 1.15f, 0.15f), pared);
            CrearCaja(raiz.transform, "Ventana posterior izquierda", new Vector3(-1.8f, 1.55f, mitadFondo - 0.08f),
                new Vector3(1.0f, 1.15f, 0.05f), ventana);
            CrearCaja(raiz.transform, "Ventana posterior derecha", new Vector3(1.8f, 1.55f, mitadFondo - 0.08f),
                new Vector3(1.0f, 1.15f, 0.05f), ventana);

            // La entrada mira al pasillo y queda abierta para que el grupo pueda evacuar.
            CrearCaja(raiz.transform, "Frente izquierdo", new Vector3(-1.8f, ALTO_MUROS * 0.5f, -mitadFondo + 0.075f),
                new Vector3(2.4f, ALTO_MUROS, 0.15f), pared);
            CrearCaja(raiz.transform, "Frente derecho", new Vector3(1.8f, ALTO_MUROS * 0.5f, -mitadFondo + 0.075f),
                new Vector3(2.4f, ALTO_MUROS, 0.15f), pared);
            CrearCaja(raiz.transform, "Dintel de entrada", new Vector3(0f, 2.65f, -mitadFondo + 0.075f),
                new Vector3(1.2f, 0.7f, 0.15f), pared);
            CrearCaja(raiz.transform, "Marco entrada izquierdo", new Vector3(-0.64f, 1.15f, -mitadFondo + 0.075f),
                new Vector3(0.08f, 2.3f, 0.12f), madera);
            CrearCaja(raiz.transform, "Marco entrada derecho", new Vector3(0.64f, 1.15f, -mitadFondo + 0.075f),
                new Vector3(0.08f, 2.3f, 0.12f), madera);
            CrearCaja(raiz.transform, "Hoja de puerta abierta", new Vector3(-0.56f, 1.05f, -mitadFondo + 0.55f),
                new Vector3(0.08f, 2.1f, 1.0f), madera);

            // Muebles compactos dejan espacio libre para que caminen los seis agentes.
            CrearEscritorio(raiz.transform, "Escritorio del decano", new Vector3(0f, 0f, 2.75f), madera);
            CrearMonitor(raiz.transform, "Monitor del decano", new Vector3(0f, 1.0f, 2.85f), pared);
            CrearEscritorio(raiz.transform, "Puesto colaboradores izquierdo", new Vector3(-1.85f, 0f, 0.4f), madera, 1.0f, 0.55f);
            CrearMonitor(raiz.transform, "Monitor colaboradores izquierdo", new Vector3(-1.85f, 0.95f, 0.4f), pared);
            CrearEscritorio(raiz.transform, "Puesto colaboradores derecho", new Vector3(1.85f, 0f, 0.4f), madera, 1.0f, 0.55f);
            CrearMonitor(raiz.transform, "Monitor colaboradores derecho", new Vector3(1.85f, 0.95f, 0.4f), pared);
            CrearCaja(raiz.transform, "Archivador", new Vector3(2.55f, 0.8f, 2.9f),
                new Vector3(0.55f, 1.6f, 0.65f), madera);
            CrearCaja(raiz.transform, "Alfombra de oficina", new Vector3(0f, 0.025f, -0.9f),
                new Vector3(3.8f, 0.04f, 1.35f), silla);

            PrefabUtility.SaveAsPrefabAsset(raiz, RUTA_OFICINA);
        }
        finally
        {
            Object.DestroyImmediate(raiz);
        }

        AssetDatabase.ImportAsset(RUTA_OFICINA, ImportAssetOptions.ForceUpdate);
    }

    static void CrearEscritorio(Transform padre, string nombre, Vector3 centro, Material material,
        float ancho = 1.55f, float fondo = 0.68f)
    {
        CrearCaja(padre, nombre + " tapa", centro + Vector3.up * 0.76f,
            new Vector3(ancho, 0.12f, fondo), material);

        float x = ancho * 0.5f - 0.08f;
        float z = fondo * 0.5f - 0.08f;
        foreach (float dx in new[] { -x, x })
        foreach (float dz in new[] { -z, z })
            CrearCaja(padre, nombre + " pata", centro + new Vector3(dx, 0.37f, dz),
                new Vector3(0.08f, 0.74f, 0.08f), material);
    }

    static void CrearMonitor(Transform padre, string nombre, Vector3 centro, Material material)
    {
        CrearCaja(padre, nombre + " pantalla", centro + Vector3.up * 0.16f,
            new Vector3(0.48f, 0.3f, 0.06f), material);
        CrearCaja(padre, nombre + " base", centro + Vector3.up * -0.06f,
            new Vector3(0.22f, 0.04f, 0.16f), material);
    }

    static GameObject CrearCaja(Transform padre, string nombre, Vector3 posicion,
        Vector3 escala, Material material)
    {
        GameObject caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caja.name = nombre;
        caja.transform.SetParent(padre, false);
        caja.transform.localPosition = posicion;
        caja.transform.localScale = escala;
        Renderer renderer = caja.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;
        return caja;
    }

    static Material ObtenerOCrearMaterial(string ruta, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material != null)
            return material;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(ruta), color = color };
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }
}
