using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum AccionTutorial
{
    Ninguna,
    PracticaControles,
    Relojes,
    ColoresDomo,
    Quiz,
    Rebote,
    FormaColor,
    Memorama,
    Resultados
}

// Muestra en la escena el ejemplo que acompaña a cada paso del tutorial.
// Vive en el canvas del tutorial porque ese objeto sigue activo mientras el menú está oculto.
public class DemostracionTutorial : MonoBehaviour
{
    public TutorialJuego tutorial;
    public GameManager gameManager;
    public Transform canvasJuego;

    static readonly Color Morado = new Color(0.62f, 0.2f, 1f, 1f);

    readonly List<GameObject> objetosCreados = new List<GameObject>();
    AccionTutorial accionActual = AccionTutorial.Ninguna;
    IMiniGame minijuego;
    bool reiniciando;

    DomoVisualFeedback Domo => gameManager.minijuegoRebote.domoVisual;

    public void Mostrar(AccionTutorial accion)
    {
        Detener();
        if (gameManager == null) return;

        accionActual = accion;
        switch (accion)
        {
            case AccionTutorial.PracticaControles: CrearPanelPractica(); break;
            case AccionTutorial.Relojes: MostrarRelojes(); break;
            case AccionTutorial.ColoresDomo: StartCoroutine(CambiarColoresDomo()); break;
            case AccionTutorial.Quiz: IniciarPractica(gameManager.quizManager); break;
            case AccionTutorial.Rebote: IniciarPractica(gameManager.minijuegoRebote); break;
            case AccionTutorial.FormaColor: IniciarPractica(gameManager.minijuegoformacolor); break;
            case AccionTutorial.Memorama: IniciarPractica(gameManager.minijuegoMemory); break;
            case AccionTutorial.Resultados: MostrarResultadosEjemplo(); break;
        }
    }

    // Deja la escena como estaba antes de la demostración
    public void Detener()
    {
        StopAllCoroutines();
        reiniciando = false;

        foreach (GameObject objeto in objetosCreados)
            if (objeto != null) Destroy(objeto);
        objetosCreados.Clear();

        if (gameManager == null || accionActual == AccionTutorial.Ninguna) return;

        switch (accionActual)
        {
            case AccionTutorial.Relojes:
                DetenerReloj(gameManager.relojVisual, false);
                DetenerReloj(gameManager.minijuegoMemory.relojVisual, true);
                gameManager.panelGameplay.SetActive(false);
                break;

            case AccionTutorial.ColoresDomo:
                if (Domo != null) Domo.SetModoLavaLamp();
                break;

            case AccionTutorial.Quiz:
            case AccionTutorial.Rebote:
            case AccionTutorial.FormaColor:
            case AccionTutorial.Memorama:
                // Terminar antes de salir de práctica para que no se registren errores
                if (minijuego != null) minijuego.Terminar();
                minijuego = null;
                gameManager.alTerminarPractica = null;
                gameManager.panelGameplay.SetActive(false);
                break;

            case AccionTutorial.Resultados:
                OcultarResultados();
                break;
        }

        accionActual = AccionTutorial.Ninguna;
    }

    // ---------- Panel de práctica ----------

    void CrearPanelPractica()
    {
        Vector2 tamanio = new Vector2(1600f, 1300f);
        GameObject panel = TutorialJuego.CrearCanvasFlotante("Canvas_Practica", tamanio, 0.75f, gameObject.layer);
        objetosCreados.Add(panel);

        SeguirVistaJugador seguir = panel.AddComponent<SeguirVistaJugador>();
        seguir.referencia = canvasJuego;
        seguir.anguloLateral = 46f;

        Image fondo = panel.AddComponent<Image>();
        fondo.color = tutorial.colorFondo;

        Vector2 centro = new Vector2(0.5f, 0.5f);

        TMP_Text titulo = tutorial.CrearTexto("Titulo", panel.transform, 90f, tutorial.colorAcento, TextAlignmentOptions.Center);
        titulo.text = "Practica aquí";
        titulo.rectTransform.sizeDelta = new Vector2(1500f, 130f);
        titulo.rectTransform.anchoredPosition = new Vector2(0f, 540f);

        for (int i = 0; i < 3; i++)
        {
            string nombre = $"Botón {i + 1}";
            Button boton = null;
            boton = tutorial.CrearBoton("Btn_Practica", nombre, panel.transform, centro,
                new Vector2((i - 1) * 500f, 320f), new Vector2(440f, 190f), 60f,
                () => StartCoroutine(MarcarBoton(boton, nombre)));
        }

        CrearCartasPractica(panel.transform);
    }

    IEnumerator MarcarBoton(Button boton, string nombre)
    {
        TMP_Text etiqueta = boton.GetComponentInChildren<TMP_Text>(true);
        etiqueta.text = "¡Bien!";
        yield return new WaitForSeconds(1f);
        etiqueta.text = nombre;
    }

    void CrearCartasPractica(Transform padre)
    {
        MinijuegoMemory memory = gameManager.minijuegoMemory;
        if (memory.prefabCartaMemory == null) return;

        List<SignalData> senales = memory.allSignals.OrderBy(_ => Random.value).Take(4).ToList();

        for (int i = 0; i < senales.Count; i++)
        {
            CartaMemory carta = Instantiate(memory.prefabCartaMemory, padre, false).GetComponent<CartaMemory>();

            // Desactivado para que no se conecte con el Memorama; la carta solo se voltea
            carta.enabled = false;
            carta.signalData = senales[i];
            if (carta.imagenCarta != null) carta.imagenCarta.enabled = false;

            RectTransform rt = (RectTransform)carta.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(150f, 250f);
            rt.localScale = Vector3.one * 2f;
            rt.anchoredPosition3D = new Vector3((i - 1.5f) * 370f, -170f, -1f);

            carta.botonCarta.onClick.AddListener(() => carta.Voltear(!carta.EstaBocaArriba()));
        }
    }

    // ---------- Relojes ----------

    void MostrarRelojes()
    {
        gameManager.quizManager.Terminar();
        gameManager.minijuegoRebote.Terminar();
        gameManager.minijuegoformacolor.Terminar();
        gameManager.minijuegoMemory.Terminar();
        PrepararPanelJuego();

        if (gameManager.aciertosDisplay != null) gameManager.aciertosDisplay.text = "Aciertos: 0";
        if (gameManager.actividadesDisplay != null)
            gameManager.actividadesDisplay.text = $"Actividades: 0/{gameManager.minijuegosObjetivo}";
        gameManager.minijuegoMemory.ActualizarTiempoRestante(gameManager.minijuegoMemory.tiempoLimiteMemory);

        if (gameManager.tiempoDisplay == null) return;
        CrearMarco((RectTransform)gameManager.tiempoDisplay.transform.parent);
        StartCoroutine(AnimarRelojes());
    }

    IEnumerator AnimarRelojes()
    {
        const float ciclo = 10f;
        while (true)
        {
            IniciarReloj(gameManager.relojVisual, ciclo);
            IniciarReloj(gameManager.minijuegoMemory.relojVisual, ciclo);

            for (float t = 0f; t < ciclo; t += Time.deltaTime)
            {
                int restante = Mathf.CeilToInt(gameManager.tiempoContrarreloj - t);
                gameManager.tiempoDisplay.text = $"{restante / 60:00}:{restante % 60:00}";
                yield return null;
            }
        }
    }

    static void IniciarReloj(RelojVisual reloj, float segundos)
    {
        if (reloj == null) return;
        reloj.cuentaRegresiva = true;
        reloj.Mostrar();
        reloj.Iniciar(segundos);
    }

    static void DetenerReloj(RelojVisual reloj, bool ocultar)
    {
        if (reloj == null) return;
        reloj.Detener();
        if (ocultar) reloj.Ocultar();
    }

    // Marco morado alrededor del panel indicado
    void CrearMarco(RectTransform panel)
    {
        const float grosor = 30f;
        CrearLado(panel, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, grosor));
        CrearLado(panel, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, grosor));
        CrearLado(panel, Vector2.zero, new Vector2(0f, 1f), new Vector2(grosor, 0f));
        CrearLado(panel, new Vector2(1f, 0f), Vector2.one, new Vector2(grosor, 0f));
    }

    void CrearLado(RectTransform panel, Vector2 anclaMin, Vector2 anclaMax, Vector2 tamanio)
    {
        RectTransform rt = (RectTransform)tutorial.CrearObjetoUI("Marco_Tutorial", panel).transform;
        rt.anchorMin = anclaMin;
        rt.anchorMax = anclaMax;
        rt.sizeDelta = tamanio;
        rt.anchoredPosition3D = new Vector3(0f, 0f, -1f);

        Image imagen = rt.gameObject.AddComponent<Image>();
        imagen.color = Morado;
        imagen.raycastTarget = false;
        objetosCreados.Add(rt.gameObject);
    }

    // ---------- Domo ----------

    IEnumerator CambiarColoresDomo()
    {
        if (Domo == null) yield break;

        SignalGroup[] grupos = { SignalGroup.Preventiva, SignalGroup.Restrictiva, SignalGroup.Informativa };
        for (int i = 0; ; i = (i + 1) % grupos.Length)
        {
            Domo.SetGrupo(grupos[i]);
            yield return new WaitForSeconds(2f);
        }
    }

    // ---------- Actividades ----------

    void PrepararPanelJuego()
    {
        gameManager.panelGameplay.SetActive(true);
        if (gameManager.canvasGroupGameplay != null) gameManager.canvasGroupGameplay.alpha = 1f;
        if (gameManager.panelLogo != null) gameManager.panelLogo.gameObject.SetActive(false);
    }

    void IniciarPractica(IMiniGame actividad)
    {
        minijuego = actividad;
        gameManager.alTerminarPractica = ReiniciarActividad;
        PrepararPanelJuego();
        minijuego.Iniciar();
    }

    // La actividad se repite hasta que el jugador cambie de paso
    void ReiniciarActividad()
    {
        if (reiniciando) return;
        reiniciando = true;
        StartCoroutine(ReiniciarTrasPausa());
    }

    IEnumerator ReiniciarTrasPausa()
    {
        yield return new WaitForSeconds(0.8f);
        minijuego.Terminar();
        minijuego.Iniciar();
        reiniciando = false;
    }

    // ---------- Resultados ----------

    void MostrarResultadosEjemplo()
    {
        PanelResultados resultados = gameManager.panelResultados;
        if (resultados == null) return;

        string[] respuestas = { "No coincidía", "No seleccionada (tiempo agotado)", "Rombo + Rojo" };
        string[] actividades = { "Memory", "Rebote", "Forma-Color" };
        List<SignalData> senales = gameManager.quizManager.allSignals.OrderBy(_ => Random.value).Take(respuestas.Length).ToList();

        List<ErrorData> errores = senales.Select((senal, i) => new ErrorData
        {
            nombreSenal = senal.signalName,
            descripcion = senal.description,
            imagen = senal.icon,
            tipoActividad = actividades[i],
            respuestaUsuario = respuestas[i]
        }).ToList();

        resultados.MostrarResultados(4, 125f, errores);

        // "Volver al menú" abriría el menú encima del tutorial
        resultados.btnVolverMenu.interactable = false;
    }

    void OcultarResultados()
    {
        PanelResultados resultados = gameManager.panelResultados;
        if (resultados == null) return;

        resultados.StopAllCoroutines();
        resultados.btnVolverMenu.interactable = true;
        if (resultados.canvasGroupResultados != null) resultados.canvasGroupResultados.alpha = 1f;
        resultados.panelResultados.SetActive(false);
    }
}
