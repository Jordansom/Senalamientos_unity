using System.Collections;
using UnityEngine;
 
/// <summary>
/// Panel de presentación que muestra el logo de la empresa al iniciar el juego.
/// Hace un fade-in, mantiene el logo visible un momento, y luego fade-out
/// antes de ceder el control al GameManager para arrancar la primera actividad.
/// </summary>
public class PanelLogo : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("CanvasGroup del panel del logo para hacer fade.")]
    public CanvasGroup canvasGroup;
    [Tooltip("GameObject raíz del panel del logo.")]
    public GameObject panelLogo;
 
    [Header("Tiempos de animación (segundos)")]
    [Tooltip("Duración del fade-in del logo.")]
    public float duracionFadeIn = 0.6f;
    [Tooltip("Tiempo que el logo permanece visible al 100%.")]
    public float duracionVisible = 1.2f;
    [Tooltip("Duración del fade-out del logo.")]
    public float duracionFadeOut = 0.6f;
 
    [Header("Curva de suavizado")]
    public AnimationCurve curvaFade = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
 
    /// <summary>True mientras la animación del logo está en curso.</summary>
    public bool Animando { get; private set; } = false;
 
    /// <summary>
    /// Inicia la secuencia de presentación del logo.
    /// Llama a onComplete al terminar el fade-out.
    /// </summary>
    public void MostrarLogo(System.Action onComplete)
    {
        if (panelLogo == null) panelLogo = gameObject;
        if (canvasGroup == null) canvasGroup = panelLogo.GetComponent<CanvasGroup>();
 
        if (canvasGroup == null)
        {
            Debug.LogWarning("PanelLogo: sin CanvasGroup, se omite la animación.");
            onComplete?.Invoke();
            return;
        }
 
        // Activa el objeto del script (corre la corrutina) y el panel visual
        gameObject.SetActive(true);
        panelLogo.SetActive(true);
 
        if (!gameObject.activeInHierarchy)
        {
            for (Transform p = transform.parent; p != null; p = p.parent)
                if (!p.gameObject.activeSelf)
                    Debug.LogWarning("PanelLogo: el padre '" + p.name + "' está desactivado.", p);
 
            onComplete?.Invoke(); // el juego continúa sin logo
            return;
        }
 
        StopAllCoroutines(); // evita dos animaciones a la vez
        StartCoroutine(AnimarLogo(onComplete));
    }
 
    IEnumerator AnimarLogo(System.Action onComplete)
    {
        Animando = true;
 
        // Asegura que el panel esté al frente dentro de su Canvas
        panelLogo.transform.SetAsLastSibling();
 
        // --- Fade-in (0 -> 1) ---
        canvasGroup.alpha = 0f;
        yield return Fade(0f, 1f, duracionFadeIn);
 
        // --- Mantener visible ---
        yield return new WaitForSecondsRealtime(duracionVisible);
 
        // --- Fade-out (1 -> 0) ---
        yield return Fade(1f, 0f, duracionFadeOut);
 
        // Restaura alpha por si se reutiliza y oculta el panel
        Animando = false;
        panelLogo.SetActive(false);
        canvasGroup.alpha = 1f;
 
        onComplete?.Invoke();
    }
 
    IEnumerator Fade(float from, float to, float duracion)
    {
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float n = curvaFade.Evaluate(Mathf.Clamp01(t / duracion));
            canvasGroup.alpha = Mathf.Lerp(from, to, n);
            yield return null;
        }
        canvasGroup.alpha = to;
    }
}