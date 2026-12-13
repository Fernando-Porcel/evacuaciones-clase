using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Recoge un extintor con E y permite rociar fuegos pequeños apuntando con la cámara.
/// </summary>
public class ExtintorJugador : MonoBehaviour
{
    [SerializeField] Camera camara;
    [SerializeField] GameObject extintorEnSuelo;
    [SerializeField] GameObject extintorEnMano;
    [SerializeField] ParticleSystem chorro;
    [SerializeField, Min(1f)] float alcanceRecoger = 2.5f;
    [SerializeField, Min(1f)] float alcanceExtintor = 5f;

    [SerializeField, Min(1f)] float segundosDeCarga = 12f;

    readonly List<GameObject> extintoresExtra = new List<GameObject>();
    bool recogido;
    float cargaRestante;
    float finAviso;
    string aviso;

    public GameObject ExtintorOriginal => extintorEnSuelo;

    /// <summary>Añade otro extintor que también se puede recoger.</summary>
    public void RegistrarExtintor(GameObject extintor)
    {
        if (extintor != null)
            extintoresExtra.Add(extintor);
    }

    void Awake()
    {
        if (camara == null)
            camara = GetComponentInChildren<Camera>();
        if (extintorEnMano != null)
            extintorEnMano.SetActive(false);
        if (chorro != null)
            chorro.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void Update()
    {
        if (Time.time >= finAviso)
            aviso = string.Empty;

        if (camara == null)
            return;

        if (!recogido)
        {
            RevisarRecogida();
            return;
        }

        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            Rociar();
        else if (chorro != null && chorro.isPlaying)
            chorro.Stop();
    }

    void RevisarRecogida()
    {
        if (!Physics.Raycast(camara.transform.position, camara.transform.forward, out RaycastHit impacto,
                alcanceRecoger, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return;

        GameObject extintor = BuscarExtintor(impacto.collider.transform);
        if (extintor == null)
            return;

        aviso = "Presiona E para recoger el extintor";
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            recogido = true;
            cargaRestante = segundosDeCarga;
            finAviso = 0f;
            extintor.SetActive(false);
            if (extintorEnMano != null)
                extintorEnMano.SetActive(true);
            aviso = "Extintor recogido. Mantén clic izquierdo para rociar";
        }
    }

    GameObject BuscarExtintor(Transform objetivo)
    {
        if (extintorEnSuelo != null && objetivo.IsChildOf(extintorEnSuelo.transform))
            return extintorEnSuelo;

        foreach (GameObject extintor in extintoresExtra)
        {
            if (extintor != null && objetivo.IsChildOf(extintor.transform))
                return extintor;
        }

        return null;
    }

    void Vaciar()
    {
        recogido = false;
        if (extintorEnMano != null)
            extintorEnMano.SetActive(false);
        if (chorro != null)
            chorro.Stop();

        aviso = "Extintor vacío. Busca otro: hay uno en cada piso";
        finAviso = Time.time + 3f;
    }

    void Rociar()
    {
        cargaRestante -= Time.deltaTime;
        if (cargaRestante <= 0f)
        {
            Vaciar();
            return;
        }

        if (chorro != null)
        {
            if (!chorro.isPlaying)
                chorro.Play();
            chorro.Emit(4);
        }

        aviso = $"Rociando. Carga: {Mathf.CeilToInt(cargaRestante)} s";
        if (!Physics.Raycast(camara.transform.position, camara.transform.forward, out RaycastHit impacto,
                alcanceExtintor, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            return;

        Fuego fuego = impacto.collider.GetComponentInParent<Fuego>();
        if (fuego == null)
            return;

        if (fuego.IntentarApagar())
            aviso = "Foco apagado; se detuvo su propagación";
        else if (fuego.Encendido && !fuego.EsExtinguible)
            aviso = "Fuego grande: evacúa, no se puede apagar";
        else
            aviso = "Ese fuego ya está apagado";
    }

    void OnGUI()
    {
        if (string.IsNullOrEmpty(aviso))
            return;

        InterfazJugador.Aplicar();
        GUIStyle estilo = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            wordWrap = true
        };

        Rect area = new Rect(InterfazJugador.Ancho * 0.5f - 210f, InterfazJugador.Alto - 108f, 420f, 52f);
        GUI.Box(area, aviso, estilo);
    }
}
