using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ErrorItemUI : MonoBehaviour
{
    public Image imagenSenal;
    public TMP_Text nombreSenal;
    public TMP_Text descripcion;
    public TMP_Text tipoActividad;

    public void MostrarError(ErrorData error)
    {
        if (imagenSenal != null)
            imagenSenal.sprite = error.imagen;

        if (nombreSenal != null)
            nombreSenal.text = $"<b>{error.nombreSenal}</b>";

        if (descripcion != null)
            descripcion.text = error.descripcion;

        if (tipoActividad != null)
            tipoActividad.text = $"[{error.tipoActividad}]";
    }
}
