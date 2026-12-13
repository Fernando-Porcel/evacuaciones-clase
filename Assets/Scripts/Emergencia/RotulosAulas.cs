using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Pone un letrero con el número sobre la puerta de cada aula (piso 1: 11, 12...; piso 2: 21, 22...).
/// Primero se numera un lado del pasillo y después el de enfrente.
/// Los dígitos se arman con cubos para que no se vean a través de las paredes.
/// </summary>
public static class RotulosAulas
{
    // Segmentos encendidos por dígito: arriba, arriba derecha, abajo derecha, abajo, abajo izquierda, arriba izquierda, medio.
    static readonly string[] DIGITOS =
    {
        "1111110", "0110000", "1101101", "1111001", "0110011",
        "1011011", "1011111", "1110000", "1111111", "1111011"
    };

    static readonly Vector2[] CENTROS =
    {
        new Vector2(0f, 0.09f), new Vector2(0.05f, 0.045f), new Vector2(0.05f, -0.045f), new Vector2(0f, -0.09f),
        new Vector2(-0.05f, -0.045f), new Vector2(-0.05f, 0.045f), new Vector2(0f, 0f)
    };

    public static void Crear()
    {
        Regex patron = new Regex(@"^(?:Aula|Laboratorio computo) N(\d) Bahia (\d+) (izquierda|derecha)$");
        List<(Transform aula, int piso, int bahia, bool derecha)> aulas =
            new List<(Transform, int, int, bool)>();
        Dictionary<int, int> porLado = new Dictionary<int, int>();

        foreach (Transform objeto in Object.FindObjectsByType<Transform>())
        {
            Match datos = patron.Match(objeto.name);
            if (!datos.Success)
                continue;

            int piso = int.Parse(datos.Groups[1].Value);
            int bahia = int.Parse(datos.Groups[2].Value);
            aulas.Add((objeto, piso, bahia, datos.Groups[3].Value == "derecha"));
            porLado[piso] = Mathf.Max(porLado.TryGetValue(piso, out int mayor) ? mayor : 0, bahia);
        }

        if (aulas.Count == 0)
            return;

        Renderer referencia = aulas[0].aula.GetComponentInChildren<Renderer>();
        if (referencia == null)
            return;

        Material fondo = CrearMaterial(referencia.sharedMaterial, new Color(0.05f, 0.12f, 0.3f));
        Material tinta = CrearMaterial(referencia.sharedMaterial, Color.white);

        foreach ((Transform aula, int piso, int bahia, bool derecha) in aulas)
        {
            int orden = derecha ? bahia : porLado[piso] + bahia;
            CrearRotulo(aula, $"{piso}{orden}", fondo, tinta);
        }
    }

    static void CrearRotulo(Transform aula, string numero, Material fondo, Material tinta)
    {
        // Si ya se colocó desde el menú FICCT no se crea otra vez.
        if (aula.Find("Rotulo " + numero) != null)
            return;

        Transform rotulo = new GameObject("Rotulo " + numero).transform;
        rotulo.SetParent(aula, false);
        // Centro del dintel de la puerta, por el lado del pasillo.
        rotulo.localPosition = new Vector3(4f, 2.55f, -0.015f);

        CrearPieza(rotulo, Vector3.zero, new Vector3(numero.Length * 0.17f + 0.14f, 0.32f, 0.02f), fondo);

        for (int i = 0; i < numero.Length; i++)
        {
            float x = (i - (numero.Length - 1) * 0.5f) * 0.17f;
            string segmentos = DIGITOS[numero[i] - '0'];
            for (int s = 0; s < CENTROS.Length; s++)
            {
                if (segmentos[s] != '1')
                    continue;

                bool horizontal = s == 0 || s == 3 || s == 6;
                Vector3 escala = horizontal ? new Vector3(0.11f, 0.025f, 0.01f) : new Vector3(0.025f, 0.09f, 0.01f);
                CrearPieza(rotulo, new Vector3(x + CENTROS[s].x, CENTROS[s].y, -0.016f), escala, tinta);
            }
        }
    }

    static void CrearPieza(Transform padre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        // En el editor (sin Play) hay que usar DestroyImmediate.
        if (Application.isPlaying)
            Object.Destroy(pieza.GetComponent<Collider>());
        else
            Object.DestroyImmediate(pieza.GetComponent<Collider>());
        pieza.transform.SetParent(padre, false);
        pieza.transform.localPosition = posicion;
        pieza.transform.localScale = escala;
        pieza.GetComponent<Renderer>().sharedMaterial = material;
    }

    static Material CrearMaterial(Material baseMaterial, Color color)
    {
        Material material = new Material(baseMaterial) { color = color };
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        return material;
    }
}
