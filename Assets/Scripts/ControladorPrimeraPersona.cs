using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float velocidadAgachado = 1.65f;
    [SerializeField] float gravedad = -20f;

    [Header("Agacharse")]
    [SerializeField, Min(0.6f)] float alturaAgachado = 0.9f;
    [SerializeField] Key teclaAgacharse = Key.C;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;
    float alturaDePie;
    Vector3 centroDePie;
    Vector3 posicionCamaraDePie;

    public bool EstaAgachado { get; private set; }

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        alturaDePie = controlador.height;
        centroDePie = controlador.center;
        if (camara != null)
            posicionCamaraDePie = camara.localPosition;
    }

    void OnEnable()
    {
        if (accionMover != null) accionMover.action.Enable();
        if (accionMirar != null) accionMirar.action.Enable();
        if (accionCorrer != null) accionCorrer.action.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        ActualizarAgachado();
        Mirar();
        Mover();
    }

    void Mirar()
    {
        if (camara == null || accionMirar == null)
            return;

        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void Mover()
    {
        Vector2 entrada = accionMover != null ? accionMover.action.ReadValue<Vector2>() : Vector2.zero;
        bool correr = accionCorrer != null && accionCorrer.action.IsPressed();
        float velocidad = EstaAgachado ? velocidadAgachado : (correr ? velocidadCorrer : velocidadCaminar);

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = direccion * velocidad;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        controlador.Move(movimiento * Time.deltaTime);
    }

    void ActualizarAgachado()
    {
        bool teclaPulsada = Keyboard.current != null && Keyboard.current[teclaAgacharse].isPressed;

        if (teclaPulsada && !EstaAgachado)
        {
            float nuevaAltura = Mathf.Clamp(alturaAgachado, 0.6f, alturaDePie);
            float diferencia = alturaDePie - nuevaAltura;
            controlador.height = nuevaAltura;
            controlador.center = centroDePie - Vector3.up * (diferencia * 0.5f);

            if (camara != null)
            {
                Vector3 posicion = posicionCamaraDePie;
                posicion.y = Mathf.Max(0.45f, posicion.y - diferencia * 0.8f);
                camara.localPosition = posicion;
            }

            EstaAgachado = true;
        }
        else if (!teclaPulsada && EstaAgachado && PuedePonerseDePie())
        {
            controlador.height = alturaDePie;
            controlador.center = centroDePie;
            if (camara != null)
                camara.localPosition = posicionCamaraDePie;
            EstaAgachado = false;
        }
    }

    bool PuedePonerseDePie()
    {
        float radio = Mathf.Max(0.05f, controlador.radius - controlador.skinWidth);
        Vector3 puntoInferior = transform.TransformPoint(centroDePie + Vector3.up * radio);
        Vector3 puntoSuperior = transform.TransformPoint(centroDePie + Vector3.up * (alturaDePie - radio));
        Collider[] colisiones = Physics.OverlapCapsule(puntoInferior, puntoSuperior, radio, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        foreach (Collider colision in colisiones)
        {
            if (colision.transform != transform && !colision.transform.IsChildOf(transform))
                return false;
        }

        return true;
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}
