using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum QuestionType
{
    ImagenAOpciones,
    DescripcionAImagenes
}

public class QuizManager : MonoBehaviour, IMiniGame
{
    [Header("Datos")]
    public List<SignalData> allSignals;
    public int optionCount = 4;

    [Header("Panel: Imagen -> Opciones")]
    public GameObject panelImagenAOpciones;
    public Image signalImageDisplay;
    public Button[] optionButtons;
    public TMP_Text[] optionLabels;

    [Header("Panel: Descripcion -> Imagenes")]
    public GameObject panelDescripcionAImagenes;
    public TMP_Text descriptionDisplay;
    public Button[] imageOptionButtons;
    public Image[] imageOptionDisplays;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoCorrecto;
    public AudioClip sonidoIncorrecto;

    [Header("Domo")]
    public DomoVisualFeedback domoVisual;

    private SignalData currentCorrect;
    private List<QuestionType> bagDeTipos = new List<QuestionType>();

    // Interfaz IMiniGame
    public GameObject GetPanel() => panelImagenAOpciones;

    public void Iniciar()
    {
        // ✅ Asegúrate de que los paneles estén desactivados al iniciar
        panelImagenAOpciones.SetActive(false);
        panelDescripcionAImagenes.SetActive(false);
        
        GenerarPregunta();
    }

    QuestionType SacarSiguienteTipo()
    {
        if (bagDeTipos.Count == 0)
        {
            bagDeTipos.Add(QuestionType.ImagenAOpciones);
            bagDeTipos.Add(QuestionType.DescripcionAImagenes);
            bagDeTipos = bagDeTipos.OrderBy(_ => Random.value).ToList();
        }

        QuestionType tipo = bagDeTipos[0];
        bagDeTipos.RemoveAt(0);
        return tipo;
    }

    public void GenerarPregunta()
    {
        // 🔧 NUEVO: Sin límite de preguntas aquí
        // El GameManager es quien controla cuándo cambiar de actividad
        
        QuestionType tipo = SacarSiguienteTipo();
        currentCorrect = allSignals[Random.Range(0, allSignals.Count)];
        List<SignalData> opciones = GenerarOpciones(currentCorrect);
    
        if (tipo == QuestionType.ImagenAOpciones)
            MostrarImagenAOpciones(opciones);
        else
            MostrarDescripcionAImagenes(opciones);
    }

    List<SignalData> GenerarOpciones(SignalData correcta)
    {
        var distractores = allSignals
            .Where(s => s != correcta)
            .OrderBy(_ => Random.value)
            .Take(optionCount - 1)
            .ToList();

        var opciones = new List<SignalData> { correcta };
        opciones.AddRange(distractores);

        return opciones.OrderBy(_ => Random.value).ToList();
    }

    void MostrarImagenAOpciones(List<SignalData> opciones)
    {
        panelImagenAOpciones.SetActive(true);
        panelDescripcionAImagenes.SetActive(false);

        signalImageDisplay.sprite = currentCorrect.icon;
        signalImageDisplay.transform.localScale = Vector3.one * currentCorrect.uiScale;

        for (int i = 0; i < optionButtons.Length; i++)
        {
            SignalData opcion = opciones[i];
            optionLabels[i].text = opcion.signalName;

            optionButtons[i].onClick.RemoveAllListeners();
            optionButtons[i].onClick.AddListener(() => Responder(opcion));
        }
    }

    void MostrarDescripcionAImagenes(List<SignalData> opciones)
    {
        panelImagenAOpciones.SetActive(false);
        panelDescripcionAImagenes.SetActive(true);

        descriptionDisplay.text = currentCorrect.description;

        for (int i = 0; i < imageOptionButtons.Length; i++)
        {
            SignalData opcion = opciones[i];
            imageOptionDisplays[i].sprite = opcion.icon;
            imageOptionDisplays[i].transform.localScale = Vector3.one * opcion.uiScale;

            imageOptionButtons[i].onClick.RemoveAllListeners();
            imageOptionButtons[i].onClick.AddListener(() => Responder(opcion));
        }
    }

    public void Responder(SignalData seleccionada)
    {
        if (seleccionada == currentCorrect)
        {
            Debug.Log("¡Correcto!");
            audioSource.PlayOneShot(sonidoCorrecto);
            // Registrar acierto
            GameManager gm = FindObjectOfType<GameManager>();
            if (gm != null) gm.RegistrarAcierto();
        }
        else
        {
            Debug.Log("Incorrecto");
            audioSource.PlayOneShot(sonidoIncorrecto);
            // Registrar error si es necesario
        }
    
        // 🔧 IMPORTANTE: Cambiar a siguiente actividad después de CADA pregunta
        GameManager gameManager = FindObjectOfType<GameManager>();
        if (gameManager != null)
        {
            gameManager.RegistrarActividad();
            gameManager.GenerarSiguienteActividad();
        }
    }
 

    public void Terminar()
    {
        // ✅ Desactiva AMBOS paneles
        panelImagenAOpciones.SetActive(false);
        panelDescripcionAImagenes.SetActive(false);
        if (domoVisual != null) domoVisual.SetModoLavaLamp();
    }
}