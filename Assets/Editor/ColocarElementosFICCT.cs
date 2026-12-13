using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Deja los números de aula y los extintores guardados en la escena, visibles sin dar Play.
/// </summary>
public static class ColocarElementosFICCT
{
    [MenuItem("FICCT/Colocar números de aula y extintores")]
    public static void Colocar()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Sal de Play antes de colocar los elementos.");
            return;
        }

        ExtintorJugador jugador = Object.FindAnyObjectByType<ExtintorJugador>();
        if (jugador == null || jugador.ExtintorOriginal == null)
        {
            Debug.LogError("No se encontró el extintor original. ¿Está abierta la escena Escenario?");
            return;
        }

        Physics.SyncTransforms();
        RotulosAulas.Crear();

        // Al volver a usar el menú se reemplazan los extintores, sin duplicarlos.
        GameObject anterior = GameObject.Find(DistribuidorEmergencia.GRUPO_EXTINTORES);
        if (anterior != null)
            Object.DestroyImmediate(anterior);
        DistribuidorEmergencia.CrearExtintores(jugador.ExtintorOriginal);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("Números de aula y extintores colocados y guardados en la escena.");
    }
}
