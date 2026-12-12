using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Administra la vida del jugador y centraliza el daño de fuego y humo.
/// </summary>
public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] float vidaMaxima = 100f;
    [SerializeField] float danoPorSegundo = 8f;
    [SerializeField] float segundosEnLlamas = 1.2f;

    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
    [SerializeField] Image pantallaRoja;
    [SerializeField] ParticleSystem llamasEnVista;
    [SerializeField] AudioSource sonidoQuemadura;
    [SerializeField] GameObject mensajeFinal;

    float vida;
    float tiempoEnLlamas;
    bool derrotado;

    public float VidaActual => vida;
    public bool Derrotado => derrotado;

    void Start()
    {
        vida = vidaMaxima;
        if (barraVida != null)
        {
            barraVida.maxValue = vidaMaxima;
            barraVida.value = vida;
        }
        if (mensajeFinal != null)
            mensajeFinal.SetActive(false);
        if (pantallaRoja != null)
        {
            Color color = pantallaRoja.color;
            color.a = 0f;
            pantallaRoja.color = color;
        }
    }

    /// <summary>
    /// La llama el fuego mientras el jugador sigue dentro de su zona.
    /// </summary>
    public void Prender()
    {
        tiempoEnLlamas = segundosEnLlamas;
    }

    /// <summary>
    /// Aplica daño de cualquier fuente y actualiza la barra de vida.
    /// </summary>
    public void RecibirDano(float cantidad)
    {
        if (derrotado || cantidad <= 0f)
            return;

        vida = Mathf.Max(0f, vida - cantidad);
        if (barraVida != null)
            barraVida.value = vida;

        if (vida <= 0f)
            Perder();
    }

    void Update()
    {
        if (derrotado)
            return;

        bool ardiendo = tiempoEnLlamas > 0f;
        if (ardiendo)
        {
            tiempoEnLlamas = Mathf.Max(0f, tiempoEnLlamas - Time.deltaTime);
            RecibirDano(danoPorSegundo * Time.deltaTime);
            if (derrotado)
                return;
        }

        MostrarQuemadura(ardiendo);
    }

    void MostrarQuemadura(bool ardiendo)
    {
        if (pantallaRoja != null)
        {
            // El rojo aumenta con la vida perdida y solo parpadea levemente en contacto con fuego.
            float vidaPerdida = 1f - vida / Mathf.Max(1f, vidaMaxima);
            float alfa = vidaPerdida * 0.24f;
            if (ardiendo)
                alfa += 0.05f + Mathf.PingPong(Time.time * 0.8f, 0.04f);
            alfa = Mathf.Clamp(alfa, 0f, 0.32f);

            Color color = pantallaRoja.color;
            color.a = alfa;
            pantallaRoja.color = color;
        }

        if (llamasEnVista == null || sonidoQuemadura == null)
            return;

        if (ardiendo && !llamasEnVista.isPlaying)
        {
            llamasEnVista.Play();
            sonidoQuemadura.Play();
        }
        else if (!ardiendo && llamasEnVista.isPlaying)
        {
            llamasEnVista.Stop();
            sonidoQuemadura.Stop();
        }
    }

    void Perder()
    {
        derrotado = true;
        vida = 0f;
        if (barraVida != null)
            barraVida.value = 0f;
        if (controlador != null)
            controlador.enabled = false;
        if (llamasEnVista != null)
            llamasEnVista.Stop();
        if (sonidoQuemadura != null)
            sonidoQuemadura.Stop();
        if (mensajeFinal != null)
            mensajeFinal.SetActive(false);
        if (pantallaRoja != null)
        {
            Color color = pantallaRoja.color;
            color.a = 0.24f;
            pantallaRoja.color = color;
        }

        GestorSimulacro gestor = FindAnyObjectByType<GestorSimulacro>();
        if (gestor != null)
            gestor.RegistrarMuerteJugador();

        Debug.Log("El jugador se quedó sin vida durante la emergencia.");
    }
}
