using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// Inicia la emergencia y avisa a todas las personas activas de la escena.
/// </summary>
public class GestorEmergencia : MonoBehaviour
{
    const float RADIO_DISTRIBUCION_PUNTO = 2.2f;
    const float ANGULO_DORADO = 2.39996323f;

    [SerializeField, Min(0f)] float segundosAntesDeEmpezar = 5f;
    [SerializeField] UnityEvent alIniciarEmergencia;

    bool emergenciaIniciada;

    public bool EmergenciaIniciada => emergenciaIniciada;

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

        GestorSimulacro gestorSimulacro = FindAnyObjectByType<GestorSimulacro>();
        if (gestorSimulacro != null)
            gestorSimulacro.IniciarSimulacro();

        // Usa la plataforma exterior creada para la FICCT, no el marcador del proyecto base.
        GameObject objetoPuntoEncuentro = GameObject.Find("Punto de encuentro exterior");
        Transform puntoEncuentro = objetoPuntoEncuentro != null ? objetoPuntoEncuentro.transform : null;
        if (puntoEncuentro == null)
            Debug.LogError("No se encontró la plataforma Punto de encuentro exterior.", this);

        PersonaEvacuando[] personas = FindObjectsByType<PersonaEvacuando>();
        // Asigna el destino antes de invocar eventos antiguos que también llaman a Evacuar().
        for (int i = 0; i < personas.Length; i++)
        {
            PersonaEvacuando persona = personas[i];
            if (persona == null)
                continue;

            persona.ConfigurarPuntoEncuentro(puntoEncuentro);
            if (puntoEncuentro != null)
                persona.ConfigurarDestinoEvacuacion(CalcularDestinoSeguro(persona, puntoEncuentro, i, personas.Length));
        }

        // Conserva las acciones actuales: fuego, humo, luces y sonido.
        if (alIniciarEmergencia != null)
            alIniciarEmergencia.Invoke();

        foreach (SenalEmergencia senal in FindObjectsByType<SenalEmergencia>())
        {
            if (senal != null)
                senal.ActivarEmergencia();
        }

        BloqueoRuta bloqueoRuta = FindAnyObjectByType<BloqueoRuta>();
        if (bloqueoRuta != null)
            bloqueoRuta.Programar();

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

    static Vector3 CalcularDestinoSeguro(PersonaEvacuando persona, Transform puntoEncuentro, int indice, int cantidad)
    {
        NavMeshAgent agente = persona.GetComponent<NavMeshAgent>();
        int mascaraAreas = agente != null ? agente.areaMask : NavMesh.AllAreas;

        float proporcion = (indice + 0.5f) / Mathf.Max(1, cantidad);
        float radio = RADIO_DISTRIBUCION_PUNTO * Mathf.Sqrt(proporcion);
        float angulo = indice * ANGULO_DORADO;
        Vector3 candidato = puntoEncuentro.position + new Vector3(
            Mathf.Cos(angulo) * radio,
            0f,
            Mathf.Sin(angulo) * radio);

        if (NavMesh.SamplePosition(candidato, out NavMeshHit destino, 1f, mascaraAreas))
            return destino.position;

        if (NavMesh.SamplePosition(puntoEncuentro.position, out destino, 3f, mascaraAreas))
            return destino.position;

        return puntoEncuentro.position;
    }
}
