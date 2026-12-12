using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Genera la estructura modular inicial del edificio de la FICCT.
/// Los pisos reutilizan el prefab de ProBuilder que ya existe en el proyecto.
/// </summary>
public static class GenerarEstructuraFICCT
{
    const string RutaPrefabPiso = "Assets/Prefabs/Piso_6x6.prefab";
    const string RutaMaterialPilares = "Assets/Materiales/Mat_EstructuraFICCT.mat";
    const string RutaMaterialAcento = "Assets/Materiales/Mat_AcentoFICCT.mat";
    const float AnchoEdificio = 54f;
    const float LargoEdificio = 18f;
    const float AlturaNivel = 3.2f;
    const float TamanoModulo = 6f;
    static readonly Vector3 CentroEdificio = new Vector3(9f, 0f, 3f);

    [MenuItem("FICCT/Generar estructura base del edificio")]
    static void Generar()
    {
        if (GameObject.Find("EdificioFICCT") != null)
        {
            Debug.LogWarning("La estructura EdificioFICCT ya existe. No se generaron duplicados.");
            return;
        }

        GameObject prefabPiso = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabPiso);
        if (prefabPiso == null)
        {
            Debug.LogError("No se encontró el prefab existente: " + RutaPrefabPiso);
            return;
        }

        Material materialPilares = CargarOCrearMaterial(
            RutaMaterialPilares, new Color(0.88f, 0.87f, 0.83f));
        Material materialAcento = CargarOCrearMaterial(
            RutaMaterialAcento, new Color(0.77f, 0.25f, 0.24f));

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Generar estructura base FICCT");
        int grupoUndo = Undo.GetCurrentGroup();

        GameObject edificio = new GameObject("EdificioFICCT");
        Undo.RegisterCreatedObjectUndo(edificio, "Crear edificio FICCT");
        edificio.transform.position = CentroEdificio;

        GameObject plantaBaja = CrearGrupo("Planta baja abierta", edificio.transform);
        GameObject niveles = CrearGrupo("Estructura pisos 1 a 4", edificio.transform);
        GameObject acentos = CrearGrupo("Marcos rojos de fachada", edificio.transform);

        CrearPisoPatio(plantaBaja.transform, materialPilares);
        CrearPilares(plantaBaja.transform, materialPilares);
        CrearPisosSuperiores(niveles.transform, prefabPiso);
        CrearCubierta(edificio.transform, prefabPiso);
        CrearMarcosRojos(acentos.transform, materialAcento);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Undo.CollapseUndoOperations(grupoUndo);
        Selection.activeGameObject = edificio;

        Debug.Log("Estructura base FICCT creada: planta baja abierta y cuatro niveles de 54 x 18 m.");
    }

    static GameObject CrearGrupo(string nombre, Transform padre)
    {
        GameObject grupo = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(grupo, "Crear " + nombre);
        grupo.transform.SetParent(padre, false);
        return grupo;
    }

    static void CrearPisoPatio(Transform padre, Material material)
    {
        GameObject piso = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(piso, "Crear piso del patio");
        piso.name = "Piso patio abierto 54x18";
        piso.transform.SetParent(padre, true);
        piso.transform.position = new Vector3(CentroEdificio.x, -0.1f, CentroEdificio.z);
        piso.transform.localScale = new Vector3(AnchoEdificio, 0.2f, LargoEdificio);
        piso.GetComponent<Renderer>().sharedMaterial = material;
    }

    static void CrearPilares(Transform padre, Material material)
    {
        // Dos filas de columnas dejan libre la mayor parte del patio de planta baja.
        int columnasFachada = Mathf.RoundToInt(AnchoEdificio / TamanoModulo);
        for (int i = 0; i <= columnasFachada; i++)
        {
            float x = CentroEdificio.x - AnchoEdificio / 2f + TamanoModulo * i;
            CrearPilar(padre, "Columna fachada norte " + i,
                new Vector3(x, AlturaNivel / 2f, CentroEdificio.z - LargoEdificio / 2f + 0.35f),
                new Vector3(0.45f, AlturaNivel, 0.45f), material);
            CrearPilar(padre, "Columna fachada sur " + i,
                new Vector3(x, AlturaNivel / 2f, CentroEdificio.z + LargoEdificio / 2f - 0.35f),
                new Vector3(0.45f, AlturaNivel, 0.45f), material);
        }

        // Una fila central sostiene los módulos sin cerrar el patio.
        for (int i = 0; i <= 3; i++)
        {
            float x = CentroEdificio.x - AnchoEdificio / 2f + AnchoEdificio / 3f * i;
            CrearPilar(padre, "Columna central " + i,
                new Vector3(x, AlturaNivel / 2f, CentroEdificio.z),
                new Vector3(0.45f, AlturaNivel, 0.45f), material);
        }

    }

    static void CrearPilar(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject pilar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(pilar, "Crear " + nombre);
        pilar.name = nombre;
        pilar.transform.SetParent(padre, true);
        pilar.transform.position = posicion;
        pilar.transform.localScale = escala;
        pilar.GetComponent<Renderer>().sharedMaterial = material;
    }

    static void CrearPisosSuperiores(Transform padre, GameObject prefabPiso)
    {
        int modulosEnAncho = Mathf.RoundToInt(AnchoEdificio / TamanoModulo);
        int modulosEnLargo = Mathf.RoundToInt(LargoEdificio / TamanoModulo);

        for (int nivel = 1; nivel <= 4; nivel++)
        {
            GameObject grupoNivel = CrearGrupo("Piso " + nivel, padre);
            float y = nivel * AlturaNivel - 0.1f;

            for (int x = 0; x < modulosEnAncho; x++)
            {
                for (int z = 0; z < modulosEnLargo; z++)
                {
                    float posicionX = CentroEdificio.x - AnchoEdificio / 2f + TamanoModulo / 2f + x * TamanoModulo;
                    float posicionZ = CentroEdificio.z - LargoEdificio / 2f + TamanoModulo / 2f + z * TamanoModulo;
                    if (x == 1 && z == 0)
                    {
                        CrearModuloPisoConHuecoEscalera(
                            grupoNivel.transform,
                            "Modulo piso " + (x + 1) + "-" + (z + 1) + " - hueco escalera",
                            new Vector3(posicionX, y, posicionZ),
                            prefabPiso.GetComponent<Renderer>().sharedMaterial);
                        continue;
                    }

                    GameObject modulo = (GameObject)PrefabUtility.InstantiatePrefab(prefabPiso);
                    Undo.RegisterCreatedObjectUndo(modulo, "Colocar módulo de piso");
                    modulo.name = "Modulo piso " + (x + 1) + "-" + (z + 1);
                    modulo.transform.SetParent(grupoNivel.transform, true);
                    modulo.transform.position = new Vector3(posicionX, y, posicionZ);
                }
            }
        }
    }

    /// <summary>
    /// Sustituye un módulo de losa de 6 x 6 m por cuatro piezas que dejan
    /// la abertura original de 3.5 x 4.8 m alrededor de la escalera.
    /// </summary>
    public static GameObject CrearModuloPisoConHuecoEscalera(
        Transform padre, string nombre, Vector3 posicionCentro, Material material)
    {
        const float medioModulo = TamanoModulo / 2f;
        const float grosor = 0.2f;
        const float huecoXMin = 1.25f;
        const float huecoXMax = 4.75f;
        const float huecoZMin = 0.7f;
        const float huecoZMax = 5.5f;

        GameObject modulo = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(modulo, "Crear losa con hueco para escalera");
        modulo.transform.SetParent(padre, true);
        modulo.transform.SetPositionAndRotation(posicionCentro, Quaternion.identity);
        modulo.transform.localScale = Vector3.one;

        CrearSegmentoLosa(modulo.transform, "Losa lateral izquierda",
            new Vector3(-medioModulo + huecoXMin / 2f, 0f, 0f),
            new Vector3(huecoXMin, grosor, TamanoModulo), material);
        CrearSegmentoLosa(modulo.transform, "Losa lateral derecha",
            new Vector3((huecoXMax + TamanoModulo) / 2f - medioModulo, 0f, 0f),
            new Vector3(TamanoModulo - huecoXMax, grosor, TamanoModulo), material);
        CrearSegmentoLosa(modulo.transform, "Losa borde exterior del hueco",
            new Vector3((huecoXMin + huecoXMax) / 2f - medioModulo, 0f, -medioModulo + huecoZMin / 2f),
            new Vector3(huecoXMax - huecoXMin, grosor, huecoZMin), material);
        CrearSegmentoLosa(modulo.transform, "Losa borde pasillo del hueco",
            new Vector3((huecoXMin + huecoXMax) / 2f - medioModulo, 0f, (huecoZMax + TamanoModulo) / 2f - medioModulo),
            new Vector3(huecoXMax - huecoXMin, grosor, TamanoModulo - huecoZMax), material);

        return modulo;
    }

    static void CrearSegmentoLosa(
        Transform padre, string nombre, Vector3 centroLocal, Vector3 dimensiones, Material material)
    {
        GameObject segmento = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(segmento, "Crear " + nombre);
        segmento.name = nombre;
        segmento.transform.SetParent(padre, false);
        segmento.transform.localPosition = centroLocal;
        segmento.transform.localScale = dimensiones;
        segmento.GetComponent<Renderer>().sharedMaterial = material;
    }

    static void CrearCubierta(Transform padre, GameObject prefabPiso)
    {
        GameObject cubierta = CrearGrupo("Cubierta", padre);
        int modulosEnAncho = Mathf.RoundToInt(AnchoEdificio / TamanoModulo);
        int modulosEnLargo = Mathf.RoundToInt(LargoEdificio / TamanoModulo);
        float y = AlturaNivel * 5f - 0.1f;

        for (int x = 0; x < modulosEnAncho; x++)
        {
            for (int z = 0; z < modulosEnLargo; z++)
            {
                float posicionX = CentroEdificio.x - AnchoEdificio / 2f + TamanoModulo / 2f + x * TamanoModulo;
                float posicionZ = CentroEdificio.z - LargoEdificio / 2f + TamanoModulo / 2f + z * TamanoModulo;
                GameObject modulo = (GameObject)PrefabUtility.InstantiatePrefab(prefabPiso);
                Undo.RegisterCreatedObjectUndo(modulo, "Colocar módulo de cubierta");
                modulo.name = "Modulo cubierta " + (x + 1) + "-" + (z + 1);
                modulo.transform.SetParent(cubierta.transform, true);
                modulo.transform.position = new Vector3(posicionX, y, posicionZ);
            }
        }
    }

    static void CrearMarcosRojos(Transform padre, Material material)
    {
        float alturaTotal = AlturaNivel * 4f;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                GameObject marco = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Undo.RegisterCreatedObjectUndo(marco, "Crear marco de fachada");
                marco.name = "Marco vertical rojo";
                marco.transform.SetParent(padre, true);
                marco.transform.position = new Vector3(
                    CentroEdificio.x + x * (AnchoEdificio / 2f - 0.5f),
                    AlturaNivel + alturaTotal / 2f,
                    CentroEdificio.z + z * (LargoEdificio / 2f - 0.5f));
                marco.transform.localScale = new Vector3(0.9f, alturaTotal, 0.9f);
                marco.GetComponent<Renderer>().sharedMaterial = material;
            }
        }
    }

    static Material CargarOCrearMaterial(string ruta, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material != null)
        {
            return material;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(ruta), color = color };
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }

}
