using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class PanelResultados : MonoBehaviour
{
    [Header("Paneles")]
    public GameObject panelResultados;
    public GameObject panelInicio;

    [Header("Animación de entrada")]
    [Tooltip("CanvasGroup del panel de resultados para hacer fade-in. Si no se asigna, se intenta obtener automáticamente.")]
    public CanvasGroup canvasGroupResultados;
    [Tooltip("Duración del fade-in del panel de resultados (segundos).")]
    public float duracionFadeIn = 0.5f;
    [Tooltip("Curva de suavizado del fade-in.")]
    public AnimationCurve curvaFade = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Resumen")]
    public TMP_Text textAciertos;
    public TMP_Text textTiempo;

    [Header("Errores - Paginacion (sin ScrollRect)")]
    public Image imagenSenal;
    public TMP_Text nombreSenal;
    public TMP_Text descripcion;
    public TMP_Text tipoActividad;
    public TMP_Text respuestaUsuario;
    public TMP_Text textoContador; // "Error 2 de 5"
    public Button btnSiguiente;
    public Button btnAnterior;
    public GameObject contenedorError; // Contiene imagen/textos del error actual
    public GameObject contenedorSinErrores; // Mensaje "Sin errores"

    [Header("Navegacion")]
    public Button btnVolverMenu;

    private List<ErrorData> erroresActuales;
    private int indiceActual = 0;

    void Start()
    {
        btnVolverMenu.onClick.AddListener(VolverMenu);
        btnSiguiente.onClick.AddListener(SiguienteError);
        btnAnterior.onClick.AddListener(AnteriorError);

        if (canvasGroupResultados == null && panelResultados != null)
            canvasGroupResultados = panelResultados.GetComponent<CanvasGroup>();

        panelResultados.SetActive(false);
    }

    public void MostrarResultados(int aciertos, float tiempo, List<ErrorData> errores)
    {
        panelResultados.SetActive(true);
        textAciertos.text = $"Aciertos: {aciertos}";

        int minutos = (int)(tiempo / 60f);
        int segundos = (int)(tiempo % 60f);
        textTiempo.text = $"Tiempo: {minutos:00}:{segundos:00}";

        erroresActuales = errores;
        indiceActual = 0;

        // Fade-in del panel de resultados
        StartCoroutine(FadeInResultados());

        // Esperar un frame para salir de cualquier bucle de rebuild
        StartCoroutine(MostrarPrimerErrorCoroutine());
    }

    /// <summary>Fade-in del CanvasGroup de resultados (alpha 0 → 1).</summary>
    IEnumerator FadeInResultados()
    {
        if (canvasGroupResultados == null) yield break;

        canvasGroupResultados.alpha = 0f;
        float t = 0f;
        while (t < duracionFadeIn)
        {
            t += Time.unscaledDeltaTime;
            float n = curvaFade.Evaluate(Mathf.Clamp01(t / duracionFadeIn));
            canvasGroupResultados.alpha = Mathf.Lerp(0f, 1f, n);
            yield return null;
        }
        canvasGroupResultados.alpha = 1f;
    }

    IEnumerator MostrarPrimerErrorCoroutine()
    {
        yield return null;
        MostrarErrorActual();
    }

    void MostrarErrorActual()
    {
        if (erroresActuales == null || erroresActuales.Count == 0)
        {
            contenedorError.SetActive(false);
            contenedorSinErrores.SetActive(true);
            btnSiguiente.gameObject.SetActive(false);
            btnAnterior.gameObject.SetActive(false);
            textoContador.gameObject.SetActive(false);
            return;
        }

        contenedorError.SetActive(true);
        contenedorSinErrores.SetActive(false);
        textoContador.gameObject.SetActive(true);

        ErrorData error = erroresActuales[indiceActual];

        // Asignar datos con validacion NaN/Infinity
        if (imagenSenal != null)
        {
            imagenSenal.sprite = error.imagen;
            // Forzar dimensiones validas para evitar NaN en CanvasRenderer
            RectTransform rt = imagenSenal.rectTransform;
            if (float.IsNaN(rt.sizeDelta.x) || float.IsInfinity(rt.sizeDelta.x) ||
                float.IsNaN(rt.sizeDelta.y) || float.IsInfinity(rt.sizeDelta.y))
            {
                rt.sizeDelta = new Vector2(200f, 200f);
            }
        }

        if (nombreSenal != null)
            nombreSenal.text = $"<b>{error.nombreSenal}</b>";

        if (descripcion != null)
            descripcion.text = error.descripcion;

        if (tipoActividad != null)
            tipoActividad.text = $"[{error.tipoActividad}]";

        if (respuestaUsuario != null)
            respuestaUsuario.text = string.IsNullOrEmpty(error.respuestaUsuario)
                ? "Tu respuesta: -"
                : $"Tu respuesta: {error.respuestaUsuario}";

        textoContador.text = $"Error {indiceActual + 1} de {erroresActuales.Count}";

        // Actualizar botones
        btnAnterior.gameObject.SetActive(indiceActual > 0);
        btnSiguiente.gameObject.SetActive(indiceActual < erroresActuales.Count - 1);
    }

    void SiguienteError()
    {
        if (erroresActuales == null || indiceActual >= erroresActuales.Count - 1)
            return;
        indiceActual++;
        MostrarErrorActual();
    }

    void AnteriorError()
    {
        if (erroresActuales == null || indiceActual <= 0)
            return;
        indiceActual--;
        MostrarErrorActual();
    }

    void VolverMenu()
    {
        // Asegurar que el alpha quede en 1 antes de ocultar (por si la corrutina aún corría)
        if (canvasGroupResultados != null) canvasGroupResultados.alpha = 1f;
        panelResultados.SetActive(false);
        panelInicio.SetActive(true);
    }
}