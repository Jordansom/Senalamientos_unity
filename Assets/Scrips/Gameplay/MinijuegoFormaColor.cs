using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class MinijuegoFormaColor : MonoBehaviour, IMiniGame
{
    [Header("Datos")]
    public List<SignalData> allSignals;
    public int preguntasEnMinijuego = 1;

    [Header("Mapeo Forma-Color")]
    public List<FormaColorData> combinacionesCorrectas = new List<FormaColorData>();

    [Header("UI Principal")]
    public GameObject panelMinijuego;
    public TMP_Text descripcionDisplay;
    public TMP_Text indicacionesDisplay;


    [Header("Botones Formas")]
    public Button[] botonesFormas; 
    public Image[] imagenesFormas;

    [Header("Botones Colores")]
    public Button[] botonesColores; 
    public Image[] imagenesColores;

    [Header("Feedback Visual")]
    public Image imagenFormaSeleccionada; 
    public Image imagenCartelReferencia; 

    [Header("Colores para Tintear")]
    public Color colorAmarillo = Color.yellow;
    public Color colorRojo = Color.red;
    public Color colorAzul = Color.blue;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoCorrecto;
    public AudioClip sonidoIncorrecto;

    [Header("Domo")]
    public DomoVisualFeedback domoVisual;

    private int puntaje = 0;
    private int preguntasActual = 0;
    private SignalData senalActual;
    private FormaSenal formaSeleccionada;
    private ColorSenal colorSeleccionado;
    private bool esperandoForma = true;
    private bool esperandoRespuesta = false;

    public GameObject GetPanel() => panelMinijuego;

    public void Iniciar()
    {
        puntaje = 0;
        preguntasActual = 0;
        panelMinijuego.SetActive(true);

        ConfigurarBotones();
        GenerarPregunta();
    }

    public void Terminar()
    {
        panelMinijuego.SetActive(false);
        CancelInvoke(); 
        if (domoVisual != null) domoVisual.SetModoLavaLamp();
    }

    void ConfigurarBotones()
    {
        for (int i = 0; i < botonesFormas.Length; i++)
        {
            int indice = i;
            botonesFormas[i].onClick.RemoveAllListeners();
            botonesFormas[i].onClick.AddListener(() => SeleccionarForma((FormaSenal)indice));
        }

        for (int i = 0; i < botonesColores.Length; i++)
        {
            int indice = i;
            botonesColores[i].onClick.RemoveAllListeners();
            botonesColores[i].onClick.AddListener(() => SeleccionarColor((ColorSenal)indice));
        }
    }

    void GenerarPregunta()
    {
        if (preguntasActual >= preguntasEnMinijuego)
        {
            Terminar(); 
            FindObjectOfType<GameManager>().GenerarSiguienteActividad();
            return;
        }

        senalActual = allSignals[Random.Range(0, allSignals.Count)];
        formaSeleccionada = (FormaSenal)(-1);
        colorSeleccionado = (ColorSenal)(-1);
        esperandoForma = true;
        esperandoRespuesta = false;

        descripcionDisplay.text = senalActual.description;
        indicacionesDisplay.text = "Selecciona la FORMA";
        
        // ✅ RESETEAR LAS IMÁGENES A SU ESTADO ORIGINAL
        if (imagenFormaSeleccionada != null)
        {
            imagenFormaSeleccionada.sprite = null;
            imagenFormaSeleccionada.color = Color.white; // Quita el tinte del color anterior
        }

        if (imagenCartelReferencia != null)
        {
            imagenCartelReferencia.sprite = null;
            // Opcional: imagenCartelReferencia.enabled = false; (si quieres ocultarla completamente)
        }

    }

    void SeleccionarForma(FormaSenal forma)
    {
        if (esperandoRespuesta) return;

        formaSeleccionada = forma;
        esperandoForma = false;
        indicacionesDisplay.text = "Selecciona el COLOR";

        // ✅ CORRECCIÓN ERROR CS0019: Convertir explícitamente a int antes de comparar
        int indiceForma = (int)formaSeleccionada;

        if (indiceForma >= 0 && indiceForma < imagenesFormas.Length)
        {
            imagenFormaSeleccionada.sprite = imagenesFormas[indiceForma].sprite;
            imagenFormaSeleccionada.color = Color.white; 
        }
    }

    void SeleccionarColor(ColorSenal color)
    {
        colorSeleccionado = color;
        esperandoRespuesta = true;

        Color colorAplicar = ObtenerColorRGB(color);
        imagenFormaSeleccionada.color = colorAplicar;

        bool esCorrecta = VerificarRespuesta();

        if (esCorrecta)
        {
            audioSource.PlayOneShot(sonidoCorrecto);
            FindObjectOfType<GameManager>().RegistrarAcierto();
            if (domoVisual != null) domoVisual.NotificarCorrecto();
        }
        else
        {
            audioSource.PlayOneShot(sonidoIncorrecto);
            if (domoVisual != null) domoVisual.NotificarIncorrecto();

            // 🔧 NUEVO: Registrar error
            ErrorData error = new ErrorData
            {
                nombreSenal = senalActual.signalName,
                descripcion = senalActual.description,
                imagen = senalActual.icon,
                tipoActividad = "Forma-Color",
                respuestaUsuario = $"{formaSeleccionada} + {colorSeleccionado}"
            };
            FindObjectOfType<GameManager>().RegistrarError(error);
        }

        imagenCartelReferencia.sprite = senalActual.icon;

        preguntasActual++;
        
        // 🔧 NUEVO: Registra esta pregunta como actividad
        FindObjectOfType<GameManager>().RegistrarActividad();
        
        Invoke("GenerarPregunta", 1.5f);
    }

    Color ObtenerColorRGB(ColorSenal color)
    {
        return color switch
        {
            ColorSenal.Amarillo => colorAmarillo,
            ColorSenal.Rojo => colorRojo,
            ColorSenal.Azul => colorAzul,
            _ => Color.white
        };
    }

    bool VerificarRespuesta()
    {
        foreach (var combo in combinacionesCorrectas)
        {
            if (combo.forma == formaSeleccionada && combo.color == colorSeleccionado)
            {
                return combo.grupoCorreto == senalActual.group;
            }
        }

        return false;
    }

}
