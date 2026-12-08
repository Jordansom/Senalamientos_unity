using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

public class MinijuegoRebote : MonoBehaviour, IMiniGame
{
    [Header("Datos")]
    public List<SignalData> allSignals;
    public SignalGroup grupoActual;
    public int cantidadSenalesEnPantalla = 5;
    public float velocidadRebote = 3f;

    [Header("UI")]
    public GameObject panelMinijuego;
    public TMP_Text instruccionDisplay;
    public TMP_Text intentosDisplay;
    public Transform contenedorSenales;
    public GameObject prefabSignalRebotante;
    public Vector2 tamanioSenal = new Vector2(100, 100);

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoCorrecto;
    public AudioClip sonidoIncorrecto;

    [Header("Domo")]
    public DomoVisualFeedback domoVisual;

    private int intentos = 0;
    private int fallos = 0;
    private int maxFallos = 3;
    private List<SignalRebotante> senalesActivas = new List<SignalRebotante>();
    
    // 🔧 NUEVO: Listas separadas para correctas e incorrectas
    private List<SignalData> senalesCorrectas = new List<SignalData>();
    private List<SignalData> senalesIncorrectas = new List<SignalData>();
    
    // 🔧 NUEVO: Contador de cuántas correctas hay en pantalla
    private int correctasEnPantalla = 0;

    public GameObject GetPanel() => panelMinijuego;

    public void Iniciar()
    {
        Debug.Log("=== INICIANDO MINIJUEGO REBOTE ===");
        
        // Elegimos un grupo aleatorio
        grupoActual = (SignalGroup)Random.Range(0, 3);
        Debug.Log($"Grupo seleccionado: {grupoActual}");
        
        intentos = 0;
        fallos = 0;
        correctasEnPantalla = 0;
        panelMinijuego.SetActive(false);
        
        foreach (var senal in senalesActivas)
            if (senal != null) Destroy(senal.gameObject);
        senalesActivas.Clear();

        // 🔧 NUEVO: Filtrar señales correctas e incorrectas
        senalesCorrectas = allSignals.Where(s => s.group == grupoActual).ToList();
        senalesIncorrectas = allSignals.Where(s => s.group != grupoActual).ToList();
        
        Debug.Log($"Señales correctas disponibles: {senalesCorrectas.Count}");
        Debug.Log($"Señales incorrectas (distractores) disponibles: {senalesIncorrectas.Count}");

        panelMinijuego.SetActive(true);
        instruccionDisplay.text = $"¡Clickea todas las {grupoActual}!";
        ActualizarPuntaje();

        // 🔧 Domo: cambia de color según el grupo de señalamiento a buscar
        if (domoVisual != null) domoVisual.SetGrupo(grupoActual);

        // 🔧 NUEVO: Calcular cuántas correctas e incorrectas spawneamos
        // Queremos que salgan todas las que pide 'cantidadSenalesEnPantalla', 
        // priorizando las correctas pero dejando sitio para algunas incorrectas.
        int correctasAInstanciar = Mathf.Min(Mathf.CeilToInt(cantidadSenalesEnPantalla / 2f), senalesCorrectas.Count);
        int incorrectasAInstanciar = Mathf.Min(cantidadSenalesEnPantalla - correctasAInstanciar, senalesIncorrectas.Count);
        
        // Si no hay suficientes incorrectas, rellenamos con correctas
        if (correctasAInstanciar + incorrectasAInstanciar < cantidadSenalesEnPantalla)
        {
            correctasAInstanciar = Mathf.Min(cantidadSenalesEnPantalla - incorrectasAInstanciar, senalesCorrectas.Count);
        }

        correctasEnPantalla = correctasAInstanciar;
        
        Debug.Log($"Spaweando {correctasAInstanciar} correctas y {incorrectasAInstanciar} incorrectas...");
        
        // Spawneamos las correctas
        for (int i = 0; i < correctasAInstanciar; i++)
        {
            SpawnearSenal(true);
        }
        
        // Spawneamos las incorrectas
        for (int i = 0; i < incorrectasAInstanciar; i++)
        {
            SpawnearSenal(false);
        }

        Debug.Log("=== MINIJUEGO INICIADO ===");
    }

    public void Terminar()
    {
        // 🔧 NUEVO: Antes de destruir, registrar como errores las señales
        // CORRECTAS que el usuario no clickeó (se le escaparon).
        foreach (var senal in senalesActivas)
        {
            if (senal != null && senal.signalData != null && senal.signalData.group == grupoActual)
            {
                ErrorData error = new ErrorData
                {
                    nombreSenal = senal.signalData.signalName,
                    descripcion = senal.signalData.description,
                    imagen = senal.signalData.icon,
                    tipoActividad = "Rebote",
                    respuestaUsuario = "No seleccionada (señal correcta que faltó)"
                };
                FindObjectOfType<GameManager>().RegistrarError(error);
            }
            if (senal != null)
                Destroy(senal.gameObject);
        }
        senalesActivas.Clear();
        panelMinijuego.SetActive(false);
        if (domoVisual != null) domoVisual.SetModoLavaLamp();
    }

    // 🔧 NUEVO: Ahora recibimos un booleano para saber si es correcta o no
    void SpawnearSenal(bool esCorrecta)
    {
        if (prefabSignalRebotante == null || contenedorSenales == null) return;

        // 🔧 NUEVO: Instanciar desactivado para poder configurar el RectTransform
        // ANTES de que se ejecute SignalRebotante.Start(). Esto evita que el
        // componente lea sizeDelta/área inválidos en el primer frame, que era
        // una de las causas del assertion "IsFinite(distanceForSort)".
        GameObject instancia = Instantiate(prefabSignalRebotante, contenedorSenales);
        instancia.SetActive(false);

        SignalRebotante rebotante = instancia.GetComponent<SignalRebotante>();
        if (rebotante == null)
        {
            Destroy(instancia);
            return;
        }

        // Elegimos de la lista correspondiente
        SignalData senal;
        if (esCorrecta)
        {
            if (senalesCorrectas.Count == 0) { Destroy(instancia); return; }
            senal = senalesCorrectas[Random.Range(0, senalesCorrectas.Count)];
        }
        else
        {
            if (senalesIncorrectas.Count == 0) { Destroy(instancia); return; }
            senal = senalesIncorrectas[Random.Range(0, senalesIncorrectas.Count)];
        }

        rebotante.signalData = senal;
        rebotante.velocidadRebote = velocidadRebote;

        // 🔧 NUEVO: Asignar sizeDelta ANTES de activar el GameObject, así cuando
        // SignalRebotante.Start() lo lea ya tendrá un valor válido.
        RectTransform rectTransform = instancia.GetComponent<RectTransform>();
        rectTransform.sizeDelta = tamanioSenal;

        Image[] imagenes = instancia.GetComponentsInChildren<Image>();
        foreach (Image img in imagenes)
        {
            if (img.gameObject != instancia)
            {
                img.sprite = senal.icon;
                break;
            }
        }

        Button boton = instancia.GetComponent<Button>();
        boton.onClick.AddListener(() => ClickearSenal(senal, rebotante));

        senalesActivas.Add(rebotante);

        // 🔧 NUEVO: Activar al final, cuando todo está configurado.
        instancia.SetActive(true);
    }

    void ClickearSenal(SignalData senal, SignalRebotante rebotante)
    {
        // 🔧 NUEVO: Comprobamos si la señal clickeada pertenece al grupo correcto
        if (senal.group == grupoActual)
        {
            intentos++;
            audioSource.PlayOneShot(sonidoCorrecto);
            if (domoVisual != null) domoVisual.NotificarCorrecto();
            
            correctasEnPantalla--;
            Debug.Log($"✓ Correcto: {senal.signalName} (Quedan {correctasEnPantalla})");

            senalesActivas.Remove(rebotante);
            Destroy(rebotante.gameObject);
            ActualizarPuntaje();

            // 🔧 NUEVO: Si ya no quedan señales correctas en pantalla, se gana.
            // Llamamos Terminar() para limpiar las señales incorrectas restantes
            // (no se registran como error porque el usuario ya ganó).
            if (correctasEnPantalla <= 0)
            {
                FindObjectOfType<GameManager>().RegistrarAcierto();
                FindObjectOfType<GameManager>().RegistrarActividad(); // 🔧 NUEVO
                Debug.Log("¡GANASTE! ¡Seleccionaste todas las señales correctas!");
                Terminar(); // Limpia las señales restantes sin registrarlas como error
                FindObjectOfType<GameManager>().GenerarSiguienteActividad();
            }
        }
        else
        {
            fallos++;
            intentos++;
            audioSource.PlayOneShot(sonidoIncorrecto);
            if (domoVisual != null) domoVisual.NotificarIncorrecto();
            Debug.Log($"✗ Incorrecto: {senal.signalName}");

            // 🔧 NUEVO: Registrar error: el usuario clickeó una señal incorrecta.
            // Mostramos cuál era la respuesta correcta esperada (el grupo).
            ErrorData error = new ErrorData
            {
                nombreSenal = senal.signalName,
                descripcion = senal.description,
                imagen = senal.icon,
                tipoActividad = "Rebote",
                respuestaUsuario = $"Seleccionó '{senal.signalName}' (debía ser de {grupoActual})"
            };
            FindObjectOfType<GameManager>().RegistrarError(error);

            ActualizarPuntaje();

            // Opcional: Si fallas 3 veces, ¿termina el minijuego o se reinicia?
            if (fallos >= maxFallos)
            {
                Debug.Log("¡PERDISTE! Demasiados fallos.");
                Terminar(); // Registra las correctas no clickeadas como error y limpia
                FindObjectOfType<GameManager>().GenerarSiguienteActividad();
                //FindObjectOfType<GameManager>().TerminarMinijuegoFallo(); // Descomenta si tienes esta lógica
            }
        }
    }

    void ActualizarPuntaje()
    {
        intentosDisplay.text = $"Intentos: {intentos}"; // 🔧 CAMBIO
    }
}
