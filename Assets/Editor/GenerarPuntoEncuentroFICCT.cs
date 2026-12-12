using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Crea la zona exterior de reunión y amplía los límites jugables para abarcarla.
/// </summary>
public static class GenerarPuntoEncuentroFICCT
{
    const string RutaPrefabPuntoEncuentro = "Assets/Prefabs/PuntoEncuentroFICCT.prefab";
    const float CentroX = -22f;
    const float CentroZ = 3f;

    [MenuItem("FICCT/Generar punto de encuentro")]
    public static void Generar()
    {
        GameObject edificio = GameObject.Find("EdificioFICCT");
        GameObject jugador = GameObject.Find("Jugador");
        if (edificio == null || jugador == null)
        {
            Debug.LogError("Se necesitan EdificioFICCT y Jugador en la escena activa.");
            return;
        }

        LimiteEscenario limite = jugador.GetComponent<LimiteEscenario>();
        if (limite == null)
        {
            Debug.LogError("El objeto Jugador no tiene el componente LimiteEscenario.");
            return;
        }

        Material verde = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Salida.mat");
        Material claro = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_EstructuraFICCT.mat");
        Material oscuro = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AulaPizarra.mat");
        if (verde == null || claro == null || oscuro == null)
        {
            Debug.LogError("Falta Mat_Salida, Mat_EstructuraFICCT o Mat_AulaPizarra.");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Crear punto de encuentro exterior");
        int grupoUndo = Undo.GetCurrentGroup();

        GameObject prefab = CrearPrefab(verde, claro, oscuro);
        if (prefab == null)
        {
            Debug.LogError("No se pudo crear " + RutaPrefabPuntoEncuentro + ".");
            return;
        }

        Transform puntoAnterior = edificio.transform.Find("Punto de encuentro exterior");
        if (puntoAnterior != null)
            Undo.DestroyObjectImmediate(puntoAnterior.gameObject);

        GameObject punto = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(punto, "Colocar punto de encuentro");
        punto.name = "Punto de encuentro exterior";
        punto.transform.SetParent(edificio.transform, true);
        punto.transform.SetPositionAndRotation(new Vector3(CentroX, 0f, CentroZ), Quaternion.identity);

        Undo.RecordObject(limite, "Ampliar límite del escenario");
        SerializedObject limiteSerializado = new SerializedObject(limite);
        SerializedProperty limites = limiteSerializado.FindProperty("limites");
        limites.boundsValue = new Bounds(new Vector3(5f, 8f, 3f), new Vector3(70f, 20f, 28f));
        limiteSerializado.ApplyModifiedProperties();
        EditorUtility.SetDirty(limite);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Undo.CollapseUndoOperations(grupoUndo);
        Selection.activeGameObject = punto;

        Debug.Log("Punto de encuentro exterior creado junto al frente corto. Límites jugables: X -30 a 40, Y -2 a 18, Z -11 a 17 m.");
    }

    static GameObject CrearPrefab(Material verde, Material claro, Material oscuro)
    {
        GameObject raiz = new GameObject("PuntoEncuentroFICCT");
        try
        {
            CrearCubo(raiz.transform, "Área verde de reunión",
                new Vector3(0f, -0.08f, 0f), new Vector3(8f, 0.16f, 6f), verde);

            const float anchoBorde = 0.12f;
            CrearCubo(raiz.transform, "Borde frontal", new Vector3(0f, 0.005f, -2.94f),
                new Vector3(8f, 0.025f, anchoBorde), claro, false);
            CrearCubo(raiz.transform, "Borde posterior", new Vector3(0f, 0.005f, 2.94f),
                new Vector3(8f, 0.025f, anchoBorde), claro, false);
            CrearCubo(raiz.transform, "Borde lateral izquierdo", new Vector3(-3.94f, 0.005f, 0f),
                new Vector3(anchoBorde, 0.025f, 5.88f), claro, false);
            CrearCubo(raiz.transform, "Borde lateral derecho", new Vector3(3.94f, 0.005f, 0f),
                new Vector3(anchoBorde, 0.025f, 5.88f), claro, false);

            GameObject cartel = new GameObject("Señal punto de encuentro");
            cartel.transform.SetParent(raiz.transform, false);
            cartel.transform.localPosition = new Vector3(-3.15f, 0f, 0f);
            cartel.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            CrearCubo(cartel.transform, "Panel verde", Vector3.zero,
                new Vector3(3.2f, 1.45f, 0.1f), verde);
            CrearCubo(cartel.transform, "Poste izquierdo", new Vector3(-1.35f, -1.12f, 0f),
                new Vector3(0.14f, 2.25f, 0.14f), claro);
            CrearCubo(cartel.transform, "Poste derecho", new Vector3(1.35f, -1.12f, 0f),
                new Vector3(0.14f, 2.25f, 0.14f), claro);

            GameObject textoObjeto = new GameObject("Texto punto de encuentro");
            textoObjeto.transform.SetParent(cartel.transform, false);
            textoObjeto.transform.localPosition = new Vector3(0f, 0f, 0.056f);
            TextMesh texto = textoObjeto.AddComponent<TextMesh>();
            texto.text = "PUNTO DE\nENCUENTRO";
            texto.anchor = TextAnchor.MiddleCenter;
            texto.alignment = TextAlignment.Center;
            texto.fontSize = 72;
            texto.characterSize = 0.08f;
            texto.color = Color.white;
            texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (texto.font != null)
                texto.GetComponent<MeshRenderer>().sharedMaterial = texto.font.material;

            return PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefabPuntoEncuentro);
        }
        finally
        {
            Object.DestroyImmediate(raiz);
        }
    }

    static GameObject CrearCubo(
        Transform padre, string nombre, Vector3 posicion, Vector3 escala,
        Material material, bool conservarColision = true)
    {
        GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubo.name = nombre;
        cubo.transform.SetParent(padre, false);
        cubo.transform.localPosition = posicion;
        cubo.transform.localScale = escala;
        cubo.GetComponent<Renderer>().sharedMaterial = material;
        if (!conservarColision)
            Object.DestroyImmediate(cubo.GetComponent<Collider>());
        return cubo;
    }
}
