using System;
using System.Collections.Generic;
using UnityEngine;

public class LucesAlarma : MonoBehaviour
{
    [SerializeField] Light[] luces;
    [SerializeField] Light sol;
    [SerializeField] float intensidadMaxima = 2.2f;
    [SerializeField] float velocidad = 0.8f;
    [SerializeField] float intensidadCieloEmergencia = 0.5f;

    bool activas;

    void Awake()
    {
        foreach (Light luz in luces)
        {
            if (luz != null)
                luz.enabled = false;
        }
    }

    public void Activar()
    {
        activas = true;
        if (sol != null)
            sol.enabled = false;

        RenderSettings.ambientIntensity = intensidadCieloEmergencia;
        DynamicGI.UpdateEnvironment();

        HashSet<Light> lucesEmergencia = new HashSet<Light>(luces);
        foreach (Light luz in FindObjectsByType<Light>())
        {
            if (luz == null || lucesEmergencia.Contains(luz))
                continue;

            // Los focos que nacen del incendio iluminan el fuego, no son luces normales.
            if (luz.GetComponentInParent<Fuego>() != null)
                continue;

            luz.enabled = false;
        }

        foreach (Light luz in luces)
        {
            if (luz != null)
                luz.enabled = true;
        }
    }

    void Update()
    {
        if (!activas)
        {
            return;
        }

        float latido = 0.9f + 0.1f * Mathf.PingPong(Time.time * velocidad, 1f);
        foreach (Light luz in luces)
        {
            if (luz != null)
                luz.intensity = intensidadMaxima * (0.6f + 0.4f * latido);
        }
    }
}
