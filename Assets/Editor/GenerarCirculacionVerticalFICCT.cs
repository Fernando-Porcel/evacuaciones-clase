using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Crea la circulación vertical de la FICCT y reutiliza un prefab de escalera en U.
/// </summary>
public static class GenerarCirculacionVerticalFICCT
{
    const float AlturaNivel = 3.2f;
    const float CentroHuecoX = -9f;
    const float CentroHuecoZ = -2.9f;

    const string RutaPrefabEscalera = "Assets/Prefabs/EscaleraEnU.prefab";

    [MenuItem("FICCT/Generar escaleras y ascensores")]
    public static void Generar()
    {
        GameObject edificio = GameObject.Find("EdificioFICCT");
        if (edificio == null)
        {
            Debug.LogError("No se encontró EdificioFICCT en la escena activa.");
            return;
        }

        Material materialEstructura = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_EstructuraFICCT.mat");
        Material materialAcento = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AcentoFICCT.mat");
        Material materialPiso = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AulaPiso.mat");
        Material materialPuertas = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AulaSilla.mat");

        if (materialEstructura == null || materialAcento == null || materialPiso == null || materialPuertas == null)
        {
            Debug.LogError("Falta uno de los materiales necesarios para la circulación vertical.");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Corregir escaleras y ascensores FICCT");
        int grupoUndo = Undo.GetCurrentGroup();

        if (!PrepararHuecosDeEscalera(edificio))
            return;

        // La geometría se mantiene en el prefab editado directamente en Unity.
        // Este generador solo lo reutiliza en cada piso.
        GameObject prefabEscalera = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabEscalera);
        if (prefabEscalera == null)
        {
            Debug.LogError("No se encontró Assets/Prefabs/EscaleraEnU.prefab. Crea o restaura el prefab antes de generar la circulación.");
            return;
        }

        Transform circulacionAnterior = edificio.transform.Find("Circulacion vertical");
        if (circulacionAnterior != null)
            Undo.DestroyObjectImmediate(circulacionAnterior.gameObject);

        GameObject circulacion = new GameObject("Circulacion vertical");
        Undo.RegisterCreatedObjectUndo(circulacion, "Crear circulación vertical");
        circulacion.transform.SetParent(edificio.transform, true);
        circulacion.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        // Hay cuatro conexiones entre la planta baja y el piso 4, pero ninguna hacia el techo.
        for (int piso = 0; piso < 4; piso++)
        {
            GameObject escalera = (GameObject)PrefabUtility.InstantiatePrefab(prefabEscalera);
            Undo.RegisterCreatedObjectUndo(escalera, "Instanciar prefab de escalera");
            escalera.name = "Escalera en U - piso " + piso + " a piso " + (piso + 1);
            escalera.transform.SetParent(circulacion.transform, false);
            escalera.transform.localPosition = new Vector3(CentroHuecoX, piso * AlturaNivel, CentroHuecoZ);
            escalera.transform.localRotation = Quaternion.identity;
        }

        for (int piso = 0; piso <= 4; piso++)
            CrearAccesoAscensores(circulacion.transform, piso, materialEstructura, materialAcento, materialPuertas);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Undo.CollapseUndoOperations(grupoUndo);
        Selection.activeGameObject = circulacion;

        Debug.Log("Circulación vertical actualizada: cuatro instancias del prefab EscaleraEnU, ocho vuelos de 1.55 m, llegada en piso 4, ascensores a la derecha y pictogramas sin texto.");
    }

    static bool PrepararHuecosDeEscalera(GameObject edificio)
    {
        GameObject prefabPiso = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Piso_6x6.prefab");
        if (prefabPiso == null)
        {
            Debug.LogError("No se encontró Assets/Prefabs/Piso_6x6.prefab para preparar las aberturas.");
            return false;
        }

        Material materialPredeterminado = prefabPiso.GetComponent<Renderer>() != null
            ? prefabPiso.GetComponent<Renderer>().sharedMaterial
            : null;

        for (int piso = 1; piso <= 4; piso++)
        {
            Transform grupoPiso = edificio.transform.Find("Estructura pisos 1 a 4/Piso " + piso);
            if (grupoPiso == null)
            {
                Debug.LogError("No se encontró el piso " + piso + " de la estructura.");
                return false;
            }

            Transform modulo = grupoPiso.Find("Modulo piso 2-1");
            Transform moduloConHueco = grupoPiso.Find("Modulo piso 2-1 - hueco escalera");
            Transform moduloActual = moduloConHueco != null ? moduloConHueco : modulo;
            if (moduloActual == null)
            {
                Debug.LogError("No se encontró el módulo de losa que debe abrirse en el piso " + piso + ".");
                return false;
            }

            Vector3 posicion = moduloActual.position;
            Renderer rendererActual = moduloActual.GetComponentInChildren<Renderer>();
            Material material = rendererActual != null ? rendererActual.sharedMaterial : materialPredeterminado;
            Undo.DestroyObjectImmediate(moduloActual.gameObject);

            GenerarEstructuraFICCT.CrearModuloPisoConHuecoEscalera(
                grupoPiso,
                "Modulo piso 2-1 - hueco escalera",
                posicion,
                material != null ? material : materialPredeterminado);
        }

        return true;
    }

    static void CrearAccesoAscensores(Transform padre, int piso, Material materialPared, Material materialMarco, Material materialPuerta)
    {
        float nivelBase = piso * AlturaNivel;
        const float zPared = 4.61f;
        const float zPuerta = 4.49f;
        float alturaMuro = AlturaNivel - 0.2f;
        float centroY = nivelBase + alturaMuro / 2f;
        float[] centrosAscensor = { -9.6f, -6.4f };
        const float anchoHuecoPuerta = 1.6f;
        const float anchoMuroLateral = 1.6f;

        GameObject grupoPiso = CrearGrupo("Acceso ascensores - piso " + piso, padre);
        float[] anchosPared = { anchoMuroLateral, 1.6f, anchoMuroLateral };
        float[] centrosPared = { -11.2f, -8f, -4.8f };
        for (int i = 0; i < centrosPared.Length; i++)
        {
            CrearCubo(grupoPiso.transform, "Muro ascensores " + i,
                new Vector3(centrosPared[i], centroY, zPared),
                new Vector3(anchosPared[i], alturaMuro, 0.18f), materialPared);
        }

        for (int i = 0; i < centrosAscensor.Length; i++)
        {
            float centroX = centrosAscensor[i];
            CrearCubo(grupoPiso.transform, "Marco ascensor " + (i + 1) + " izquierdo",
                new Vector3(centroX - 0.84f, nivelBase + 1f, zPuerta),
                new Vector3(0.08f, 2f, 0.12f), materialMarco, false);
            CrearCubo(grupoPiso.transform, "Marco ascensor " + (i + 1) + " derecho",
                new Vector3(centroX + 0.84f, nivelBase + 1f, zPuerta),
                new Vector3(0.08f, 2f, 0.12f), materialMarco, false);
            CrearCubo(grupoPiso.transform, "Dintel ascensor " + (i + 1),
                new Vector3(centroX, nivelBase + 2.15f, zPuerta),
                new Vector3(anchoHuecoPuerta, 0.3f, 0.12f), materialPared, false);

            CrearCubo(grupoPiso.transform, "Puerta cerrada ascensor " + (i + 1) + " hoja izquierda",
                new Vector3(centroX - 0.4f, nivelBase + 1f, zPuerta),
                new Vector3(0.78f, 2f, 0.06f), materialPuerta);
            CrearCubo(grupoPiso.transform, "Puerta cerrada ascensor " + (i + 1) + " hoja derecha",
                new Vector3(centroX + 0.4f, nivelBase + 1f, zPuerta),
                new Vector3(0.78f, 2f, 0.06f), materialPuerta);
            CrearCubo(grupoPiso.transform, "Boton ascensor " + (i + 1),
                new Vector3(centroX - 1.02f, nivelBase + 1.1f, zPuerta),
                new Vector3(0.12f, 0.28f, 0.08f), materialMarco, false);

            CrearPictogramaEmergencia(grupoPiso.transform, centroX, nivelBase + 2.62f, materialPared, materialPuerta, materialMarco);
        }
    }

    static void CrearPictogramaEmergencia(Transform padre, float centroX, float centroY, Material materialFondo, Material materialIcono, Material materialProhibicion)
    {
        const float zPanel = 4.48f;
        GameObject grupo = CrearGrupo("Pictograma no usar ascensor en emergencia", padre);
        CrearCubo(grupo.transform, "Panel pictograma", new Vector3(centroX, centroY, zPanel),
            new Vector3(0.9f, 0.56f, 0.05f), materialFondo, false);
        CrearCubo(grupo.transform, "Icono puertas ascensor izquierda", new Vector3(centroX - 0.13f, centroY, zPanel - 0.04f),
            new Vector3(0.18f, 0.34f, 0.025f), materialIcono, false);
        CrearCubo(grupo.transform, "Icono puertas ascensor derecha", new Vector3(centroX + 0.13f, centroY, zPanel - 0.04f),
            new Vector3(0.18f, 0.34f, 0.025f), materialIcono, false);
        GameObject barra = CrearCubo(grupo.transform, "Barra de prohibicion", new Vector3(centroX, centroY, zPanel - 0.065f),
            new Vector3(0.62f, 0.07f, 0.025f), materialProhibicion, false);
        barra.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
    }

    static GameObject CrearGrupo(string nombre, Transform padre)
    {
        GameObject grupo = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(grupo, "Crear " + nombre);
        grupo.transform.SetParent(padre, false);
        return grupo;
    }

    static GameObject CrearCubo(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material, bool conservarColision = true)
    {
        GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(cubo, "Crear " + nombre);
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
