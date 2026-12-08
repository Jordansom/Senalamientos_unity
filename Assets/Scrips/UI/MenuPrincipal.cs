using UnityEngine;
using UnityEngine.UI;

public class MenuPrincipal : MonoBehaviour
{
    public Button btnTiempoLibre;
    public Button btnContrarreloj;
    public GameObject panelMenu;
    public GameManager gameManager; // 🔧 NUEVO: referencia directa

    void Start()
    {
        // 🔧 Verificación de seguridad
        if (gameManager == null)
        {
            Debug.LogError("ERROR: GameManager no conectado en el Inspector!");
            return;
        }

        btnTiempoLibre.onClick.AddListener(() => IniciarJuego(GameMode.TiempoLibre));
        btnContrarreloj.onClick.AddListener(() => IniciarJuego(GameMode.Contrarreloj));
    }

    void IniciarJuego(GameMode modo)
    {
        panelMenu.SetActive(false);
        gameManager.IniciarJuego(modo);
    }
}