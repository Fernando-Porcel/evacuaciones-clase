using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Cierra con fachadas y ventanas los niveles superiores de la FICCT.
/// Reutiliza la geometría visual de las ventanas del prefab de aula.
/// </summary>
public static class GenerarFachadasFICCT
{
    const string RutaPrefabAula = "Assets/Prefabs/Aula.prefab";
    const string RutaPrefabFachada8m = "Assets/Prefabs/FachadaVentanas_8m.prefab";
    const string RutaPrefabFachada3m = "Assets/Prefabs/FachadaVentana_3m.prefab";

    const float AlturaNivel = 3.2f;
    const float AnchoModuloFachada = 8f;
    const float AnchoEdificio = 54f;
    const float ProfundidadEdificio = 18f;
    const float MedioEspesorMuro = 0.075f;
    const float AnchoPasillo = 3f;

    [MenuItem("FICCT/Generar fachadas con ventanas")]
    public static void Generar()
    {
        GameObject edificio = GameObject.Find("EdificioFICCT");
        if (edificio == null)
        {
            Debug.LogError("No se encontró EdificioFICCT en la escena activa.");
            return;
        }

        GameObject fachada8m = CrearPrefabFachada8m();
        GameObject fachada3m = CrearPrefabFachada3m();
        if (fachada8m == null || fachada3m == null)
        {
            Debug.LogError("No se pudieron preparar los prefabs reutilizables de fachada.");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Cerrar fachadas superiores de la FICCT");
        int grupoUndo = Undo.GetCurrentGroup();

        Transform fachadasAnteriores = edificio.transform.Find("Fachadas exteriores pisos 1 a 4");
        if (fachadasAnteriores != null)
            Undo.DestroyObjectImmediate(fachadasAnteriores.gameObject);

        GameObject fachadas = new GameObject("Fachadas exteriores pisos 1 a 4");
        Undo.RegisterCreatedObjectUndo(fachadas, "Crear fachadas exteriores");
        fachadas.transform.SetParent(edificio.transform, false);

        for (int nivel = 1; nivel <= 4; nivel++)
        {
            float y = nivel * AlturaNivel;

            // Las aulas ya cierran las bahías; aquí se completa el tramo del núcleo.
            AgregarTramoLateral(fachadas.transform, fachada8m, nivel,
                "Fachada norte núcleo", -27f, 14f, ProfundidadEdificio / 2f - MedioEspesorMuro, false);
            AgregarTramoLateral(fachadas.transform, fachada8m, nivel,
                "Fachada sur núcleo", -27f, 14f, -ProfundidadEdificio / 2f + MedioEspesorMuro, true);

            // En los pisos 1 y 2, las zonas de descanso ocupan el tramo final sin aulas.
            if (nivel <= 2)
            {
                AgregarTramoLateral(fachadas.transform, fachada8m, nivel,
                    "Fachada norte descanso", 19f, 8f, ProfundidadEdificio / 2f - MedioEspesorMuro, false);
                AgregarTramoLateral(fachadas.transform, fachada8m, nivel,
                    "Fachada sur descanso", 19f, 8f, -ProfundidadEdificio / 2f + MedioEspesorMuro, true);
            }

            // El extremo del núcleo cierra toda la cara corta, incluidos los pasillos.
            AgregarFachadaExtremoCompleto(fachadas.transform, fachada8m, nivel,
                -AnchoEdificio / 2f + MedioEspesorMuro, "Fachada extremo inicial");

            // En los pisos 1 y 2 también se cierra el extremo junto a las zonas de descanso.
            if (nivel <= 2)
            {
                AgregarFachadaExtremoCompleto(fachadas.transform, fachada8m, nivel,
                    AnchoEdificio / 2f - MedioEspesorMuro, "Fachada extremo final");
            }
            else
            {
                // Las aulas ya cubren los lados de este extremo; este módulo tapa el hueco del pasillo.
                AgregarFachadaExtremoPasillo(fachadas.transform, fachada3m, nivel,
                    AnchoEdificio / 2f - MedioEspesorMuro);
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Undo.CollapseUndoOperations(grupoUndo);
        Selection.activeGameObject = fachadas;

        Debug.Log("Fachadas actualizadas: pisos 1 a 4 cerrados con ventanas, incluidos los extremos de pasillo. La planta baja permanece abierta.");
    }

    static GameObject CrearPrefabFachada8m()
    {
        GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabFachada8m);
        if (existente != null)
            return existente;

        return CrearPrefabDesdeAula(RutaPrefabFachada8m, "FachadaVentanas 8 m", false);
    }

    static GameObject CrearPrefabFachada3m()
    {
        GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabFachada3m);
        if (existente != null)
            return existente;

        return CrearPrefabDesdeAula(RutaPrefabFachada3m, "FachadaVentana pasillo 3 m", true);
    }

    static GameObject CrearPrefabDesdeAula(string ruta, string nombre, bool soloVentanaCentral)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabAula) == null)
        {
            Debug.LogError("No se encontró " + RutaPrefabAula + " para reutilizar sus ventanas y muros.");
            return null;
        }

        GameObject aula = PrefabUtility.LoadPrefabContents(RutaPrefabAula);
        GameObject fachada = new GameObject(nombre);

        try
        {
            if (soloVentanaCentral)
            {
                CopiarParteFachada(aula.transform, fachada.transform, "Muro exterior bajo",
                    new Vector3(1.5f, 0.5f, 0f), new Vector3(3f, 1f, 0.15f));
                CopiarParteFachada(aula.transform, fachada.transform, "Muro exterior alto",
                    new Vector3(1.5f, 2.65f, 0f), new Vector3(3f, 0.7f, 0.15f));
                CopiarParteFachada(aula.transform, fachada.transform, "Pilar exterior izquierdo",
                    new Vector3(0.325f, 1.65f, 0f), new Vector3(0.65f, 1.3f, 0.15f));
                CopiarParteFachada(aula.transform, fachada.transform, "Pilar exterior derecho",
                    new Vector3(2.675f, 1.65f, 0f), new Vector3(0.65f, 1.3f, 0.15f));
                CopiarParteFachada(aula.transform, fachada.transform, "Ventana exterior 2",
                    new Vector3(1.5f, 1.65f, 0f), Vector3.one);
            }
            else
            {
                string[] partes =
                {
                    "Muro exterior bajo",
                    "Muro exterior alto",
                    "Pilar exterior izquierdo",
                    "Pilar exterior entre ventanas 1 y 2",
                    "Pilar exterior entre ventanas 2 y 3",
                    "Pilar exterior derecho",
                    "Ventana exterior 1",
                    "Ventana exterior 2",
                    "Ventana exterior 3"
                };

                foreach (string parte in partes)
                {
                    Transform original = aula.transform.Find(parte);
                    if (original == null)
                    {
                        Debug.LogError("Falta la pieza " + parte + " en " + RutaPrefabAula + ".");
                        return null;
                    }

                    GameObject copia = Object.Instantiate(original.gameObject, fachada.transform, false);
                    copia.name = parte;
                    Vector3 posicion = copia.transform.localPosition;
                    posicion.z = 0f;
                    copia.transform.localPosition = posicion;
                }
            }

            return PrefabUtility.SaveAsPrefabAsset(fachada, ruta);
        }
        finally
        {
            Object.DestroyImmediate(fachada);
            PrefabUtility.UnloadPrefabContents(aula);
        }
    }

    static void CopiarParteFachada(
        Transform aula, Transform destino, string nombre, Vector3 posicion, Vector3 escala)
    {
        Transform original = aula.Find(nombre);
        if (original == null)
            throw new System.InvalidOperationException("Falta la pieza " + nombre + " en " + RutaPrefabAula + ".");

        GameObject copia = Object.Instantiate(original.gameObject, destino, false);
        copia.name = nombre;
        copia.transform.localPosition = posicion;
        copia.transform.localScale = escala;
    }

    static void AgregarTramoLateral(
        Transform padre, GameObject prefab, int nivel, string nombre, float inicioX,
        float longitud, float z, bool invertirX)
    {
        int modulo = 1;
        while (longitud > 0.001f)
        {
            float ancho = Mathf.Min(AnchoModuloFachada, longitud);
            float escalaX = ancho / AnchoModuloFachada;
            float posicionX = invertirX ? inicioX + ancho : inicioX;
            InstanciarFachada(padre, prefab,
                nombre + " - nivel " + nivel + " - módulo " + modulo,
                new Vector3(posicionX, nivel * AlturaNivel, z),
                Quaternion.Euler(0f, invertirX ? 180f : 0f, 0f), escalaX);
            inicioX += ancho;
            longitud -= ancho;
            modulo++;
        }
    }

    static void AgregarFachadaExtremoCompleto(
        Transform padre, GameObject prefab, int nivel, float x, string nombre)
    {
        for (int modulo = 0; modulo < 3; modulo++)
        {
            float zInicio = ProfundidadEdificio / 2f - modulo * 6f;
            InstanciarFachada(padre, prefab,
                nombre + " - nivel " + nivel + " - módulo " + (modulo + 1),
                new Vector3(x, nivel * AlturaNivel, zInicio),
                Quaternion.Euler(0f, 90f, 0f), 0.75f);
        }
    }

    static void AgregarFachadaExtremoPasillo(Transform padre, GameObject prefab, int nivel, float x)
    {
        float zInicio = AnchoPasillo / 2f;
        InstanciarFachada(padre, prefab,
            "Fachada extremo pasillo - nivel " + nivel,
            new Vector3(x, nivel * AlturaNivel, zInicio),
            Quaternion.Euler(0f, 90f, 0f), 1f);
    }

    static void InstanciarFachada(
        Transform padre, GameObject prefab, string nombre, Vector3 posicion,
        Quaternion rotacion, float escalaX)
    {
        GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instancia, "Colocar módulo de fachada con ventanas");
        instancia.name = nombre;
        instancia.transform.SetParent(padre, false);
        instancia.transform.localPosition = posicion;
        instancia.transform.localRotation = rotacion;
        instancia.transform.localScale = new Vector3(escalaX, 1f, 1f);
    }
}
