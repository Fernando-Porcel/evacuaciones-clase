using UnityEngine;

/// <summary>
/// Aplica ropa de distintos colores al modelo humanoide y distingue al decano.
/// </summary>
public class AparienciaPersona : MonoBehaviour
{
    static readonly Color[] ColoresColaboradores =
    {
        new Color(0.20f, 0.42f, 0.68f),
        new Color(0.20f, 0.50f, 0.38f),
        new Color(0.60f, 0.30f, 0.30f),
        new Color(0.72f, 0.54f, 0.20f),
        new Color(0.40f, 0.36f, 0.62f)
    };

    static readonly Color ColorTrajeDecano = new Color(0.10f, 0.16f, 0.28f);
    static readonly Color ColorPantalon = new Color(0.16f, 0.19f, 0.23f);
    static readonly Color ColorZapatos = new Color(0.08f, 0.07f, 0.06f);
    static readonly Color ColorCorbata = new Color(0.72f, 0.12f, 0.12f);

    [SerializeField] Renderer torso;
    [SerializeField] Renderer brazoIzquierdo;
    [SerializeField] Renderer brazoDerecho;
    [SerializeField] Renderer pantalonIzquierdo;
    [SerializeField] Renderer pantalonDerecho;
    [SerializeField] Renderer zapatoIzquierdo;
    [SerializeField] Renderer zapatoDerecho;
    [SerializeField] GameObject corbata;

    MaterialPropertyBlock bloqueMaterial;

    void Awake()
    {
        bloqueMaterial = new MaterialPropertyBlock();
        BuscarPartesSiFaltan();

        PersonaDesorientada rol = GetComponent<PersonaDesorientada>();
        bool esDecano = rol != null && rol.EsDecano;
        Color colorCamisa = esDecano
            ? ColorTrajeDecano
            : ColoresColaboradores[Random.Range(0, ColoresColaboradores.Length)];

        AplicarColor(torso, colorCamisa);
        AplicarColor(brazoIzquierdo, colorCamisa);
        AplicarColor(brazoDerecho, colorCamisa);
        AplicarColor(pantalonIzquierdo, ColorPantalon);
        AplicarColor(pantalonDerecho, ColorPantalon);
        AplicarColor(zapatoIzquierdo, ColorZapatos);
        AplicarColor(zapatoDerecho, ColorZapatos);

        if (corbata != null)
        {
            corbata.SetActive(esDecano);
            Renderer rendererCorbata = corbata.GetComponent<Renderer>();
            AplicarColor(rendererCorbata, ColorCorbata);
        }
    }

    void BuscarPartesSiFaltan()
    {
        Transform cuerpo = transform.Find("Cuerpo");
        if (cuerpo == null)
            return;

        torso ??= BuscarRenderer(cuerpo, "Torso");
        brazoIzquierdo ??= BuscarRenderer(cuerpo, "Brazo izquierdo");
        brazoDerecho ??= BuscarRenderer(cuerpo, "Brazo derecho");
        pantalonIzquierdo ??= BuscarRenderer(cuerpo, "Pierna izquierda");
        pantalonDerecho ??= BuscarRenderer(cuerpo, "Pierna derecha");
        zapatoIzquierdo ??= BuscarRenderer(cuerpo, "Zapato izquierdo");
        zapatoDerecho ??= BuscarRenderer(cuerpo, "Zapato derecho");

        if (corbata == null)
        {
            Transform accesorio = cuerpo.Find("Corbata");
            if (accesorio != null)
                corbata = accesorio.gameObject;
        }
    }

    static Renderer BuscarRenderer(Transform padre, string nombre)
    {
        Transform parte = padre.Find(nombre);
        return parte != null ? parte.GetComponent<Renderer>() : null;
    }

    void AplicarColor(Renderer renderer, Color color)
    {
        if (renderer == null)
            return;

        renderer.GetPropertyBlock(bloqueMaterial);
        bloqueMaterial.SetColor("_BaseColor", color);
        bloqueMaterial.SetColor("_Color", color);
        renderer.SetPropertyBlock(bloqueMaterial);
    }
}
