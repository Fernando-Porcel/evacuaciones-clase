using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Rehace la malla de los barandales de la escalera en U: postes apoyados y pasamanos unidos.
/// Como se modifica la misma malla, las cuatro escaleras se actualizan solas.
/// </summary>
public static class ArreglarBarandalesFICCT
{
    const string RutaMalla = "Assets/Mallas/EscaleraEnU_Barandales.asset";
    const float Grosor = 0.045f;
    const float Altura = 0.95f;
    // Pegados a los bordes de la escalera (3,5 m de ancho) para dejar más espacio al subir.
    const float Fuera = 1.725f;
    const float Dentro = 0.07f;
    // Borde del fondo del descanso ampliado (prefab EscaleraEnU).
    const float FinDescanso = -3.15f;

    [MenuItem("FICCT/Arreglar barandales de las escaleras")]
    public static void Arreglar()
    {
        Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(RutaMalla);
        if (malla == null)
        {
            Debug.LogError("No se encontró " + RutaMalla);
            return;
        }

        Mesh cubo = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        List<CombineInstance> piezas = new List<CombineInstance>();

        // Primer tramo (sube hacia -Z) y segundo tramo (sube hacia +Z).
        foreach (float x in new[] { -Fuera, -Dentro })
            Tramo(piezas, cubo, x, 2f, -0.43f, 0f, 1.6f);
        foreach (float x in new[] { Dentro, Fuera })
            Tramo(piezas, cubo, x, -2f, 0.43f, 1.6f, 3.2f);

        // Descanso intermedio: barandal solo en el borde exterior, desde el final del primer tramo.
        float yMedio = 1.6f + Altura;
        Barra(piezas, cubo, new Vector3(-Fuera, yMedio, -0.43f), new Vector3(-Fuera, yMedio, FinDescanso));
        for (int i = 1; i <= 3; i++)
            Poste(piezas, cubo, -Fuera, Mathf.Lerp(-0.43f, FinDescanso, i / 3f), 1.6f);

        // El otro costado: desde el inicio del segundo tramo hasta el fondo.
        Barra(piezas, cubo, new Vector3(Fuera, yMedio, -2f), new Vector3(Fuera, yMedio, FinDescanso));
        for (int i = 1; i <= 2; i++)
            Poste(piezas, cubo, Fuera, Mathf.Lerp(-2f, FinDescanso, i / 2f), 1.6f);

        malla.Clear();
        malla.CombineMeshes(piezas.ToArray(), true, true);
        malla.RecalculateBounds();
        EditorUtility.SetDirty(malla);
        AssetDatabase.SaveAssets();
        Debug.Log("Barandales de las escaleras actualizados.");
    }

    static void Tramo(List<CombineInstance> piezas, Mesh cubo, float x, float zInicio, float zFin,
        float baseInicio, float baseFin)
    {
        for (int i = 0; i <= 3; i++)
        {
            float t = i / 3f;
            Poste(piezas, cubo, x, Mathf.Lerp(zInicio, zFin, t), Mathf.Lerp(baseInicio, baseFin, t));
        }

        Barra(piezas, cubo, new Vector3(x, baseInicio + Altura, zInicio), new Vector3(x, baseFin + Altura, zFin));
    }

    static void Poste(List<CombineInstance> piezas, Mesh cubo, float x, float z, float suelo)
    {
        Barra(piezas, cubo, new Vector3(x, suelo, z), new Vector3(x, suelo + Altura, z));
    }

    static void Barra(List<CombineInstance> piezas, Mesh cubo, Vector3 desde, Vector3 hasta)
    {
        Vector3 direccion = hasta - desde;
        piezas.Add(new CombineInstance
        {
            mesh = cubo,
            // El pequeño excedente de largo cierra las uniones entre barras.
            transform = Matrix4x4.TRS((desde + hasta) * 0.5f,
                Quaternion.FromToRotation(Vector3.forward, direccion.normalized),
                new Vector3(Grosor, Grosor, direccion.magnitude + Grosor * 0.5f))
        });
    }
}
