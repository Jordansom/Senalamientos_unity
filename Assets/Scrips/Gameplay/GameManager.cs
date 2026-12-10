using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum TipoActividad
{
    Quiz,
    MinijuegoRebote,
    MinijuegoFormaColor,
    MinijuegoMemory
}

public class GameManager : MonoBehaviour
{
    [Header("Minijuegos")]
    public QuizManager quizManager;
    public MinijuegoRebote minijuegoRebote;
    public MinijuegoFormaColor minijuegoformacolor;
    public MinijuegoMemory minijuegoMemory;

    [Header("UI Gameplay")]
    public GameObject panelGameplay;
    public TMP_Text tiempoDisplay;
    public TMP_Text aciertosDisplay;
    public TMP_Text actividadesDisplay; // 🔧 NUEVO: mostrar contador

    [Header("Transición entre actividades")]
    [Tooltip("CanvasGroup del panel de gameplay para hacer fade. Si no se asigna, se intenta obtener automáticamente.")]
    public CanvasGroup canvasGroupGameplay;
    [Tooltip("Duración del fade al cambiar de actividad (segundos).")]
    public float duracionFadeActividad = 0.4f;
    [Tooltip("Curva de suavizado del fade.")]
    public AnimationCurve curvaFade = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Reloj visual")]
    [Tooltip("Reloj visual (aro azul cian que se vacía). Asignar solo si se quiere usar.")]
    public RelojVisual relojVisual;

    [Header("Logo / Intro")]
    [Tooltip("Panel con el logo de la empresa que se muestra al iniciar el juego.")]
    public PanelLogo panelLogo;
    [Tooltip("Si true, muestra el panel del logo al iniciar cada partida.")]
    public bool mostrarLogoAlIniciar = true;

    [Header("Resultados")]
    public PanelResultados panelResultados;

    [Header("Configuración")]
    public int minijuegosObjetivo = 20;
    public float tiempoContrarreloj = 300f;

    [Header("Tracking de errores")]
    private List<ErrorData> erroresRegistrados = new List<ErrorData>();

    [Header("Panel de Finalización")]
    public GameObject panelFinal;
    public Button btnVerResultados;

    private List<TipoActividad> bagDeActividades = new List<TipoActividad>();
    private IMiniGame minijuegoActual;
    private int contadorActividades = 0;
    private int contadorAciertos = 0;

    // 🔧 NUEVO: historial para evitar repeticiones excesivas
    private int maxRepeticionesConsecutivas = 2; // máximo de veces seguidas que puede salir un mismo tipo
    private int repeticionesActualesConsecutivas = 0;

    private GameMode modoActual;
    private float tiempoInicio;
    private float tiempoLimite = 0f;
    private bool juegoEnCurso = false;
    private TipoActividad ultimoTipo = (TipoActividad)(-1); // 🔧 NUEVO: trackear tipo anterior
    private bool transicionando = false; // true mientras dura el fade entre actividades
    private bool _esPrimeraActividad = true;
    private bool _juegoTerminando = false; // se activa cuando se llama a TerminarJuego
    private bool _juegoFinalizado = false; // cuando la corrutina de finalización terminó

    // Modo práctica del tutorial: mientras tenga valor no se cuentan aciertos ni errores
    // y, al acabar una actividad, se avisa aquí en vez de pasar a la siguiente.
    public System.Action alTerminarPractica;

    void Start()
    {
        panelFinal.SetActive(false);
        panelGameplay.SetActive(false);
        if (canvasGroupGameplay == null && panelGameplay != null)
            canvasGroupGameplay = panelGameplay.GetComponent<CanvasGroup>();

        // Desactivar todos los minijuegos al inicio
        quizManager.Terminar();
        minijuegoRebote.Terminar();
        minijuegoformacolor.Terminar();
        minijuegoMemory.Terminar();
    }

    void Update()
    {
        if (!juegoEnCurso) return;

        float tiempoTranscurrido = Time.time - tiempoInicio;

        ActualizarDisplayTiempo(tiempoTranscurrido);

        if (modoActual == GameMode.Contrarreloj)
        {
            if (tiempoTranscurrido >= tiempoLimite)
            {
                Debug.Log("¡Se acabó el tiempo!");
                TerminarJuego();
            }
        }
    }

    public void IniciarJuego(GameMode modo)
    {
        Debug.Log($"=== INICIANDO JUEGO - MODO: {modo} ===");

        alTerminarPractica = null;
        modoActual = modo;
        contadorActividades = 0;
        contadorAciertos = 0;
        tiempoInicio = Time.time;
        juegoEnCurso = true;
        ultimoTipo = (TipoActividad)(-1);
        repeticionesActualesConsecutivas = 0;
        bagDeActividades.Clear();
        erroresRegistrados.Clear();
        
        // 🔧 NUEVO: Reiniciar estas banderas
        _juegoTerminando = false;
        _juegoFinalizado = false;
        _esPrimeraActividad = true;

        if (modo == GameMode.Contrarreloj)
        {
            tiempoLimite = tiempoContrarreloj;
        }

        // ⏰ Reloj visual
        if (relojVisual != null)
        {
            relojVisual.cuentaRegresiva = (modo == GameMode.Contrarreloj);
            relojVisual.Iniciar();
        }

        // Terminar todos (limpieza)
        quizManager.Terminar();
        minijuegoRebote.Terminar();
        minijuegoformacolor.Terminar();
        minijuegoMemory.Terminar();

        panelGameplay.SetActive(true);
        canvasGroupGameplay.alpha = 1f;
        
        ActualizarDisplayAciertos();
        ActualizarDisplayActividades();
        if (panelFinal != null) panelFinal.SetActive(false);
        
        if (mostrarLogoAlIniciar && panelLogo != null)
        {
            panelLogo.MostrarLogo(() =>
            {
                GenerarSiguienteActividad();
            });
        }
        else
        {
            GenerarSiguienteActividad();
        }
    }

    private void IniciarPrimeraActividad()
    {
        // Terminar todos (por si acaso)
        quizManager.Terminar();
        minijuegoRebote.Terminar();
        minijuegoformacolor.Terminar();
        minijuegoMemory.Terminar();

        // Obtener el primer tipo
        TipoActividad tipo = SacarSiguienteTipo();

        // Iniciar el minijuego correspondiente
        switch (tipo)
        {
            case TipoActividad.Quiz:
                minijuegoActual = quizManager;
                quizManager.Iniciar();
                break;
            case TipoActividad.MinijuegoRebote:
                minijuegoActual = minijuegoRebote;
                minijuegoRebote.Iniciar();
                break;
            case TipoActividad.MinijuegoFormaColor:
                minijuegoActual = minijuegoformacolor;
                minijuegoformacolor.Iniciar();
                break;
            case TipoActividad.MinijuegoMemory:
                minijuegoActual = minijuegoMemory;
                minijuegoMemory.Iniciar();
                break;
        }

        Debug.Log($"Primera actividad generada: {tipo}");

        // Ya no es la primera
        _esPrimeraActividad = false;
    }

    TipoActividad SacarSiguienteTipo()
    {
        // Si la bolsa está vacía, la llenamos con 2 copias de cada tipo
        if (bagDeActividades.Count == 0)
        {
            for (int i = 0; i < 2; i++) // 2 copias
            {
                bagDeActividades.Add(TipoActividad.Quiz);
                bagDeActividades.Add(TipoActividad.MinijuegoRebote);
                bagDeActividades.Add(TipoActividad.MinijuegoFormaColor);
                bagDeActividades.Add(TipoActividad.MinijuegoMemory);
            }
            // Mezclar
            bagDeActividades = bagDeActividades.OrderBy(_ => Random.value).ToList();

            // Reiniciamos contadores de repeticiones
            repeticionesActualesConsecutivas = 0;
            ultimoTipo = (TipoActividad)(-1);
        }

        TipoActividad tipo = bagDeActividades[0];
        bagDeActividades.RemoveAt(0);

        // Control de repeticiones consecutivas (opcional)
        if (tipo == ultimoTipo)
            repeticionesActualesConsecutivas++;
        else
            repeticionesActualesConsecutivas = 1;

        ultimoTipo = tipo;
        return tipo;
    }

    public void GenerarSiguienteActividad()
    {
        if (alTerminarPractica != null)
        {
            alTerminarPractica();
            return;
        }

        // Si el juego ya terminó o está terminando, NO hacer nada
        if (_juegoTerminando || !juegoEnCurso) return;

        if (_esPrimeraActividad)
        {
            IniciarPrimeraActividad();
            return;
        }
        if (!transicionando)
            StartCoroutine(TransicionarActividad());
    }

    /// <summary>Corrutina que hace fade-out, cambia de actividad, y fade-in.</summary>
    IEnumerator TransicionarActividad()
    {
        transicionando = true;

        // 1. Fade-out del panel de gameplay
        yield return StartCoroutine(FadeOut());

        // 2. Termina todos los minijuegos
        quizManager.Terminar();
        minijuegoRebote.Terminar();
        minijuegoformacolor.Terminar();
        minijuegoMemory.Terminar();

        // 3. Obtén el siguiente tipo e inicia solo el nuevo
        TipoActividad tipo = SacarSiguienteTipo();

        switch (tipo)
        {
            case TipoActividad.Quiz:
                minijuegoActual = quizManager;
                quizManager.Iniciar();
                break;

            case TipoActividad.MinijuegoRebote:
                minijuegoActual = minijuegoRebote;
                minijuegoRebote.Iniciar();
                break;

            case TipoActividad.MinijuegoFormaColor:
                minijuegoActual = minijuegoformacolor;
                minijuegoformacolor.Iniciar();
                break;

            case TipoActividad.MinijuegoMemory:
                minijuegoActual = minijuegoMemory;
                minijuegoMemory.Iniciar();
                break;
        }

        Debug.Log($"Actividad generada: {tipo}");

        // 4. Fade-in del panel de gameplay
        yield return FadeIn();

        transicionando = false;
    }

    /// <summary>Fade-out del CanvasGroup de gameplay (alpha 1 → 0).</summary>
    IEnumerator FadeOut(float from = 1f, float to = 0f)
    {
        if (canvasGroupGameplay == null) yield break;

        float t = 0f;
        while (t < duracionFadeActividad)
        {
            t += Time.deltaTime;
            float n = curvaFade.Evaluate(Mathf.Clamp01(t / duracionFadeActividad));
            canvasGroupGameplay.alpha = Mathf.Lerp(from, to, n);
            yield return null;
        }
        canvasGroupGameplay.alpha = to;
    }

    /// <summary>Fade-in del CanvasGroup de gameplay (0 → 1).</summary>
    IEnumerator FadeIn()
    {
        if (canvasGroupGameplay == null) yield break;

        float t = 0f;
        while (t < duracionFadeActividad)
        {
            t += Time.deltaTime;
            float n = curvaFade.Evaluate(Mathf.Clamp01(t / duracionFadeActividad));
            canvasGroupGameplay.alpha = Mathf.Lerp(0f, 1f, n);
            yield return null;
        }
        canvasGroupGameplay.alpha = 1f;
    }

    // 🔧 NUEVO: Registrar cada actividad individual
    public void RegistrarActividad()
    {
        // 🛑 Si el juego ya terminó, salir sin hacer nada
        if (!juegoEnCurso) return;

        contadorActividades++;
        ActualizarDisplayActividades();
        
        Debug.Log($"Actividad registrada: {contadorActividades}/{minijuegosObjetivo}");

        if (contadorActividades >= minijuegosObjetivo)
        {
            Debug.Log("¡Completaste 20 minijuegos!");
            TerminarJuego();
        }
    }

    public void RegistrarAcierto()
    {
        if (alTerminarPractica != null) return;
        contadorAciertos++;
        ActualizarDisplayAciertos();
    }

    // 🔧 NUEVO: Registrar un error
    public void RegistrarError(ErrorData error)
    {
        if (alTerminarPractica != null) return;
        erroresRegistrados.Add(error);
        Debug.Log($"Error registrado: {error.nombreSenal}");
    }

    void ActualizarDisplayTiempo(float tiempoTranscurrido)
    {
        if (modoActual == GameMode.TiempoLibre)
        {
            int minutos = (int)(tiempoTranscurrido / 60f);
            int segundos = (int)(tiempoTranscurrido % 60f);
            if (tiempoDisplay != null)
                tiempoDisplay.text = $"{minutos:00}:{segundos:00}";
        }
        else
        {
            float tiempoRestante = tiempoLimite - tiempoTranscurrido;
            if (tiempoRestante < 0) tiempoRestante = 0;

            int minutos = (int)(tiempoRestante / 60f);
            int segundos = (int)(tiempoRestante % 60f);
            if (tiempoDisplay != null)
                tiempoDisplay.text = $"{minutos:00}:{segundos:00}";
        }
    }

    void ActualizarDisplayAciertos()
    {
        aciertosDisplay.text = $"Aciertos: {contadorAciertos}";
    }

    void ActualizarDisplayActividades()
    {
        if (actividadesDisplay != null)
            actividadesDisplay.text = $"Actividades: {contadorActividades}/{minijuegosObjetivo}";
    }

    void TerminarJuego()
    {
        if (_juegoTerminando) return; // evitar múltiples llamadas
        _juegoTerminando = true;
        juegoEnCurso = false; // marcar inmediatamente

        if (!transicionando)
            StartCoroutine(TerminarJuegoConFade());
    }

    /// <summary>Corrutina que hace fade-out del gameplay y luego muestra resultados.</summary>
    IEnumerator TerminarJuegoConFade()
    {
        transicionando = true;
        juegoEnCurso = false; // Ya está false, pero por si acaso

        // 1. Fade-out
        yield return StartCoroutine(FadeOut());

        // 2. Oculta gameplay
        panelGameplay.SetActive(false);

        // ⏰ Detiene el reloj visual
        if (relojVisual != null)
            relojVisual.Detener();

        float tiempoTotal = Time.time - tiempoInicio;
        Debug.Log($"Juego terminado - Aciertos: {contadorAciertos}, Tiempo: {tiempoTotal:F2}s");

        // 3. Muestra el panel final (en lugar de resultados directos)
        panelFinal.SetActive(true);
        // Asignar el evento al botón (si no está ya en el Inspector)
        btnVerResultados.onClick.RemoveAllListeners();
        btnVerResultados.onClick.AddListener(() =>
        {
            panelFinal.SetActive(false);
            if (panelResultados != null)
                panelResultados.MostrarResultados(contadorAciertos, tiempoTotal, erroresRegistrados);
        });

        transicionando = false;
    }
    void MostrarPanelResultados(float tiempoTotal)
    {
        Debug.Log($"Panel de resultados - Aciertos: {contadorAciertos}, Tiempo: {tiempoTotal:F2}s");
    }

    public void MostrarResultadosDirecto()
    {
        if (panelFinal != null) panelFinal.SetActive(false);
        float tiempoTotal = Time.time - tiempoInicio;
        if (panelResultados != null)
            panelResultados.MostrarResultados(contadorAciertos, tiempoTotal, erroresRegistrados);
    }
}
