using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Crea un aula modular reutilizable y distribuye aulas y pasillos
/// en los cuatro niveles de la FICCT.
/// </summary>
public static class GenerarAulasFICCT
{
    const string RutaPrefabAula = "Assets/Prefabs/Aula.prefab";
    const string RutaPrefabLaboratorio = "Assets/Prefabs/LaboratorioComputo.prefab";
    const string RutaMaterialMesa = "Assets/Materiales/Mat_AulaMesa.mat";
    const string RutaMaterialSilla = "Assets/Materiales/Mat_AulaSilla.mat";
    const string RutaMaterialPizarra = "Assets/Materiales/Mat_AulaPizarra.mat";
    const string RutaMaterialVentana = "Assets/Materiales/Mat_AulaVentana.mat";
    const string RutaMaterialPiso = "Assets/Materiales/Mat_AulaPiso.mat";
    const string RutaMaterialPasillo = "Assets/Materiales/Mat_PasilloFICCT.mat";

    const float AnchoEdificio = 54f;
    const float LargoEdificio = 18f;
    const float AlturaNivel = 3.2f;
    const float AnchoModulo = 8f;
    const float AnchoPasillo = 3f;
    const float ProfundidadAula = 7.5f;
    const float InicioAulasX = -4f;
    const float CentroEdificioX = 9f;
    const float CentroEdificioZ = 3f;

    [MenuItem("FICCT/Generar aulas y pasillos")]
    public static void Generar()
    {
        GameObject edificio = GameObject.Find("EdificioFICCT");
        if (edificio == null)
        {
            Debug.LogError("No se encontró EdificioFICCT en la escena activa.");
            return;
        }

        Material pared = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_EstructuraFICCT.mat");
        Material acento = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_AcentoFICCT.mat");
        Material mesa = CargarOCrearMaterial(RutaMaterialMesa, new Color(0.55f, 0.34f, 0.19f));
        Material silla = CargarOCrearMaterial(RutaMaterialSilla, new Color(0.14f, 0.30f, 0.52f));
        Material pizarra = CargarOCrearMaterial(RutaMaterialPizarra, new Color(0.08f, 0.25f, 0.22f));
        Material ventana = CargarOCrearMaterial(RutaMaterialVentana, new Color(0.38f, 0.68f, 0.78f));
        Material piso = CargarOCrearMaterial(RutaMaterialPiso, new Color(0.80f, 0.79f, 0.74f));
        Material pasillo = CargarOCrearMaterial(RutaMaterialPasillo, new Color(0.70f, 0.72f, 0.71f));

        if (pared == null || acento == null)
        {
            Debug.LogError("Faltan los materiales base de la estructura FICCT.");
            return;
        }

        GameObject prefabAula = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabAula);
        if (prefabAula == null)
            prefabAula = CrearPrefabAula(pared, acento, mesa, silla, pizarra, ventana, piso);
        if (prefabAula == null)
        {
            Debug.LogError("No se pudo crear Assets/Prefabs/Aula.prefab.");
            return;
        }

        GameObject prefabLaboratorio = CrearPrefabLaboratorio(prefabAula, mesa, silla, pizarra, ventana);
        if (prefabLaboratorio == null)
        {
            Debug.LogError("No se pudo crear Assets/Prefabs/LaboratorioComputo.prefab.");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Crear aulas y pasillos de la FICCT");
        int grupoUndo = Undo.GetCurrentGroup();

        Transform conjuntoAnterior = edificio.transform.Find("Aulas y pasillos");
        if (conjuntoAnterior != null)
            Undo.DestroyObjectImmediate(conjuntoAnterior.gameObject);

        GameObject conjunto = CrearGrupo("Aulas y pasillos", edificio.transform);
        for (int nivel = 1; nivel <= 4; nivel++)
        {
            GameObject grupoNivel = CrearGrupo("Nivel " + nivel, conjunto.transform);
            CrearPasillo(grupoNivel.transform, nivel, pasillo);

            if (nivel == 1 || nivel == 2)
            {
                // Se reserva la primera bahía para el acceso y la segunda para
                // el núcleo de circulación: escalera a la izquierda y ascensores enfrente.
                AgregarAulas(grupoNivel.transform, prefabAula, nivel,
                    new[] { 0, 1, 2, 3 }, new[] { 0, 1, 2, 3 });
                CrearZonaDescanso(grupoNivel.transform, nivel, mesa, silla);
            }
            else if (nivel == 3)
            {
                AgregarAulas(grupoNivel.transform, prefabAula, nivel,
                    new[] { 0, 1, 2, 3, 4 }, new[] { 0, 1, 2, 3, 4 });
            }
            else if (nivel == 4)
            {
                // El último piso reutiliza el aula de cómputo con la misma distribución.
                AgregarAulas(grupoNivel.transform, prefabLaboratorio, nivel,
                    new[] { 0, 1, 2, 3, 4 }, new[] { 0, 1, 2, 3, 4 }, true);
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Undo.CollapseUndoOperations(grupoUndo);
        Selection.activeGameObject = conjunto;

        Debug.Log("Aula.prefab existente reutilizado y LaboratorioComputo.prefab de 7.5 x 8 m regenerado con pasillos centrales de 3 m. Pisos 1 y 2: ocho aulas y zona de descanso; piso 3: diez aulas; piso 4: diez laboratorios con 12 estaciones de estudiantes y una docente cada uno.");
    }

    static GameObject CrearPrefabLaboratorio(
        GameObject prefabAula, Material mesa, Material silla, Material teclado, Material pantalla)
    {
        if (prefabAula == null)
            return null;

        GameObject laboratorio = PrefabUtility.LoadPrefabContents(RutaPrefabAula);
        try
        {
            var mueblesAula = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < laboratorio.transform.childCount; i++)
            {
                Transform hijo = laboratorio.transform.GetChild(i);
                if (hijo.name.StartsWith("Pupitre ") || hijo.name.StartsWith("Silla "))
                    mueblesAula.Add(hijo.gameObject);
            }

            foreach (GameObject mueble in mueblesAula)
                Object.DestroyImmediate(mueble);

            Transform pizarraDocente = laboratorio.transform.Find("Mesa docente");
            if (pizarraDocente != null)
                Object.DestroyImmediate(pizarraDocente.gameObject);

            Transform sillaDocente = laboratorio.transform.Find("Silla docente");
            if (sillaDocente != null)
                Object.DestroyImmediate(sillaDocente.gameObject);

            int numero = 1;
            float[] filasX = { 2.7f, 4.5f, 6.3f };
            float[] columnasZ = { 1.4f, 2.9f, 4.4f, 5.9f };
            foreach (float x in filasX)
            {
                foreach (float z in columnasZ)
                {
                    CrearEstacionComputo(laboratorio.transform,
                        "Estacion de computo " + numero,
                        new Vector3(x, 0f, z), mesa, teclado, pantalla);
                    CrearSilla(laboratorio.transform,
                        "Silla laboratorio " + numero,
                        new Vector3(x + 0.9f, 0f, z), silla);
                    numero++;
                }
            }

            CrearEstacionComputo(laboratorio.transform,
                "Estacion docente", new Vector3(1.1f, 0f, 3.75f), mesa, teclado, pantalla);
            CrearSilla(laboratorio.transform, "Silla docente laboratorio",
                new Vector3(1.95f, 0f, 3.75f), silla);

            return PrefabUtility.SaveAsPrefabAsset(laboratorio, RutaPrefabLaboratorio);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(laboratorio);
        }
    }

    static void CrearEstacionComputo(
        Transform padre, string nombre, Vector3 posicion,
        Material materialMesa, Material materialTeclado, Material materialPantalla)
    {
        GameObject estacion = new GameObject(nombre);
        estacion.transform.SetParent(padre, false);
        estacion.transform.localPosition = posicion;

        CrearCubo(estacion.transform, "Mesa", new Vector3(0f, 0.74f, 0f),
            new Vector3(1.1f, 0.06f, 0.92f), materialMesa);
        CrearCubo(estacion.transform, "Pata izquierda frontal", new Vector3(-0.43f, 0.36f, -0.34f),
            new Vector3(0.05f, 0.72f, 0.05f), materialMesa);
        CrearCubo(estacion.transform, "Pata izquierda trasera", new Vector3(-0.43f, 0.36f, 0.34f),
            new Vector3(0.05f, 0.72f, 0.05f), materialMesa);
        CrearCubo(estacion.transform, "Pata derecha frontal", new Vector3(0.43f, 0.36f, -0.34f),
            new Vector3(0.05f, 0.72f, 0.05f), materialMesa);
        CrearCubo(estacion.transform, "Pata derecha trasera", new Vector3(0.43f, 0.36f, 0.34f),
            new Vector3(0.05f, 0.72f, 0.05f), materialMesa);

        // La pantalla mira hacia la pizarra, situada en el extremo de X negativo.
        CrearCubo(estacion.transform, "Carcasa monitor", new Vector3(-0.32f, 1.03f, 0f),
            new Vector3(0.08f, 0.48f, 0.62f), materialMesa, false);
        CrearCubo(estacion.transform, "Pantalla monitor", new Vector3(-0.368f, 1.04f, 0f),
            new Vector3(0.018f, 0.37f, 0.51f), materialPantalla, false);
        CrearCubo(estacion.transform, "Soporte monitor", new Vector3(-0.32f, 0.81f, 0f),
            new Vector3(0.09f, 0.12f, 0.12f), materialMesa, false);
        CrearCubo(estacion.transform, "Teclado", new Vector3(0.12f, 0.79f, 0f),
            new Vector3(0.32f, 0.035f, 0.5f), materialTeclado, false);
        CrearCubo(estacion.transform, "Mouse", new Vector3(0.18f, 0.79f, 0.34f),
            new Vector3(0.13f, 0.035f, 0.09f), materialTeclado, false);
    }

    static GameObject CrearPrefabAula(
        Material pared, Material acento, Material mesa, Material silla,
        Material pizarra, Material ventana, Material piso)
    {
        GameObject aula = new GameObject("Aula");
        float altoMuro = AlturaNivel - 0.2f;

        CrearCubo(aula.transform, "Piso interior", new Vector3(AnchoModulo / 2f, 0.025f, ProfundidadAula / 2f),
            new Vector3(AnchoModulo, 0.05f, ProfundidadAula), piso);

        // Muros laterales entre aulas.
        CrearCubo(aula.transform, "Muro lateral izquierdo", new Vector3(0.075f, altoMuro / 2f, ProfundidadAula / 2f),
            new Vector3(0.15f, altoMuro, ProfundidadAula), pared);
        CrearCubo(aula.transform, "Muro lateral derecho", new Vector3(AnchoModulo - 0.075f, altoMuro / 2f, ProfundidadAula / 2f),
            new Vector3(0.15f, altoMuro, ProfundidadAula), pared);

        // Pared hacia el pasillo con una puerta abierta al centro.
        CrearCubo(aula.transform, "Muro pasillo izquierda", new Vector3(1.725f, altoMuro / 2f, 0.075f),
            new Vector3(3.45f, altoMuro, 0.15f), pared);
        CrearCubo(aula.transform, "Muro pasillo derecha", new Vector3(6.275f, altoMuro / 2f, 0.075f),
            new Vector3(3.45f, altoMuro, 0.15f), pared);
        CrearCubo(aula.transform, "Dintel de puerta", new Vector3(4f, 2.6f, 0.075f),
            new Vector3(1.1f, 0.8f, 0.15f), pared);
        CrearCubo(aula.transform, "Marco puerta izquierdo", new Vector3(3.45f, 1.1f, 0.075f),
            new Vector3(0.08f, 2.2f, 0.15f), acento, false);
        CrearCubo(aula.transform, "Marco puerta derecho", new Vector3(4.55f, 1.1f, 0.075f),
            new Vector3(0.08f, 2.2f, 0.15f), acento, false);
        CrearCubo(aula.transform, "Puerta abierta", new Vector3(3.5f, 1.1f, 0.52f),
            new Vector3(0.06f, 2.2f, 0.95f), mesa, false);

        // Los muros y los marcos comparten exactamente los límites de cada hueco.
        CrearCubo(aula.transform, "Muro exterior bajo", new Vector3(AnchoModulo / 2f, 0.5f, ProfundidadAula - 0.075f),
            new Vector3(AnchoModulo, 1f, 0.15f), pared);
        CrearCubo(aula.transform, "Muro exterior alto", new Vector3(AnchoModulo / 2f, 2.65f, ProfundidadAula - 0.075f),
            new Vector3(AnchoModulo, 0.7f, 0.15f), pared);
        CrearCubo(aula.transform, "Pilar exterior izquierdo", new Vector3(0.325f, 1.65f, ProfundidadAula - 0.075f),
            new Vector3(0.65f, 1.3f, 0.15f), pared);
        CrearCubo(aula.transform, "Pilar exterior entre ventanas 1 y 2", new Vector3(2.775f, 1.65f, ProfundidadAula - 0.075f),
            new Vector3(0.65f, 1.3f, 0.15f), pared);
        CrearCubo(aula.transform, "Pilar exterior entre ventanas 2 y 3", new Vector3(5.225f, 1.65f, ProfundidadAula - 0.075f),
            new Vector3(0.65f, 1.3f, 0.15f), pared);
        CrearCubo(aula.transform, "Pilar exterior derecho", new Vector3(7.675f, 1.65f, ProfundidadAula - 0.075f),
            new Vector3(0.65f, 1.3f, 0.15f), pared);
        CrearVentana(aula.transform, "Ventana exterior 1", new Vector3(1.55f, 1.65f, ProfundidadAula - 0.075f), ventana, acento);
        CrearVentana(aula.transform, "Ventana exterior 2", new Vector3(4f, 1.65f, ProfundidadAula - 0.075f), ventana, acento);
        CrearVentana(aula.transform, "Ventana exterior 3", new Vector3(6.45f, 1.65f, ProfundidadAula - 0.075f), ventana, acento);

        // Pizarra y pupitres orientados hacia el frente del aula.
        CrearCubo(aula.transform, "Pizarra", new Vector3(0.18f, 1.9f, 3.75f),
            new Vector3(0.06f, 1.15f, 2.8f), pizarra, false);
        CrearCubo(aula.transform, "Marco superior pizarra", new Vector3(0.13f, 2.5f, 3.75f),
            new Vector3(0.05f, 0.06f, 2.9f), acento, false);

        // El docente queda delante de los estudiantes; 3 filas por 4 columnas
        // dejan espacio libre para caminar y evitan que los muebles se encimen.
        int numeroPupitre = 1;
        float[] filasX = { 2.5f, 4.3f, 6.1f };
        float[] columnasZ = { 1.55f, 3.0f, 4.5f, 6.0f };
        foreach (float x in filasX)
        {
            foreach (float z in columnasZ)
            {
                CrearPupitre(aula.transform, "Pupitre " + numeroPupitre, new Vector3(x, 0f, z), mesa);
                CrearSilla(aula.transform, "Silla " + numeroPupitre, new Vector3(x + 0.55f, 0f, z), silla);
                numeroPupitre++;
            }
        }

        CrearPupitreDocente(aula.transform, "Mesa docente", new Vector3(1.05f, 0f, 3.75f), mesa);
        CrearSilla(aula.transform, "Silla docente", new Vector3(1.7f, 0f, 3.75f), silla);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(aula, RutaPrefabAula);
        Object.DestroyImmediate(aula);
        return prefab;
    }

    static void CrearVentana(Transform padre, string nombre, Vector3 centro, Material vidrio, Material marco)
    {
        GameObject grupo = new GameObject(nombre);
        grupo.transform.SetParent(padre, false);
        grupo.transform.localPosition = centro;
        CrearCubo(grupo.transform, "Vidrio", Vector3.zero, new Vector3(1.68f, 1.18f, 0.05f), vidrio, false);
        CrearCubo(grupo.transform, "Marco superior", new Vector3(0f, 0.62f, 0f), new Vector3(1.8f, 0.06f, 0.08f), marco, false);
        CrearCubo(grupo.transform, "Marco inferior", new Vector3(0f, -0.62f, 0f), new Vector3(1.8f, 0.06f, 0.08f), marco, false);
        CrearCubo(grupo.transform, "Marco izquierdo", new Vector3(-0.87f, 0f, 0f), new Vector3(0.06f, 1.3f, 0.08f), marco, false);
        CrearCubo(grupo.transform, "Marco derecho", new Vector3(0.87f, 0f, 0f), new Vector3(0.06f, 1.3f, 0.08f), marco, false);
    }

    static void CrearPupitre(Transform padre, string nombre, Vector3 posicion, Material material)
    {
        GameObject pupitre = new GameObject(nombre);
        pupitre.transform.SetParent(padre, false);
        pupitre.transform.localPosition = posicion;
        CrearCubo(pupitre.transform, "Tapa", new Vector3(0f, 0.74f, 0f),
            new Vector3(0.62f, 0.06f, 0.68f), material, false);
        CrearCubo(pupitre.transform, "Pata delantera izquierda", new Vector3(-0.25f, 0.36f, -0.27f),
            new Vector3(0.045f, 0.72f, 0.045f), material, false);
        CrearCubo(pupitre.transform, "Pata delantera derecha", new Vector3(-0.25f, 0.36f, 0.27f),
            new Vector3(0.045f, 0.72f, 0.045f), material, false);
        CrearCubo(pupitre.transform, "Pata trasera izquierda", new Vector3(0.25f, 0.36f, -0.27f),
            new Vector3(0.045f, 0.72f, 0.045f), material, false);
        CrearCubo(pupitre.transform, "Pata trasera derecha", new Vector3(0.25f, 0.36f, 0.27f),
            new Vector3(0.045f, 0.72f, 0.045f), material, false);
    }

    static void CrearPupitreDocente(Transform padre, string nombre, Vector3 posicion, Material material)
    {
        GameObject pupitre = new GameObject(nombre);
        pupitre.transform.SetParent(padre, false);
        pupitre.transform.localPosition = posicion;
        CrearCubo(pupitre.transform, "Tapa", new Vector3(0f, 0.74f, 0f),
            new Vector3(0.82f, 0.06f, 1.15f), material, false);
        CrearCubo(pupitre.transform, "Pata delantera izquierda", new Vector3(-0.34f, 0.36f, -0.48f),
            new Vector3(0.05f, 0.72f, 0.05f), material, false);
        CrearCubo(pupitre.transform, "Pata delantera derecha", new Vector3(-0.34f, 0.36f, 0.48f),
            new Vector3(0.05f, 0.72f, 0.05f), material, false);
        CrearCubo(pupitre.transform, "Pata trasera izquierda", new Vector3(0.34f, 0.36f, -0.48f),
            new Vector3(0.05f, 0.72f, 0.05f), material, false);
        CrearCubo(pupitre.transform, "Pata trasera derecha", new Vector3(0.34f, 0.36f, 0.48f),
            new Vector3(0.05f, 0.72f, 0.05f), material, false);
    }

    static void CrearSilla(Transform padre, string nombre, Vector3 posicion, Material material)
    {
        GameObject silla = new GameObject(nombre);
        silla.transform.SetParent(padre, false);
        silla.transform.localPosition = posicion;
        CrearCubo(silla.transform, "Asiento", new Vector3(0f, 0.46f, 0f),
            new Vector3(0.4f, 0.06f, 0.4f), material, false);
        CrearCubo(silla.transform, "Respaldo", new Vector3(0.17f, 0.72f, 0f),
            new Vector3(0.06f, 0.48f, 0.4f), material, false);
        CrearCubo(silla.transform, "Pata delantera izquierda", new Vector3(-0.15f, 0.225f, -0.15f),
            new Vector3(0.035f, 0.45f, 0.035f), material, false);
        CrearCubo(silla.transform, "Pata delantera derecha", new Vector3(-0.15f, 0.225f, 0.15f),
            new Vector3(0.035f, 0.45f, 0.035f), material, false);
        CrearCubo(silla.transform, "Pata trasera izquierda", new Vector3(0.15f, 0.225f, -0.15f),
            new Vector3(0.035f, 0.45f, 0.035f), material, false);
        CrearCubo(silla.transform, "Pata trasera derecha", new Vector3(0.15f, 0.225f, 0.15f),
            new Vector3(0.035f, 0.45f, 0.035f), material, false);
    }

    static void AgregarAulas(
        Transform padre, GameObject prefab, int nivel,
        int[] bahiasIzquierda, int[] bahiasDerecha, bool laboratorio = false)
    {
        foreach (int bahia in bahiasIzquierda)
            AgregarAula(padre, prefab, nivel, bahia, true, laboratorio);
        foreach (int bahia in bahiasDerecha)
            AgregarAula(padre, prefab, nivel, bahia, false, laboratorio);
    }

    static void AgregarAula(
        Transform padre, GameObject prefab, int nivel, int bahia,
        bool izquierda, bool laboratorio = false)
    {
        GameObject aula = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(aula, "Colocar aula reutilizable");
        aula.name = (laboratorio ? "Laboratorio computo N" : "Aula N") + nivel
            + " Bahia " + (bahia + 1) + (izquierda ? " izquierda" : " derecha");
        aula.transform.SetParent(padre, false);

        float xInicioLocal = InicioAulasX - CentroEdificioX + bahia * AnchoModulo;
        float yLocal = nivel * AlturaNivel;
        if (izquierda)
        {
            // El giro de 180° hace que el aula se extienda hacia z negativo
            // desde el borde del pasillo, sin salirse del edificio.
            aula.transform.localPosition = new Vector3(xInicioLocal + AnchoModulo, yLocal, -AnchoPasillo / 2f);
            aula.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
        else
        {
            aula.transform.localPosition = new Vector3(xInicioLocal, yLocal, AnchoPasillo / 2f);
            aula.transform.localRotation = Quaternion.identity;
        }
    }

    static void CrearPasillo(Transform padre, int nivel, Material material)
    {
        GameObject pasillo = CrearCubo(padre, "Pasillo central 3 m - nivel " + nivel,
            new Vector3(0f, nivel * AlturaNivel + 0.015f, 0f),
            new Vector3(AnchoEdificio, 0.03f, AnchoPasillo), material, false);
        Undo.RegisterCreatedObjectUndo(pasillo, "Crear pasillo central");
    }

    static void CrearZonaDescanso(Transform padre, int nivel, Material materialBanca, Material materialAsiento)
    {
        GameObject zona = CrearGrupo("Zona de descanso - piso " + nivel, padre.transform);
        CrearBanca(zona.transform, "Banca izquierda 1", new Vector3(22.5f, nivel * AlturaNivel, -5.5f), materialBanca, materialAsiento);
        CrearBanca(zona.transform, "Banca izquierda 2", new Vector3(25.5f, nivel * AlturaNivel, -5.5f), materialBanca, materialAsiento);
        CrearBanca(zona.transform, "Banca derecha 1", new Vector3(22.5f, nivel * AlturaNivel, 5.5f), materialBanca, materialAsiento);
        CrearBanca(zona.transform, "Banca derecha 2", new Vector3(25.5f, nivel * AlturaNivel, 5.5f), materialBanca, materialAsiento);
    }

    static void CrearBanca(Transform padre, string nombre, Vector3 posicionLocal, Material madera, Material asiento)
    {
        GameObject banca = CrearGrupo(nombre, padre);
        CrearCubo(banca.transform, "Asiento", new Vector3(0f, 0.48f, 0f), new Vector3(2f, 0.12f, 0.5f), asiento);
        CrearCubo(banca.transform, "Respaldo", new Vector3(0f, 0.9f, 0.2f), new Vector3(2f, 0.72f, 0.1f), madera);
        CrearCubo(banca.transform, "Pata izquierda", new Vector3(-0.75f, 0.23f, 0f), new Vector3(0.12f, 0.46f, 0.35f), madera);
        CrearCubo(banca.transform, "Pata derecha", new Vector3(0.75f, 0.23f, 0f), new Vector3(0.12f, 0.46f, 0.35f), madera);
        banca.transform.localPosition = posicionLocal;
    }

    static GameObject CrearGrupo(string nombre, Transform padre)
    {
        GameObject grupo = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(grupo, "Crear " + nombre);
        grupo.transform.SetParent(padre, false);
        return grupo;
    }

    static GameObject CrearCubo(
        Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material,
        bool conservarColision = true)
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

    static Material CargarOCrearMaterial(string ruta, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material != null)
            return material;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(ruta), color = color };
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }
}
