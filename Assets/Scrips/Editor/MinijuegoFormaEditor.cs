using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(MinijuegoFormaColor))]
public class MinijuegoFormaColorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
 
        MinijuegoFormaColor MinijuegoFormaColor = (MinijuegoFormaColor)target;
 
        GUILayout.Space(10);
 
        if (GUILayout.Button("Cargar todas las señales (Assets/Data/Signal)"))
        {
            CargarSenales(MinijuegoFormaColor);
        }
    }
 
    void CargarSenales(MinijuegoFormaColor MinijuegoFormaColor)
    {
        string[] guids = AssetDatabase.FindAssets("t:SignalData", new[] {
            "Assets/Data/Signal/Informativas",
            "Assets/Data/Signal/Preventivas",
            "Assets/Data/Signal/Restrictivas"
        });
 
        List<SignalData> encontradas = guids
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .Select(path => AssetDatabase.LoadAssetAtPath<SignalData>(path))
            .ToList();
 
        MinijuegoFormaColor.allSignals = encontradas;
 
        EditorUtility.SetDirty(MinijuegoFormaColor);
 
        Debug.Log($"Se cargaron {encontradas.Count} señales.");
    }
}