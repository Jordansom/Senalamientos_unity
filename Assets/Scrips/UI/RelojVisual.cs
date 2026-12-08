using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Reloj visual: un aro (Image con Fill Method = Radial 360) que se llena o vacía
/// según el tiempo. El contorno morado es estático (otro Image de fondo).
/// Asigna este script al GameObject del aro de relleno (azul cian).
/// </summary>
public class RelojVisual : MonoBehaviour
{
    [Header("Aro de relleno (azul cian)")]
    [Tooltip("Image con Fill Method = Radial 360. Su fillAmount se ajusta según el tiempo.")]
    public Image aroRelleno;

    [Header("Origen del tiempo")]
    [Tooltip("Si se asigna, el tiempo total se toma automáticamente del GameManager (tiempoContrarreloj) al iniciar, evitando configurar el tiempo dos veces.")]
    public GameManager gameManager;

    [Header("Configuración")]
    [Tooltip("Tiempo total de la cuenta regresiva (segundos). Se ignora si se asignó un GameManager.")]
    public float tiempoTotal = 60f;

    [Tooltip("Si es true, el aro se VACÍA conforme pasa el tiempo (cuenta regresiva).\n" +
            "Si es false, el aro se LLENA conforme pasa el tiempo (cronómetro ascendente).")]
    public bool cuentaRegresiva = true;

    [Tooltip("Origen del llenado radial (Clockwise = sentido horario).")]
    public bool clockwise = true;

    [Tooltip("Punto de origen del llenado (0 = abajo, 1 = izquierda, 2 = arriba, 3 = derecha).")]
    public int origin360 = 0;

    /// <summary>Tiempo restante actual (solo lectura).</summary>
    public float TiempoRestante { get; private set; }

    /// <summary>True cuando el reloj está corriendo.</summary>
    public bool Corriendo { get; private set; }

    void Awake()
    {
        if (aroRelleno != null)
        {
            aroRelleno.type = Image.Type.Filled;
            aroRelleno.fillMethod = Image.FillMethod.Radial360;
            aroRelleno.fillClockwise = clockwise;
            aroRelleno.fillOrigin = origin360;
        }
    }

    /// <summary>Inicia el reloj con el tiempo total configurado (o el del GameManager si está asignado).</summary>
    public void Iniciar()
    {
        Iniciar(ObtenerTiempoTotal());
    }

    /// <summary>Obtiene el tiempo total: del GameManager si está asignado, si no, el campo tiempoTotal.</summary>
    float ObtenerTiempoTotal()
    {
        if (gameManager != null)
            return Mathf.Max(0.01f, gameManager.tiempoContrarreloj);
        return tiempoTotal;
    }

    /// <summary>Muestra el GameObject del reloj.</summary>
    public void Mostrar()
    {
        gameObject.SetActive(true);
    }

    /// <summary>Oculta el GameObject del reloj.</summary>
    public void Ocultar()
    {
        gameObject.SetActive(false);
    }

    /// <summary>Inicia el reloj con un tiempo total personalizado.</summary>
    public void Iniciar(float total)
    {
        tiempoTotal = Mathf.Max(0.01f, total);
        TiempoRestante = tiempoTotal;
        Corriendo = true;
        ActualizarAro();
    }

    /// <summary>Detiene el reloj sin reiniciarlo.</summary>
    public void Detener()
    {
        Corriendo = false;
    }

    /// <summary>Reinicia el reloj al tiempo total y lo deja detenido.</summary>
    public void Reiniciar()
    {
        Reiniciar(ObtenerTiempoTotal());
    }

    /// <summary>Reinicia el reloj a un tiempo total personalizado y lo deja detenido.</summary>
    public void Reiniciar(float total)
    {
        tiempoTotal = Mathf.Max(0.01f, total);
        TiempoRestante = tiempoTotal;
        Corriendo = false;
        ActualizarAro();
    }

    void Update()
    {
        if (!Corriendo) return;

        TiempoRestante -= Time.deltaTime;
        if (TiempoRestante <= 0f)
        {
            TiempoRestante = 0f;
            Corriendo = false;
        }

        ActualizarAro();
    }

    /// <summary>Actualiza el fillAmount del aro según el tiempo restante.</summary>
    void ActualizarAro()
    {
        if (aroRelleno == null) return;

        float proporcion = Mathf.Clamp01(TiempoRestante / tiempoTotal);

        // Cuenta regresiva: el aro se vacía (de 1 a 0).
        // Cronómetro ascendente: el aro se llena (de 0 a 1).
        aroRelleno.fillAmount = cuentaRegresiva ? proporcion : 1f - proporcion;
    }
}
