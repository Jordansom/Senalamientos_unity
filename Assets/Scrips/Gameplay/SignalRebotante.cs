using UnityEngine;
 
public class SignalRebotante : MonoBehaviour
{
    public SignalData signalData;
    public Vector2 velocidad;
    public float velocidadRebote = 5f;

    private RectTransform rectTransform;
    private Canvas canvas;
    private Rect areaJuego;
    private bool areaValida = false; // 🔧 NUEVO: evita usar un área inválida

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();

        // Velocidad inicial aleatoria (garantiza que no sea cero para evitar
        // señales estáticas que no aportan al minijuego)
        velocidad = new Vector2(
            Random.Range(-velocidadRebote, velocidadRebote),
            Random.Range(-velocidadRebote, velocidadRebote)
        );

        // 🔧 NUEVO: Forzar el cálculo del layout antes de medir el área del padre.
        // Esto evita que parentRect.rect devuelva 0x0 (o NaN) en el primer frame,
        // que era la causa del assertion "IsFinite(distanceForSort)".
        Canvas.ForceUpdateCanvases();
        CalcularAreaJuego();
    }

    void CalcularAreaJuego()
    {
        RectTransform parentRect = transform.parent as RectTransform;
        if (parentRect == null)
        {
            Debug.LogWarning("[SignalRebotante] El padre no es un RectTransform. Se usará un área por defecto.");
            areaJuego = new Rect(-100, -100, 200, 200);
            areaValida = true;
            return;
        }

        Rect rect = parentRect.rect;

        // 🔧 NUEVO: Validar que el rect del padre sea finito y tenga tamaño positivo.
        // Si no, marcamos el área como inválida y reintentamos en el siguiente frame.
        if (!IsRectValid(rect))
        {
            areaValida = false;
            return;
        }

        areaJuego = rect;
        areaValida = true;
    }

    // 🔧 NUEVO: Comprueba que un Rect no contenga NaN/Infinity y tenga tamaño > 0
    static bool IsRectValid(Rect r)
    {
        return float.IsFinite(r.xMin) && float.IsFinite(r.yMin) &&
               float.IsFinite(r.xMax) && float.IsFinite(r.yMax) &&
               r.width > 0f && r.height > 0f;
    }

    void Update()
    {
        // 🔧 NUEVO: Si el área no era válida al iniciar, recalcular ahora
        // (el layout del padre ya debería estar resuelto).
        if (!areaValida)
        {
            CalcularAreaJuego();
            if (!areaValida) return; // Aún no se puede, esperar al siguiente frame
        }

        // Mueve la señal
        rectTransform.anchoredPosition += velocidad;

        // Rebota en los bordes
        Vector2 pos = rectTransform.anchoredPosition;
        float ancho = rectTransform.sizeDelta.x / 2;
        float alto = rectTransform.sizeDelta.y / 2;

        // 🔧 NUEVO: Asegurar que ancho/alto sean finitos (sizeDelta puede ser NaN
        // si el prefab no tiene RectTransform bien configurado).
        if (!float.IsFinite(ancho)) ancho = 0f;
        if (!float.IsFinite(alto)) alto = 0f;

        if (pos.x - ancho < areaJuego.xMin || pos.x + ancho > areaJuego.xMax)
            velocidad.x *= -1;

        if (pos.y - alto < areaJuego.yMin || pos.y + alto > areaJuego.yMax)
            velocidad.y *= -1;

        // 🔧 NUEVO: Calcular límites de clamp garantizando min <= max.
        // Si el área es más pequeña que la señal, centramos en lugar de clampear.
        float minX = areaJuego.xMin + ancho;
        float maxX = areaJuego.xMax - ancho;
        float minY = areaJuego.yMin + alto;
        float maxY = areaJuego.yMax - alto;

        if (minX > maxX) { float cx = (areaJuego.xMin + areaJuego.xMax) * 0.5f; minX = maxX = cx; }
        if (minY > maxY) { float cy = (areaJuego.yMin + areaJuego.yMax) * 0.5f; minY = maxY = cy; }

        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);

        // 🔧 NUEVO: Última red de seguridad: si algo sigue siendo NaN/Infinity,
        // resetear a una posición válida para no propagar el error al Canvas.
        if (!float.IsFinite(pos.x) || !float.IsFinite(pos.y))
            pos = Vector2.zero;

        rectTransform.anchoredPosition = pos;
    }
}
    
