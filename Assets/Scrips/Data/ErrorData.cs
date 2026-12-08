using UnityEngine;

[System.Serializable]
public class ErrorData
{
    public string nombreSenal;
    public string descripcion;
    public Sprite imagen;
    public string tipoActividad; // "Quiz", "Rebote", etc.
    public string respuestaUsuario; // opcional: qué seleccionó mal
}
