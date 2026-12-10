using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
 
// Tutorial paso a paso de los controles VR y de las actividades.
// Construye su propio canvas frente a la vista del jugador, así que no requiere
// armar nada en la escena: si no hay un TutorialJuego en la escena se agrega solo al objeto con MenuPrincipal.
public class TutorialJuego : MonoBehaviour
{
    [System.Serializable]
    public class PasoTutorial
    {
        public string titulo;
        [TextArea(4, 12)] public string contenido;
        public AccionTutorial accion;
    }
 
    [Header("Referencias (se buscan solas si están vacías)")]
    public MenuPrincipal menuPrincipal;
    public GameManager gameManager;
    public MinijuegoMemory minijuegoMemory;
    public GameObject panelMenu;
    public Button botonPlantilla;
 
    [Header("Botón Tutorial en el menú")]
    public bool crearBotonEnMenu = true;
    public Vector2 posicionBotonMenu = new Vector2(10f, -600f);
    public Vector2 tamanioBotonMenu = new Vector2(420f, 115f);
 
    [Header("Posición frente al jugador (en metros)")]
    public float distanciaAlJugador = 1.2f;
    public float anchoPanel = 1.1f;
    public float alturaRespectoOjos = -0.05f;
    [Tooltip("Grados que se aparta el panel durante las actividades.")]
    public float anguloAlApartarse = 52f;

    [Header("Comportamiento")]
    public bool mostrarAlPrimerInicio = true;
 
    [Header("Estilo")]
    public Vector2 tamanioTarjeta = new Vector2(2400f, 1480f);
    public Color colorFondo = new Color(0.12f, 0.06f, 0.24f, 0.97f);
    public Color colorAcento = new Color(0.28f, 0.95f, 0.96f, 1f);
 
    [Header("Pasos (si está vacío se usa el contenido por defecto)")]
    public List<PasoTutorial> pasos = new List<PasoTutorial>();
 
    const string ClaveTutorialVisto = "Senalamientos_TutorialVisto";
 
    GameObject panelTutorial;
    TMP_Text textoTitulo;
    TMP_Text textoContenido;
    TMP_Text textoPaso;
    TMP_Text textoSiguiente;
    Button btnAnterior;
    Button btnSiguiente;
    Button btnSaltar;
    TMP_FontAsset fuente;
    SeguirVistaJugador seguirVista;
    DemostracionTutorial demostracion;
    float escalaPanel;
    int pasoActual;
 
    public bool EstaAbierto => panelTutorial != null && panelTutorial.activeSelf;
 
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegistrarCreacionAutomatica()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }
 
    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (FindAnyObjectByType<TutorialJuego>(FindObjectsInactive.Include) != null) return;
 
        MenuPrincipal menu = FindAnyObjectByType<MenuPrincipal>(FindObjectsInactive.Include);
        if (menu != null) menu.gameObject.AddComponent<TutorialJuego>();
    }
 
    void Start()
    {
        BuscarReferencias();
 
        if (panelMenu == null)
        {
            Debug.LogWarning("TutorialJuego: no se encontró el panel del menú principal.");
            enabled = false;
            return;
        }
 
        if (pasos == null || pasos.Count == 0) pasos = CrearPasosPorDefecto();
 
        TMP_Text textoReferencia = botonPlantilla != null
            ? botonPlantilla.GetComponentInChildren<TMP_Text>(true)
            : panelMenu.GetComponentInChildren<TMP_Text>(true);
        fuente = textoReferencia != null ? textoReferencia.font : TMP_Settings.defaultFontAsset;
 
        ConstruirPanel();
        if (crearBotonEnMenu) CrearBotonMenu();
        panelTutorial.SetActive(false);
 
        if (mostrarAlPrimerInicio && PlayerPrefs.GetInt(ClaveTutorialVisto, 0) == 0 && panelMenu.activeInHierarchy)
            Abrir();
    }
 
    void BuscarReferencias()
    {
        if (menuPrincipal == null) menuPrincipal = GetComponent<MenuPrincipal>();
        if (menuPrincipal == null) menuPrincipal = FindAnyObjectByType<MenuPrincipal>(FindObjectsInactive.Include);
 
        if (menuPrincipal != null)
        {
            if (panelMenu == null) panelMenu = menuPrincipal.panelMenu;
            if (gameManager == null) gameManager = menuPrincipal.gameManager;
            if (botonPlantilla == null) botonPlantilla = menuPrincipal.btnTiempoLibre;
        }
 
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
        if (minijuegoMemory == null && gameManager != null) minijuegoMemory = gameManager.minijuegoMemory;
    }
 
    public void Abrir()
    {
        if (panelTutorial == null) return;
 
        pasoActual = 0;
        panelMenu.SetActive(false);
        panelTutorial.SetActive(true);
        MostrarPaso();
    }
 
    public void Cerrar()
    {
        if (panelTutorial == null) return;
 
        demostracion.Detener();
        panelTutorial.SetActive(false);
        panelMenu.SetActive(true);
        PlayerPrefs.SetInt(ClaveTutorialVisto, 1);
        PlayerPrefs.Save();
    }
 
    void Siguiente()
    {
        if (pasoActual >= pasos.Count - 1)
        {
            Cerrar();
            return;
        }
        pasoActual++;
        MostrarPaso();
    }
 
    void Anterior()
    {
        if (pasoActual <= 0) return;
        pasoActual--;
        MostrarPaso();
    }
 
    void MostrarPaso()
    {
        PasoTutorial paso = pasos[pasoActual];
        textoTitulo.text = paso.titulo;
        textoContenido.text = paso.contenido;
        textoPaso.text = $"Paso {pasoActual + 1} de {pasos.Count}";
 
        bool esUltimo = pasoActual == pasos.Count - 1;
        btnAnterior.interactable = pasoActual > 0;
        btnSaltar.gameObject.SetActive(!esUltimo);
        if (textoSiguiente != null) textoSiguiente.text = esUltimo ? "¡Listo!" : "Siguiente";

        UbicarPanel(paso.accion);
        demostracion.Mostrar(paso.accion);
    }

    // Durante las actividades el tutorial se hace a un lado para no taparlas
    void UbicarPanel(AccionTutorial accion)
    {
        float angulo = 0f;
        if (accion >= AccionTutorial.Quiz && accion <= AccionTutorial.Memorama) angulo = anguloAlApartarse;
        else if (accion == AccionTutorial.Resultados) angulo = -anguloAlApartarse; // los errores salen a la derecha

        seguirVista.anguloLateral = angulo;
        panelTutorial.transform.localScale = Vector3.one * (angulo == 0f ? escalaPanel : escalaPanel * 0.7f);
    }
 
    // ---------- Construcción de la interfaz ----------
 
    void ConstruirPanel()
    {
        // Canvas propio, independiente de la posición y escala del menú
        panelTutorial = CrearCanvasFlotante("Canvas_Tutorial", tamanioTarjeta, anchoPanel, panelMenu.layer);
        RectTransform rt = (RectTransform)panelTutorial.transform;
        escalaPanel = rt.localScale.x;

        // Van en el canvas y no aquí porque este objeto se desactiva junto con el menú
        seguirVista = panelTutorial.AddComponent<SeguirVistaJugador>();
        seguirVista.distancia = distanciaAlJugador;
        seguirVista.altura = alturaRespectoOjos;
        seguirVista.referencia = panelMenu.transform.parent;

        demostracion = panelTutorial.AddComponent<DemostracionTutorial>();
        demostracion.tutorial = this;
        demostracion.gameManager = gameManager;
        demostracion.canvasJuego = panelMenu.transform.parent;

        // Tarjeta de fondo
        GameObject tarjeta = CrearObjetoUI("Tarjeta", rt);
        RectTransform rtTarjeta = (RectTransform)tarjeta.transform;
        rtTarjeta.anchorMin = rtTarjeta.anchorMax = new Vector2(0.5f, 0.5f);
        rtTarjeta.sizeDelta = tamanioTarjeta;
        Image fondo = tarjeta.AddComponent<Image>();
        fondo.color = colorFondo;
        Outline borde = tarjeta.AddComponent<Outline>();
        borde.effectColor = colorAcento;
        borde.effectDistance = new Vector2(8f, -8f);
 
        // Título
        textoTitulo = CrearTexto("Titulo", rtTarjeta, 92f, colorAcento, TextAlignmentOptions.Center);
        textoTitulo.fontStyle = FontStyles.Bold;
        AnclarArriba(textoTitulo.rectTransform, -60f, 130f);
 
        // Indicador de paso
        textoPaso = CrearTexto("Paso", rtTarjeta, 46f, new Color(1f, 1f, 1f, 0.75f), TextAlignmentOptions.Center);
        AnclarArriba(textoPaso.rectTransform, -195f, 70f);
 
        // Separador
        GameObject separador = CrearObjetoUI("Separador", rtTarjeta);
        Image imgSeparador = separador.AddComponent<Image>();
        imgSeparador.color = colorAcento;
        imgSeparador.raycastTarget = false;
        AnclarArriba((RectTransform)separador.transform, -285f, 6f);
        ((RectTransform)separador.transform).sizeDelta = new Vector2(-600f, 6f);
 
        // Contenido
        textoContenido = CrearTexto("Contenido", rtTarjeta, 60f, Color.white, TextAlignmentOptions.TopLeft);
        textoContenido.enableAutoSizing = true;
        textoContenido.fontSizeMin = 34f;
        textoContenido.fontSizeMax = 60f;
        textoContenido.lineSpacing = 12f;
        RectTransform rtContenido = textoContenido.rectTransform;
        rtContenido.anchorMin = Vector2.zero;
        rtContenido.anchorMax = Vector2.one;
        rtContenido.offsetMin = new Vector2(150f, 300f);
        rtContenido.offsetMax = new Vector2(-150f, -320f);
 
        // Botones de navegación
        Vector2 tamanioBoton = new Vector2(520f, 190f);
        Vector2 anclaInferior = new Vector2(0.5f, 0f);
        btnAnterior = CrearBoton("Btn_Anterior", "Anterior", rtTarjeta, anclaInferior, new Vector2(-760f, 150f), tamanioBoton, 66f, Anterior);
        btnSaltar = CrearBoton("Btn_Saltar", "Saltar", rtTarjeta, anclaInferior, new Vector2(0f, 150f), tamanioBoton, 66f, Cerrar);
        btnSiguiente = CrearBoton("Btn_Siguiente", "Siguiente", rtTarjeta, anclaInferior, new Vector2(760f, 150f), tamanioBoton, 66f, Siguiente);
        textoSiguiente = btnSiguiente.GetComponentInChildren<TMP_Text>(true);
    }
 
    void CrearBotonMenu()
    {
        CrearBoton("bttn_Tutorial", "Tutorial", panelMenu.transform, new Vector2(0.5f, 0.5f),
            posicionBotonMenu, tamanioBotonMenu, 58f, Abrir);
    }
 
    public static GameObject CrearCanvasFlotante(string nombre, Vector2 tamanio, float anchoMetros, int capa)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
        go.layer = capa;

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;

        RectTransform rt = (RectTransform)go.transform;
        rt.sizeDelta = tamanio;
        rt.localScale = Vector3.one * (anchoMetros / tamanio.x);
        return go;
    }

    public Button CrearBoton(string nombre, string texto, Transform padre, Vector2 ancla, Vector2 posicion,
        Vector2 tamanio, float tamanioFuente, UnityAction accion)
    {
        Button boton;
        TMP_Text etiqueta;
 
        if (botonPlantilla != null)
        {
            // Se copia el botón del menú para conservar el mismo estilo visual
            GameObject copia = Instantiate(botonPlantilla.gameObject, padre, false);
            copia.name = nombre;
            copia.SetActive(true);
            boton = copia.GetComponent<Button>();
            boton.onClick = new Button.ButtonClickedEvent();
            etiqueta = copia.GetComponentInChildren<TMP_Text>(true);
        }
        else
        {
            GameObject nuevo = CrearObjetoUI(nombre, padre);
            Image imagen = nuevo.AddComponent<Image>();
            imagen.color = new Color(colorAcento.r, colorAcento.g, colorAcento.b, 0.25f);
            boton = nuevo.AddComponent<Button>();
            boton.targetGraphic = imagen;
            etiqueta = CrearTexto("Text (TMP)", nuevo.transform, tamanioFuente, colorAcento, TextAlignmentOptions.Center);
            RectTransform rtEtiqueta = etiqueta.rectTransform;
            rtEtiqueta.anchorMin = Vector2.zero;
            rtEtiqueta.anchorMax = Vector2.one;
            rtEtiqueta.offsetMin = Vector2.zero;
            rtEtiqueta.offsetMax = Vector2.zero;
        }
 
        RectTransform rt = (RectTransform)boton.transform;
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition3D = new Vector3(posicion.x, posicion.y, -1f); // en Z positiva no reciben el rayo
        rt.sizeDelta = tamanio;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
 
        if (etiqueta != null)
        {
            etiqueta.text = texto;
            etiqueta.enableAutoSizing = false;
            etiqueta.fontSize = tamanioFuente;
        }
 
        boton.onClick.AddListener(accion);
        return boton;
    }
 
    public GameObject CrearObjetoUI(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.layer = padre.gameObject.layer;
        go.transform.SetParent(padre, false);
        return go;
    }
 
    public TMP_Text CrearTexto(string nombre, Transform padre, float tamanio, Color color, TextAlignmentOptions alineacion)
    {
        GameObject go = CrearObjetoUI(nombre, padre);
        TextMeshProUGUI texto = go.AddComponent<TextMeshProUGUI>();
        if (fuente != null) texto.font = fuente;
        texto.fontSize = tamanio;
        texto.color = color;
        texto.alignment = alineacion;
        texto.richText = true;
        texto.raycastTarget = false;
        return texto;
    }
 
    static void AnclarArriba(RectTransform rt, float y, float alto)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(-200f, alto);
    }
 
    // ---------- Contenido ----------
 
    List<PasoTutorial> CrearPasosPorDefecto()
    {
        int actividades = gameManager != null ? gameManager.minijuegosObjetivo : 20;
        float segundosContrarreloj = gameManager != null ? gameManager.tiempoContrarreloj : 300f;
        string tiempoContrarreloj = $"{Mathf.FloorToInt(segundosContrarreloj / 60f)}:{Mathf.FloorToInt(segundosContrarreloj % 60f):00}";
        int parejas = minijuegoMemory != null ? minijuegoMemory.parejasCorrectas : 2;
        int segundosMemorama = minijuegoMemory != null ? Mathf.RoundToInt(minijuegoMemory.tiempoLimiteMemory) : 60;
 
        const string acento = "<color=#48F3F4>";
        const string fin = "</color>";
        const string amarillo = "<color=#FFE14D>";
        const string rojo = "<color=#FF5A5A>";
        const string azul = "<color=#5AA9FF>";
 
        return new List<PasoTutorial>
        {
            new PasoTutorial
            {
                titulo = "¡Bienvenido!",
                contenido =
                    "En este juego vas a aprender a reconocer los <b>señalamientos de tránsito</b> resolviendo actividades en realidad virtual.\n\n" +
                    "En este tutorial verás:\n" +
                    "•  Cómo usar los controles del visor\n" +
                    "•  Los modos de juego y los grupos de señales\n" +
                    "•  Cómo se juega cada actividad\n\n" +
                    "Usa <b>Siguiente</b> para avanzar o <b>Saltar</b> para volver al menú."
            },
            new PasoTutorial
            {
                titulo = "Tus controles",
                accion = AccionTutorial.PracticaControles,
                contenido =
                    $"{acento}<b>Gatillo</b>{fin} (dedo índice): selecciona botones, señales y cartas.\n\n" +
                    "Todas las actividades aparecen en el panel grande que tienes enfrente, así que no necesitas moverte para jugar.\n\n" +
                    $"Apunta con el {acento}<b>apuntador</b>{fin} que sale de tu control hacia un botón del panel y presiona el {acento}<b>gatillo</b>{fin} para seleccionarlo.\n\n" +
                    "Pruébalo ahora: apunta al botón <b>Siguiente</b> y presiona el gatillo."
            },
            new PasoTutorial
            {
                titulo = "Modos de juego",
                accion = AccionTutorial.Relojes,
                contenido =
                    $"{acento}<b>Tiempo libre</b>{fin}: juega sin prisa. El reloj solo mide cuánto tardas.\n\n" +
                    $"{acento}<b>Contrarreloj</b>{fin}: tienes <b>{tiempoContrarreloj} minutos</b>. El aro del reloj muestra el tiempo que te queda; si se acaba, el juego termina.\n\n" +
                    $"En los dos modos resuelves <b>{actividades} actividades</b> elegidas al azar entre: Quiz, Señales rebotantes, Forma y color, y Memorama."
            },
            new PasoTutorial
            {
                titulo = "Los 3 grupos de señales",
                accion = AccionTutorial.ColoresDomo,
                contenido =
                    $"{amarillo}<b>Preventivas</b>{fin}: te avisan de un peligro o de un cambio en el camino.\n\n" +
                    $"{rojo}<b>Restrictivas</b>{fin}: indican prohibiciones, límites u obligaciones.\n\n" +
                    $"{azul}<b>Informativas</b>{fin}: te orientan sobre lugares, destinos y servicios.\n\n" +
                    "Fíjate en el grupo que pide cada actividad: se te mostrará en el color del domo donde estás y una voz te lo indicará. Muchas veces la respuesta depende de él."
            },
            new PasoTutorial
            {
                titulo = "Actividad: Quiz",
                accion = AccionTutorial.Quiz,
                contenido =
                    "Hay dos tipos de pregunta:\n\n" +
                    "•  Ves una <b>señal</b> y eliges su <b>nombre</b> entre 4 opciones.\n" +
                    "•  Lees una <b>descripción</b> y eliges la <b>señal</b> correcta entre 4 imágenes.\n\n" +
                    "Apunta a tu respuesta y presiona el gatillo. Solo tienes una oportunidad por pregunta."
            },
            new PasoTutorial
            {
                titulo = "Actividad: Señales rebotantes",
                accion = AccionTutorial.Rebote,
                contenido =
                    "Varias señales rebotan por el panel y arriba aparece el grupo que debes buscar, por ejemplo <b>«¡Clickea todas las Preventiva!»</b>.\n\n" +
                    "Selecciona con el gatillo <b>solo</b> las señales de ese grupo. El domo que te rodea toma el color del grupo y parpadea en verde si aciertas o en rojo si te equivocas.\n\n" +
                    "Cuidado: elegir una señal de otro grupo, o dejar escapar una correcta, cuenta como error."
            },
            new PasoTutorial
            {
                titulo = "Actividad: Forma y color",
                accion = AccionTutorial.FormaColor,
                contenido =
                    "Lee la descripción de la señal que aparece en el panel.\n\n" +
                    $"1.  Primero selecciona su {acento}<b>FORMA</b>{fin}: rombo, triángulo, cuadrado u octágono.\n" +
                    $"2.  Después selecciona su {acento}<b>COLOR</b>{fin}: amarillo, rojo o azul.\n\n" +
                    "Pista: las preventivas suelen ser rombos amarillos, las restrictivas usan rojo y las informativas azul."
            },
            new PasoTutorial
            {
                titulo = "Actividad: Memorama",
                accion = AccionTutorial.Memorama,
                contenido =
                    "Al empezar verás todas las cartas por unos segundos: ¡memorízalas! Después se voltean.\n\n" +
                    $"Voltea las cartas de dos en dos con el gatillo y encuentra las <b>{parejas} parejas</b> del grupo que indica el panel.\n\n" +
                    $"Tienes <b>{segundosMemorama} segundos</b>. Si se acaba el tiempo o formas una pareja equivocada, cuenta como error."
            },
            new PasoTutorial
            {
                titulo = "Resultados",
                accion = AccionTutorial.Resultados,
                contenido =
                    "Al terminar todas las actividades presiona <b>Ver Resultados</b>.\n\n" +
                    "Verás tus <b>aciertos</b>, el <b>tiempo total</b> y la lista de <b>errores</b>. Cada error muestra la señal, su descripción y lo que respondiste, para que sepas qué repasar.\n\n" +
                    "Usa los botones del panel para recorrer los errores y <b>Volver al menú</b> para jugar otra vez."
            },
            new PasoTutorial
            {
                titulo = "¡Listo para jugar!",
                contenido =
                    $"Elige {acento}<b>Tiempo libre</b>{fin} para practicar o {acento}<b>Contrarreloj</b>{fin} para ponerte a prueba.\n\n" +
                    $"Puedes volver a ver este tutorial cuando quieras con el botón {acento}<b>Tutorial</b>{fin} del menú.\n\n" +
                    "¡Mucha suerte!"
            }
        };
    }
}

// Con anguloLateral = 0 mantiene el panel frente al jugador y solo lo mueve cuando queda fuera
// de la vista, para que no se desplace mientras se apunta a un botón.
// Con otro valor lo deja a un costado del canvas del juego, sin importar hacia dónde se mire.
public class SeguirVistaJugador : MonoBehaviour
{
    public float distancia = 1.2f;
    public float altura = -0.05f;
    public float anguloLateral;
    public Transform referencia;

    const float AnguloMaximo = 45f;
    const float Suavizado = 5f;

    bool colocar;
    bool moviendo;

    void OnEnable() => colocar = true;

    void LateUpdate()
    {
        Camera camara = Camera.main;
        if (camara == null) return;

        Transform ojos = camara.transform;
        bool aUnLado = anguloLateral != 0f && referencia != null;

        Vector3 frente = Vector3.ProjectOnPlane(aUnLado ? referencia.position - ojos.position : ojos.forward, Vector3.up);
        if (frente.sqrMagnitude < 0.01f) return; // mirando casi recto arriba o abajo
        frente.Normalize();
        if (aUnLado) frente = Quaternion.AngleAxis(anguloLateral, Vector3.up) * frente;

        Vector3 destino = ojos.position + frente * distancia + Vector3.up * altura;

        if (colocar)
        {
            transform.position = destino;
            colocar = false;
        }
        else
        {
            Vector3 haciaPanel = Vector3.ProjectOnPlane(transform.position - ojos.position, Vector3.up);
            if (aUnLado || Vector3.Angle(frente, haciaPanel) > AnguloMaximo ||
                Vector3.Distance(transform.position, destino) > distancia * 0.75f)
                moviendo = true;

            if (moviendo)
            {
                transform.position = Vector3.Lerp(transform.position, destino, Suavizado * Time.unscaledDeltaTime);
                moviendo = Vector3.Distance(transform.position, destino) > 0.02f;
            }
        }

        Vector3 mirada = Vector3.ProjectOnPlane(transform.position - ojos.position, Vector3.up);
        if (mirada.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(mirada);
    }
}
