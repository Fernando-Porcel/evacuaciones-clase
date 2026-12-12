using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Inicia la emergencia y avisa a todas las personas activas de la escena.
/// </summary>
public class GestorEmergencia : MonoBehaviour
{
    [SerializeField, Min(0f)] float segundosAntesDeEmpezar = 5f;
    [SerializeField] UnityEvent alIniciarEmergencia;

    bool emergenciaIniciada;

    void Start()
    {
        // Se conserva el retraso actual para que la actividad previa siga siendo visible.
        Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);
    }

    /// <summary>
    /// Puede llamarse desde el temporizador o desde un futuro pulsador de alarma.
    /// </summary>
    public void IniciarEmergencia()
    {
        if (emergenciaIniciada)
            return;

        emergenciaIniciada = true;
        Debug.Log("¡Empezó la emergencia!");

        // Usa la plataforma exterior creada para la FICCT, no el marcador del proyecto base.
        GameObject objetoPuntoEncuentro = GameObject.Find("Punto de encuentro exterior");
        Transform puntoEncuentro = objetoPuntoEncuentro != null ? objetoPuntoEncuentro.transform : null;
        if (puntoEncuentro == null)
            Debug.LogError("No se encontró la plataforma Punto de encuentro exterior.", this);

        PersonaEvacuando[] personas = FindObjectsByType<PersonaEvacuando>();
        // Asigna el destino antes de invocar eventos antiguos que también llaman a Evacuar().
        foreach (PersonaEvacuando persona in personas)
        {
            if (persona == null)
                continue;

            persona.ConfigurarPuntoEncuentro(puntoEncuentro);
        }

        // Conserva las acciones actuales: fuego, humo, luces y sonido.
        if (alIniciarEmergencia != null)
            alIniciarEmergencia.Invoke();

        foreach (PersonaEvacuando persona in personas)
        {
            if (persona == null)
                continue;

            PersonaDesorientada personaDesorientada = persona.GetComponent<PersonaDesorientada>();
            if (personaDesorientada != null)
                personaDesorientada.IniciarEmergencia(puntoEncuentro);
            else
                persona.Evacuar();
        }
    }
}
