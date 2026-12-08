using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class MinijuegoMemory : MonoBehaviour, IMiniGame
{
    [Header("Datos")]
    public List<SignalData> allSignals;
    public int totalParejas = 10;
    public int parejasCorrectas = 2;

    [Header("UI")]
    public GameObject panelMinijuego;
    public Transform gridMemory;
    public GameObject prefabCartaMemory;
    public TMP_Text instruccionDisplay;
    public TMP_Text puntajeDisplay;
    public TMP_Text tiempoRestanteDisplay;
    [Header("Domo visual")]
    public DomoVisualFeedback domoVisual; // 🌐 Domo + figuras flotantes

    [Header("Reloj visual")]
    [Tooltip("Reloj visual (aro azul cian que se vacía). Asignar solo si se quiere usar.")]
    public RelojVisual relojVisual;

    [Header("Timing")]
    public float tiempoRevealInicial = 3f;
    public float tiempoVolteoAnimacion = 0.5f;
    public float tiempoLimiteMemory = 60f; // ⏱️ Tiempo límite del minijuego (segundos)

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoCorrecto;
    public AudioClip sonidoIncorrecto;

    private SignalGroup grupoActual;
    private int puntaje = 0;
    private int parejasEncontradas = 0;
    private List<CartaMemory> cartasMemory = new List<CartaMemory>();
    private CartaMemory cartaSeleccionada1;
    private CartaMemory cartaSeleccionada2;
    private bool esperandoClick = false;
    private float tiempoRestanteMemory = 0f; // ⏱️ Tiempo restante del minijuego
    private bool tiempoCorriendo = false; // ⏱️ Indica si el contador está activo

    public GameObject GetPanel() => panelMinijuego;

    public void Iniciar()
    {
        grupoActual = (SignalGroup)Random.Range(0, 3);
        puntaje = 0;
        parejasEncontradas = 0;
        cartaSeleccionada1 = null;
        cartaSeleccionada2 = null;
        esperandoClick = false;

        // ⏱️ Inicializa el contador de tiempo del minijuego
        tiempoRestanteMemory = tiempoLimiteMemory;
        tiempoCorriendo = false;
        ActualizarTiempoRestante(tiempoRestanteMemory);

        // ⏰ Prepara el reloj visual (cuenta regresiva del minijuego) pero NO lo inicia todavía.
        // Se mostrará e iniciará cuando termine el reveal de cartas (MostrarCartasYEmpezar).
        if (relojVisual != null)
        {
            relojVisual.cuentaRegresiva = true;
            relojVisual.Reiniciar(tiempoLimiteMemory);
            relojVisual.Ocultar(); // oculto durante el reveal
        }

        panelMinijuego.SetActive(true);
        if(instruccionDisplay != null)
            instruccionDisplay.text = $"Encuentra las {parejasCorrectas} parejas de {grupoActual}";

        CambiarColorPanelPorGrupo();
        LimpiarGrid();
        GenerarCartas();
        StartCoroutine(MostrarCartasYEmpezar());
    }

    public void Terminar()
    {
        panelMinijuego.SetActive(false);
        StopAllCoroutines();
        tiempoCorriendo = false; // ⏱️ Detiene el contador de tiempo

        // ⏰ Detiene y oculta el reloj visual al salir del minijuego
        if (relojVisual != null)
        {
            relojVisual.Detener();
            relojVisual.Ocultar();
        }

        // 🌐 Restaura el domo a su color original (LavaLamp) al salir de la actividad
        if (domoVisual != null)
            domoVisual.SetModoLavaLamp();
    }

    void Update()
    {
        // ⏱️ Contador de tiempo del minijuego: si se agota, la actividad se considera equivocada
        if (tiempoCorriendo && panelMinijuego.activeInHierarchy)
        {
            tiempoRestanteMemory -= Time.deltaTime;
            ActualizarTiempoRestante(tiempoRestanteMemory);

            if (tiempoRestanteMemory <= 0f)
            {
                tiempoRestanteMemory = 0f;
                tiempoCorriendo = false;
                TiempoAgotado();
            }
        }
    }

    // ⏱️ Se llama cuando se acaba el tiempo del minijuego
    void TiempoAgotado()
    {
        Debug.Log("⏰ ¡Se acabó el tiempo del MinijuegoMemory! Actividad perdida.");
        esperandoClick = false;
        tiempoCorriendo = false;

        if (audioSource != null && sonidoIncorrecto != null)
            audioSource.PlayOneShot(sonidoIncorrecto);

        // 🌐 Feedback visual: figuras en rojo (tiempo agotado = incorrecto)
        if (domoVisual != null) domoVisual.NotificarIncorrecto();

        // 🔧 Registrar como error las señales de las parejas NO encontradas
        var senalesNoEncontradas = new HashSet<int>();
        foreach (var carta in cartasMemory)
        {
            if (!carta.EstaEncontrada() && carta.signalData != null)
            {
                int id = carta.GetIdPareja();
                if (!senalesNoEncontradas.Contains(id))
                {
                    senalesNoEncontradas.Add(id);
                    ErrorData error = new ErrorData
                    {
                        nombreSenal = carta.signalData.signalName,
                        descripcion = carta.signalData.description,
                        imagen = carta.signalData.icon,
                        tipoActividad = "Memory",
                        respuestaUsuario = "No seleccionada (tiempo agotado)"
                    };
                    FindObjectOfType<GameManager>().RegistrarError(error);
                }
            }
        }

        // 🔧 Registrar la actividad y pasar a la siguiente
        FindObjectOfType<GameManager>().RegistrarActividad();
        FindObjectOfType<GameManager>().GenerarSiguienteActividad();
    }

    void LimpiarGrid()
    {
        foreach (Transform child in gridMemory)
        {
            Destroy(child.gameObject);
        }
        cartasMemory.Clear();
    }

    void GenerarCartas()
    {
        var senalesGrupo = allSignals.Where(s => s.group == grupoActual).ToList();
        var senalesCorrectas = senalesGrupo
            .OrderBy(_ => Random.value)
            .Take(parejasCorrectas)
            .ToList();

        var senalesIncorrectas = allSignals.Where(s => s.group != grupoActual).ToList();
        var senalesIncorrectasLista = senalesIncorrectas
            .OrderBy(_ => Random.value)
            .Take(totalParejas - parejasCorrectas)
            .ToList();

        var todasLasParejas = new List<SignalData>();
        var idsParejas = new List<int>();

        int idPareja = 0;

        foreach (var senal in senalesCorrectas)
        {
            todasLasParejas.Add(senal);
            idsParejas.Add(idPareja);
            todasLasParejas.Add(senal);
            idsParejas.Add(idPareja);
            idPareja++;
        }

        foreach (var senal in senalesIncorrectasLista)
        {
            todasLasParejas.Add(senal);
            idsParejas.Add(idPareja);
            todasLasParejas.Add(senal);
            idsParejas.Add(idPareja);
            idPareja++;
        }

        var indices = Enumerable.Range(0, todasLasParejas.Count).OrderBy(_ => Random.value).ToList();

        for (int i = 0; i < indices.Count; i++)
        {
            int idx = indices[i];
            GameObject cartaGO = Instantiate(prefabCartaMemory, gridMemory);
            CartaMemory carta = cartaGO.GetComponent<CartaMemory>();

            carta.idParejaMemory = idsParejas[idx];
            carta.signalData = todasLasParejas[idx];
            cartasMemory.Add(carta);
        }
    }

    IEnumerator MostrarCartasYEmpezar()
    {
        esperandoClick = false;
        
        foreach (var carta in cartasMemory)
        {
            carta.Voltear(true);
        }

        // 🔧 Espera a que termine la animación de volteo inicial + tiempo de memorización
        yield return new WaitForSeconds(tiempoRevealInicial + tiempoVolteoAnimacion);

        foreach (var carta in cartasMemory)
        {
            carta.Voltear(false);
        }

        // 🔧 Espera a que termine la animación de volteo de vuelta
        yield return new WaitForSeconds(tiempoVolteoAnimacion);

        Debug.Log("¡Empieza el juego!");
        esperandoClick = true;
        tiempoCorriendo = true; // ⏱️ Inicia el contador de tiempo

        // ⏰ Muestra e inicia el reloj visual cuando realmente empieza el juego
        if (relojVisual != null)
        {
            relojVisual.Mostrar();
            relojVisual.Iniciar(tiempoLimiteMemory);
        }
    }

    public void CartaSeleccionada(CartaMemory carta)
    {
        if (!esperandoClick || carta.EstaEncontrada()) return;

        // ✅ SOLUCIÓN 2: Si el jugador hace clic en la primera carta que ya tenía seleccionada, se deselecciona.
        if (carta == cartaSeleccionada1 && cartaSeleccionada2 == null)
        {
            carta.Voltear(false);
            cartaSeleccionada1 = null;
            Debug.Log("Carta deseleccionada.");
            return;
        }

        // Evitar que se use la misma cartanos como 1 y 2
        if (carta == cartaSeleccionada1) return;

        carta.Voltear(true);

        if (cartaSeleccionada1 == null)
        {
            cartaSeleccionada1 = carta;
        }
        else if (cartaSeleccionada2 == null && carta != cartaSeleccionada1)
        {
            cartaSeleccionada2 = carta;
            esperandoClick = false;
            StartCoroutine(VerificarPareja());
        }
    }

    IEnumerator VerificarPareja()
    {
        // 🔧 Espera a que termine la animación de volteo + un breve momento de observación
        yield return new WaitForSeconds(tiempoVolteoAnimacion + 0.5f);

        bool esPareja = cartaSeleccionada1.GetIdPareja() == cartaSeleccionada2.GetIdPareja();
        bool esParejasCorrecta = esPareja && 
                                  cartaSeleccionada1.GetGrupo() == grupoActual &&
                                  cartaSeleccionada2.GetGrupo() == grupoActual;

        if (esParejasCorrecta)
        {
            parejasEncontradas++;
            if(audioSource != null && sonidoCorrecto != null) audioSource.PlayOneShot(sonidoCorrecto);

            // 🌐 Feedback visual: figuras en verde (correcto)
            if (domoVisual != null) domoVisual.NotificarCorrecto();
            
            cartaSeleccionada1.MarcarEncontrada();
            cartaSeleccionada2.MarcarEncontrada();
            
            // 🔧 NUEVO: Registra esta pareja como acierto y como actividad
        

            if (parejasEncontradas >= parejasCorrectas)
            {
                yield return new WaitForSeconds(1f);
                FindObjectOfType<GameManager>().RegistrarAcierto();
                FindObjectOfType<GameManager>().RegistrarActividad();
                Terminar();
                FindObjectOfType<GameManager>().GenerarSiguienteActividad();
                yield break;
            }
        }
        else
        {
            if(audioSource != null && sonidoIncorrecto != null) audioSource.PlayOneShot(sonidoIncorrecto);

            // 🌐 Feedback visual: figuras en rojo (incorrecto)
            if (domoVisual != null) domoVisual.NotificarIncorrecto();

            // 🔧 NUEVO: Registrar ambas cartas como error
            ErrorData error1 = new ErrorData
            {
                nombreSenal = cartaSeleccionada1.signalData.signalName,
                descripcion = cartaSeleccionada1.signalData.description,
                imagen = cartaSeleccionada1.signalData.icon,
                tipoActividad = "Memory",
                respuestaUsuario = "No coincidía"
            };
            FindObjectOfType<GameManager>().RegistrarError(error1);

            cartaSeleccionada1.Voltear(false);
            cartaSeleccionada2.Voltear(false);
        }

        cartaSeleccionada1 = null;
        cartaSeleccionada2 = null;
        ActualizarPuntaje();
        esperandoClick = true;
    }

    public void ActualizarTiempoRestante(float tiempoRestante)
    {
        if (tiempoRestanteDisplay != null)
        {
            int minutos = (int)(tiempoRestante / 60f);
            int segundos = (int)(tiempoRestante % 60f);
            tiempoRestanteDisplay.text = $"Tiempo: {minutos:00}:{segundos:00}";
        }
    }

    void ActualizarPuntaje()
    {
        if(puntajeDisplay != null)
            puntajeDisplay.text = $"Parejas encontradas: {parejasEncontradas}/{parejasCorrectas}";
    }

    void CambiarColorPanelPorGrupo()
    {
        // 🌐 Cambia el color del domo según el grupo elegido
        if (domoVisual != null)
            domoVisual.SetGrupo(grupoActual);
    }
}
