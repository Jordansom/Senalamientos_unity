using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CartaMemory : MonoBehaviour
{
    public int idParejaMemory;
    public SignalData signalData;
    public Image imagenCarta; // La imagen de la señal (boca arriba)
    public Image fondoReverso; // 🔧 El fondo del reverso (boca abajo)
    public Button botonCarta;

    [Header("Animación de Volteo")]
    [Tooltip("Duración en segundos de la animación de volteo de la carta.")]
    public float duracionVolteo = 0.5f;

    private bool estaBocaArriba = false; 
    private bool yaEncontrada = false;
    private bool animandoVolteo = false; // 🔧 Evita volteos superpuestos

    void Awake()
    {
        // ✅ SOLUCIÓN: Lo movemos a Awake para que se oculte ANTES de que la corrutina la voltee
        if (imagenCarta != null)
            imagenCarta.enabled = true;
        // 🔧 Mostramos el reverso (fondo de boca abajo) al iniciar
        if (fondoReverso != null)
            fondoReverso.enabled = true;

        // 🔧 La carta descansa de frente (0° en Y) tanto boca abajo como boca arriba
        transform.localEulerAngles = new Vector3(0f, 0f, 0f);
    }

    void Start()
    {
        // ✅ Asegúrate de que el botón esté interactable
        if (botonCarta != null)
        {
            botonCarta.interactable = true;
            botonCarta.onClick.AddListener(OnClickCarta);
        }
        else
        {
            Debug.LogError("ERROR: botonCarta no está asignado en el prefab CartaMemory.");
        }
    }

    public void Voltear(bool bocaArriba)
    {
        // 🔧 Si ya está en el estado deseado y no está animando, no hace nada
        if (estaBocaArriba == bocaArriba && !animandoVolteo) return;

        // 🔧 Evita volteos superpuestos: detiene la animación anterior
        StopAllCoroutines();

        estaBocaArriba = bocaArriba;
        StartCoroutine(AnimarVolteo(bocaArriba));
    }

    /// <summary>
    /// 🔧 Corutina que anima el volteo de la carta rotando en el eje Y.
    /// A la mitad de la rotación (90°) se cambia el sprite para dar el efecto flip.
    /// </summary>
IEnumerator AnimarVolteo(bool bocaArriba)
{
    animandoVolteo = true;

    if (botonCarta != null) botonCarta.interactable = false;

    // 🔧 Rotaciones EXACTAS: ambos estados (boca abajo y boca arriba) terminan en 0° en Y.
    // El flip se anima pasando por 90° (de perfil) como punto medio del volteo.
    Quaternion rotacionInicial = Quaternion.Euler(0f, 0f, 0f);
    Quaternion rotacionObjetivo = Quaternion.Euler(0f, 0f, 0f);
    // Punto medio: de perfil (90°) para dar el efecto de volteo
    Quaternion rotacionMedio = Quaternion.Euler(0f, 90f, 0f);

    transform.localRotation = rotacionInicial;

    float mitad = duracionVolteo * 0.5f;
    float tiempo = 0f;

    // Primera mitad
    while (tiempo < mitad)
    {
        transform.localRotation = Quaternion.Slerp(rotacionInicial, rotacionMedio, tiempo / mitad);
        tiempo += Time.deltaTime;
        yield return null;
    }
    // 🔧 FUERZA la rotación exacta en el punto medio
    transform.localRotation = rotacionMedio;

    // Cambiar sprite en el medio
    if (bocaArriba)
    {
        if (imagenCarta != null && signalData != null && signalData.icon != null)
        {
            imagenCarta.sprite = signalData.icon;
            imagenCarta.enabled = true;
        }
        // 🔧 Ocultamos el reverso al mostrar la señal
        if (fondoReverso != null)
            fondoReverso.enabled = false;
    }
    else
    {
        if (imagenCarta != null)
            imagenCarta.enabled = false;
        // 🔧 Mostramos el reverso al ocultar la señal
        if (fondoReverso != null)
            fondoReverso.enabled = true;
    }

    // Segunda mitad
    tiempo = 0f;
    while (tiempo < mitad)
    {
        transform.localRotation = Quaternion.Slerp(rotacionMedio, rotacionObjetivo, tiempo / mitad);
        tiempo += Time.deltaTime;
        yield return null;
    }
    // 🔧 FUERZA la rotación EXACTA al final (evita derivas como 267.671°)
    transform.localRotation = rotacionObjetivo;

    animandoVolteo = false;

    if (botonCarta != null && !yaEncontrada) botonCarta.interactable = true;
}

    public void MarcarEncontrada()
    {
        yaEncontrada = true;
        estaBocaArriba = true;
        if (botonCarta != null) botonCarta.interactable = false;
        if (imagenCarta != null)
            imagenCarta.enabled = true;
        // 🔧 Ocultamos el reverso porque la carta ya está encontrada (boca arriba)
        if (fondoReverso != null)
            fondoReverso.enabled = false;

        // 🔧 Asegura que la carta quede boca arriba (0° en Y) usando localRotation
        transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        // Nota: las cartas siempre descansan de frente (0°) al usuario, tanto boca abajo como boca arriba.
    }

    public bool EstaEncontrada() => yaEncontrada;
    public bool EstaBocaArriba() => estaBocaArriba;
    public int GetIdPareja() => idParejaMemory;
    public SignalGroup GetGrupo() => signalData.group;

    void OnClickCarta()
    {
        if (yaEncontrada) return;
        
        MinijuegoMemory minijuego = FindObjectOfType<MinijuegoMemory>();
        if (minijuego != null)
            minijuego.CartaSeleccionada(this);
        else
            Debug.LogError("No se encontró MinijuegoMemory!");
    }
}