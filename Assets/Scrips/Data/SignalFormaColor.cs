using UnityEngine;

public enum FormaSenal
{
    Ninguno = -1,
    Rombo = 0,
    Triangulo = 1,
    Cuadrado = 2,
    Octágono = 3
}

public enum ColorSenal
{
    Ninguno = -1,
    Amarillo = 0,
    Rojo = 1,
    Azul = 2
}

[System.Serializable]
public struct FormaColorData
{
    public FormaSenal forma;
    public ColorSenal color;
    public SignalGroup grupoCorreto;
}