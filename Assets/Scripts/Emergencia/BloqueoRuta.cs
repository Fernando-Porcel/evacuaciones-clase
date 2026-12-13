using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Activa un derrumbe parcial con NavMeshObstacle para que los agentes busquen otro paso.
/// </summary>
public class BloqueoRuta : MonoBehaviour
{
    [SerializeField] NavMeshObstacle obstaculo;
    [SerializeField] GameObject restosVisibles;
    [SerializeField] SenalEmergencia senal;
    [SerializeField, Min(0f)] float segundosTrasAlarma = 75f;

    bool bloqueado;

    public bool Bloqueado => bloqueado;
    public GameObject Restos => restosVisibles;

    void Awake()
    {
        if (obstaculo == null)
            obstaculo = GetComponent<NavMeshObstacle>();
        if (restosVisibles != null)
            restosVisibles.SetActive(false);
        if (obstaculo != null)
            obstaculo.enabled = false;
    }

    /// <summary>
    /// La llama el gestor de emergencia; el bloqueo aparece tras un breve retraso.
    /// </summary>
    public void Programar()
    {
        if (!bloqueado && !IsInvoking(nameof(Bloquear)))
            Invoke(nameof(Bloquear), segundosTrasAlarma);
    }

    public void Bloquear()
    {
        if (bloqueado)
            return;

        bloqueado = true;
        if (restosVisibles != null)
            restosVisibles.SetActive(true);
        if (obstaculo != null)
        {
            obstaculo.carving = true;
            obstaculo.carveOnlyStationary = false;
            obstaculo.enabled = true;
        }
        if (senal != null)
            senal.MarcarBloqueada();

        Debug.Log("Un derrumbe bloqueó parcialmente el pasillo; el NavMesh actualizará las rutas.", this);
    }
}
