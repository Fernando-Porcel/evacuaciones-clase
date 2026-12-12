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

    bool recogido;
    string aviso;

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
        if (extintorEnSuelo == null || !extintorEnSuelo.activeInHierarchy)
            return;

        if (!Physics.Raycast(camara.transform.position, camara.transform.forward, out RaycastHit impacto,
                alcanceRecoger, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return;

        Transform objetivo = impacto.collider.transform;
        if (objetivo != extintorEnSuelo.transform && !objetivo.IsChildOf(extintorEnSuelo.transform))
            return;

        aviso = "Presiona E para recoger el extintor";
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            recogido = true;
            extintorEnSuelo.SetActive(false);
            if (extintorEnMano != null)
                extintorEnMano.SetActive(true);
            aviso = "Extintor recogido. Mantén clic izquierdo para rociar";
        }
    }

    void Rociar()
    {
        if (chorro != null)
        {
            if (!chorro.isPlaying)
                chorro.Play();
            chorro.Emit(4);
        }

        aviso = "Rociando";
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

        GUIStyle estilo = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            wordWrap = true
        };

        Rect area = new Rect(Screen.width * 0.5f - 210f, Screen.height - 108f, 420f, 52f);
        GUI.Box(area, aviso, estilo);
    }
}
