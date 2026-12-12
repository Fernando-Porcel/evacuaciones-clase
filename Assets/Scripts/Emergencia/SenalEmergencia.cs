using UnityEngine;

/// <summary>
/// Cambia el color del pequeño indicador de ruta según el estado de la evacuación.
/// </summary>
public class SenalEmergencia : MonoBehaviour
{
    [Header("Estados de la señal")]
    [SerializeField] Color colorNormal = new Color(0.08f, 0.85f, 0.18f, 1f);
    [SerializeField] Color colorEmergencia = new Color(1f, 0.72f, 0.04f, 1f);
    [SerializeField] Color colorBloqueada = new Color(1f, 0.05f, 0.04f, 1f);
    [SerializeField, Min(0.1f)] float velocidadParpadeo = 2.5f;

    Renderer[] renderers;
    MaterialPropertyBlock bloqueMaterial;
    bool emergencia;
    bool bloqueada;

    public bool Bloqueada => bloqueada;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        bloqueMaterial = new MaterialPropertyBlock();
        AplicarColor();
    }

    public void ActivarEmergencia()
    {
        emergencia = true;
        AplicarColor();
    }

    public void MarcarBloqueada()
    {
        emergencia = true;
        bloqueada = true;
        AplicarColor();
    }

    void Update()
    {
        if (emergencia)
            AplicarColor();
    }

    void AplicarColor()
    {
        if (renderers == null || bloqueMaterial == null)
            return;

        Color color = bloqueada ? colorBloqueada : (emergencia ? colorEmergencia : colorNormal);
        if (emergencia)
            color *= 0.55f + 0.45f * Mathf.PingPong(Time.time * velocidadParpadeo, 1f);

        foreach (Renderer renderizador in renderers)
        {
            if (renderizador == null)
                continue;

            renderizador.GetPropertyBlock(bloqueMaterial);
            bloqueMaterial.SetColor("_BaseColor", color);
            bloqueMaterial.SetColor("_Color", color);
            renderizador.SetPropertyBlock(bloqueMaterial);
        }
    }
}
