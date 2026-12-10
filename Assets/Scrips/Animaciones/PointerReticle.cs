using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// Apuntador de la mano (Near-Far Interactor): cuando termina sobre algo que SÍ se puede seleccionar
/// (un botón, toggle o slider de UI, o un objeto 3D interactuable) dibuja una bolita con anillo en el punto exacto
/// y el rayo cambia de color. Normal = blanco, sobre una opción = verde, al presionar = amarillo.
/// Va en el mismo objeto que el NearFarInteractor (se agrega con Tools → Apuntador → Agregar bolita a las manos).
/// </summary>
[DisallowMultipleComponent]
public class PointerReticle : MonoBehaviour
{
    [Header("Bolita")]
    [Tooltip("Vacío = se genera un anillo con punto central")]
    public Sprite sprite;
    [Tooltip("Tamaño (m) a 1 metro de distancia; crece con la distancia para verse igual de grande")]
    public float sizeAtOneMeter = 0.035f;
    public float minSize = 0.012f;
    public float maxSize = 0.12f;
    [Tooltip("Qué tanto se despega de la superficie hacia ti (m), para que no se corte con el panel")]
    public float surfaceOffset = 0.004f;
    [Tooltip("También se muestra sobre objetos 3D que se pueden agarrar o tocar a distancia")]
    public bool include3DTargets = true;

    [Header("Colores")]
    public Color idleColor = new Color(1f, 1f, 1f, 0.9f);
    public Color hoverColor = new Color(0.25f, 0.95f, 0.55f, 1f);
    public Color pressColor = new Color(1f, 0.8f, 0.15f, 1f);
    [Tooltip("Cambia también el color del rayo (usa los estados de Curve Visual Controller)")]
    public bool tintLine = true;

    NearFarInteractor _nf;
    ICurveInteractionDataProvider _curve;
    CurveVisualController _visual;

    SpriteRenderer _sr;
    Transform _rt;
    float _k;                 // 0 = oculta, 1 = visible
    Vector3 _pos;
    Color _color;

    Gradient _gIdle, _gHover, _gPress;
    static Sprite s_ring;

    void Awake()
    {
        _nf = GetComponent<NearFarInteractor>();
        if (_nf == null) _nf = GetComponentInParent<NearFarInteractor>();
        _curve = _nf;
        if (_nf == null)
        {
            Debug.LogWarning($"[PointerReticle] '{name}' no tiene NearFarInteractor.", this);
            enabled = false;
            return;
        }

        _visual = GetComponent<CurveVisualController>();
        if (_visual == null) _visual = GetComponentInChildren<CurveVisualController>(true);
        if (_visual == null) _visual = GetComponentInParent<CurveVisualController>();

        var go = new GameObject("PointerReticle_" + name);
        _rt = go.transform;
        _sr = go.AddComponent<SpriteRenderer>();
        _sr.sprite = sprite != null ? sprite : Ring();
        _sr.sortingOrder = 100;
        go.SetActive(false);
        _color = hoverColor;

        _gIdle = MakeGradient(idleColor);
        _gHover = MakeGradient(hoverColor);
        _gPress = MakeGradient(pressColor);
        SetupLine();
    }

    void OnDisable()
    {
        _k = 0f;
        if (_rt != null) _rt.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (_rt != null) Destroy(_rt.gameObject);
    }

    // ---------- Color del rayo ----------

    void SetupLine()
    {
        if (!tintLine || _visual == null) return;

        _visual.customizeLinePropertiesForState = true;
        _visual.noValidHitProperties ??= new LineProperties();
        _visual.uiHitProperties ??= new LineProperties();
        _visual.uiPressHitProperties ??= new LineProperties();
        _visual.hoverHitProperties ??= new LineProperties();
        _visual.selectHitProperties ??= new LineProperties();

        Paint(_visual.noValidHitProperties, _gIdle);
        Paint(_visual.uiHitProperties, _gIdle);
        Paint(_visual.uiPressHitProperties, _gIdle);
        Paint(_visual.hoverHitProperties, include3DTargets ? _gHover : _gIdle);
        Paint(_visual.selectHitProperties, _gPress);
    }

    static void Paint(LineProperties p, Gradient g)
    {
        p.adjustGradient = true;
        p.gradient = g;
    }

    static Gradient MakeGradient(Color c)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(c.a * 0.15f, 0f), new GradientAlphaKey(c.a, 0.25f), new GradientAlphaKey(c.a, 1f) });
        return g;
    }

    // ---------- Bolita ----------

    void LateUpdate()
    {
        var cam = Camera.main;
        bool selectable = false, pressed = false;
        Vector3 pt = default;

        if (cam != null && _curve.isActive)
        {
            var type = _curve.TryGetCurveEndPoint(out pt, false, false);
            if (type == EndPointType.UI) selectable = UISelectable();
            else if (type == EndPointType.ValidCastHit) selectable = include3DTargets;
            pressed = selectable && _curve.hasValidSelect;
        }

        // El rayo sobre UI cambia de color solo si lo de abajo se puede seleccionar
        if (tintLine && _visual != null && _visual.uiHitProperties != null && _visual.uiPressHitProperties != null)
        {
            _visual.uiHitProperties.gradient = selectable ? _gHover : _gIdle;
            _visual.uiPressHitProperties.gradient = selectable ? _gPress : _gIdle;
        }

        float dt = Time.unscaledDeltaTime;
        float prevK = _k;
        _k = Mathf.MoveTowards(_k, selectable ? 1f : 0f, dt * 10f);

        if (_k <= 0f)
        {
            if (_rt.gameObject.activeSelf) _rt.gameObject.SetActive(false);
            return;
        }

        if (selectable)
        {
            Vector3 target = pt + (cam.transform.position - pt).normalized * surfaceOffset;
            _pos = prevK <= 0f ? target : Vector3.Lerp(_pos, target, 1f - Mathf.Exp(-25f * dt));
        }
        if (!_rt.gameObject.activeSelf) _rt.gameObject.SetActive(true);

        float dist = Vector3.Distance(cam.transform.position, _pos);
        float size = Mathf.Clamp(sizeAtOneMeter * dist, minSize, maxSize) * (0.6f + 0.4f * _k) * (pressed ? 0.85f : 1f);

        _color = Color.Lerp(_color, pressed ? pressColor : hoverColor, 1f - Mathf.Exp(-20f * dt));
        var c = _color;
        c.a *= _k;
        _sr.color = c;

        _rt.SetPositionAndRotation(_pos, Quaternion.LookRotation(_pos - cam.transform.position, Vector3.up));
        _rt.localScale = Vector3.one * size;
    }

    // ¿Lo que está apuntando el rayo en la UI es un botón/toggle/slider activo?
    bool UISelectable()
    {
        if (_nf is IUIInteractor ui && ui.TryGetUIModel(out var model))
        {
            var go = model.currentRaycast.gameObject;
            if (go == null) return false;
            var sel = go.GetComponentInParent<Selectable>();
            return sel != null && sel.IsActive() && sel.IsInteractable();
        }
        return false;
    }

    // Anillo + punto central, generado por código (no necesita ninguna imagen)
    static Sprite Ring()
    {
        if (s_ring != null) return s_ring;

        const int N = 128;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[N * N];
        float c = (N - 1) * 0.5f, half = N * 0.5f, aa = 2f / half;

        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / half;
                float ring = Mathf.SmoothStep(0f, 1f, (d - (0.70f - aa)) / aa) * (1f - Mathf.SmoothStep(0f, 1f, (d - (0.98f - aa)) / aa));
                float dot = 1f - Mathf.SmoothStep(0f, 1f, (d - (0.26f - aa)) / aa);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(Mathf.Max(ring, dot)) * 255f));
            }

        tex.SetPixels32(px);
        tex.Apply(false, true);
        s_ring = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        s_ring.name = "PointerReticleRing";
        return s_ring;
    }
}
