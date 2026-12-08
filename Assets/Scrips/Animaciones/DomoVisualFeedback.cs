using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DomoVisualFeedback : MonoBehaviour
{
    public enum ModoDomo
    {
        Grupo,
        LavaLamp
    }

    [Header("Domo")]
    public Image domoImage;
    public Renderer domoRenderer;

    [Header("Colores del domo")]
    public Color colorInformativa = new Color(0f, 0.5f, 1f, 0.35f);
    public Color colorRestrictiva = new Color(1f, 0f, 0f, 0.35f);
    public Color colorPreventiva = new Color(1f, 1f, 0f, 0.35f);
    public Color colorLavaLamp = new Color(0.5f, 0.2f, 0.8f, 0.35f);

    [Header("Figuras flotantes 3D (grupos)")]
    public List<Transform> gruposFiguras = new List<Transform>(); // Asigna los padres de cada figura compuesta
    public Color colorOriginalFiguras = new Color(0.2f, 0.6f, 1f, 1f);
    public Color colorCorrecto = Color.green;
    public Color colorIncorrecto = Color.red;
    public float tiempoRecuperacion = 1.5f;
    public AnimationCurve curvaTransicion = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Animación de flotación")]
    public bool flotar = true;
    public float amplitudFlotacion = 0.5f;
    public float velocidadFlotacion = 1f;
    public Vector3 velocidadRotacion = new Vector3(15f, 30f, 10f);

    [Header("Transición de color del domo")]
    [Tooltip("Duración en segundos de la transición de color del domo.")]
    public float duracionTransicionDomo = 0.5f;
    [Tooltip("Curva de suavizado para la transición de color del domo.")]
    public AnimationCurve curvaTransicionDomo = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private ModoDomo modoActual = ModoDomo.LavaLamp;
    private Color colorDomoActual;
    private Color colorDomoOrigen; // color desde el que parte la transición
    private Color colorDomoDestino; // color al que llega la transición
    private Coroutine rutinaTransicionDomo = null;
    private List<Vector3> posicionesBaseGrupos = new List<Vector3>();
    private List<List<Renderer>> renderersPorGrupo = new List<List<Renderer>>();
    private List<List<Material>> materialesPorGrupo = new List<List<Material>>();
    private List<List<Color>> coloresOriginalesPorGrupo = new List<List<Color>>();
    private Coroutine rutinaRecuperacionFiguras = null;

    void Awake()
    {
        posicionesBaseGrupos.Clear();
        renderersPorGrupo.Clear();
        materialesPorGrupo.Clear();
        coloresOriginalesPorGrupo.Clear();

        foreach (Transform grupo in gruposFiguras)
        {
            if (grupo == null) continue;

            // Guarda posición base del grupo
            posicionesBaseGrupos.Add(grupo.localPosition);

            // Obtén todos los Renderers hijos (incluido el propio grupo si tiene)
            Renderer[] renderers = grupo.GetComponentsInChildren<Renderer>();
            List<Renderer> listaRenderers = new List<Renderer>(renderers);
            renderersPorGrupo.Add(listaRenderers);

            // Copia materiales y colores originales
            List<Material> mats = new List<Material>();
            List<Color> coloresOrig = new List<Color>();
            foreach (Renderer r in listaRenderers)
            {
                if (r != null)
                {
                    Material matCopia = new Material(r.material);
                    r.material = matCopia;
                    mats.Add(matCopia);
                    coloresOrig.Add(matCopia.color); // o GetColor("_Color")
                }
                else
                {
                    mats.Add(null);
                    coloresOrig.Add(Color.white);
                }
            }
            materialesPorGrupo.Add(mats);
            coloresOriginalesPorGrupo.Add(coloresOrig);
        }
    }

    void Update()
    {
        if (!flotar) return;

        for (int i = 0; i < gruposFiguras.Count; i++)
        {
            Transform grupo = gruposFiguras[i];
            if (grupo == null) continue;

            Vector3 basePos = posicionesBaseGrupos[i];
            float offsetY = Mathf.Sin(Time.time * velocidadFlotacion + i) * amplitudFlotacion;
            grupo.localPosition = basePos + new Vector3(0, offsetY, 0);

            grupo.Rotate(velocidadRotacion * Time.deltaTime, Space.Self);
        }
    }

    public void SetGrupo(SignalGroup grupo)
    {
        modoActual = ModoDomo.Grupo;
        switch (grupo)
        {
            case SignalGroup.Informativa:
                colorDomoActual = colorInformativa;
                break;
            case SignalGroup.Restrictiva:
                colorDomoActual = colorRestrictiva;
                break;
            case SignalGroup.Preventiva:
                colorDomoActual = colorPreventiva;
                break;
            default:
                colorDomoActual = colorLavaLamp;
                break;
        }
        AplicarColorDomo(colorDomoActual);
    }

    public void SetModoLavaLamp()
    {
        modoActual = ModoDomo.LavaLamp;
        colorDomoActual = colorLavaLamp;
        AplicarColorDomo(colorDomoActual);
    }

    void AplicarColorDomo(Color color)
    {
        // Detiene cualquier transición previa
        if (rutinaTransicionDomo != null)
            StopCoroutine(rutinaTransicionDomo);

        // Guarda el color actual como origen de la transición
        colorDomoOrigen = ObtenerColorDomoActual();
        colorDomoDestino = color;
        colorDomoActual = color;

        rutinaTransicionDomo = StartCoroutine(TransicionarColorDomo());
    }

    /// <summary>Devuelve el color actual del domo (Image o Renderer).</summary>
    Color ObtenerColorDomoActual()
    {
        if (domoImage != null)
            return domoImage.color;
        if (domoRenderer != null && domoRenderer.material != null)
            return domoRenderer.material.color;
        return Color.white;
    }

    /// <summary>Transición suave del color del domo desde colorDomoOrigen hasta colorDomoDestino.</summary>
    IEnumerator TransicionarColorDomo()
    {
        float t = 0f;
        while (t < duracionTransicionDomo)
        {
            t += Time.deltaTime;
            float normalizado = curvaTransicionDomo.Evaluate(Mathf.Clamp01(t / duracionTransicionDomo));
            Color c = Color.Lerp(colorDomoOrigen, colorDomoDestino, normalizado);

            if (domoImage != null)
                domoImage.color = c;
            if (domoRenderer != null && domoRenderer.material != null)
                domoRenderer.material.color = c;

            yield return null;
        }

        // Asigna el color final exacto
        if (domoImage != null)
            domoImage.color = colorDomoDestino;
        if (domoRenderer != null && domoRenderer.material != null)
            domoRenderer.material.color = colorDomoDestino;

        rutinaTransicionDomo = null;
    }

    public void NotificarCorrecto()
    {
        PintarFiguras(colorCorrecto);
    }

    public void NotificarIncorrecto()
    {
        PintarFiguras(colorIncorrecto);
    }

    void PintarFiguras(Color colorFeedback)
    {
        if (rutinaRecuperacionFiguras != null)
            StopCoroutine(rutinaRecuperacionFiguras);

        // Aplica el color a todos los materiales de todos los grupos
        foreach (var listaMats in materialesPorGrupo)
        {
            foreach (var mat in listaMats)
            {
                if (mat != null) mat.color = colorFeedback;
            }
        }

        rutinaRecuperacionFiguras = StartCoroutine(RecuperarColorFiguras());
    }

    IEnumerator RecuperarColorFiguras()
    {
        yield return new WaitForSeconds(tiempoRecuperacion);

        // Guarda los colores actuales de todos los materiales
        List<List<Color>> coloresActuales = new List<List<Color>>();
        foreach (var listaMats in materialesPorGrupo)
        {
            List<Color> actuales = new List<Color>();
            foreach (var mat in listaMats)
            {
                actuales.Add(mat != null ? mat.color : Color.white);
            }
            coloresActuales.Add(actuales);
        }

        float duracionTransicion = 0.5f;
        float t = 0f;
        while (t < duracionTransicion)
        {
            t += Time.deltaTime;
            float normalizado = curvaTransicion.Evaluate(t / duracionTransicion);

            for (int g = 0; g < materialesPorGrupo.Count; g++)
            {
                var listaMats = materialesPorGrupo[g];
                var origs = coloresOriginalesPorGrupo[g];
                var actuales = coloresActuales[g];
                for (int i = 0; i < listaMats.Count; i++)
                {
                    if (listaMats[i] != null)
                    {
                        listaMats[i].color = Color.Lerp(actuales[i], origs[i], normalizado);
                    }
                }
            }
            yield return null;
        }

        // Asigna los colores originales exactos
        for (int g = 0; g < materialesPorGrupo.Count; g++)
        {
            var listaMats = materialesPorGrupo[g];
            var origs = coloresOriginalesPorGrupo[g];
            for (int i = 0; i < listaMats.Count; i++)
            {
                if (listaMats[i] != null)
                    listaMats[i].color = origs[i];
            }
        }

        rutinaRecuperacionFiguras = null;
    }
}