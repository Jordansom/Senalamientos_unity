using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(MinijuegoMemory))]
public class MinijuegoMemoryEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
 
        MinijuegoMemory MinijuegoMemory = (MinijuegoMemory)target;
 
        GUILayout.Space(10);
 
        if (GUILayout.Button("Cargar todas las señales (Assets/Data/Signal)"))
        {
            CargarSenales(MinijuegoMemory);
        }
    }
 
    void CargarSenales(MinijuegoMemory MinijuegoMemory)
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
 
        MinijuegoMemory.allSignals = encontradas;
 
        EditorUtility.SetDirty(MinijuegoMemory);
 
        Debug.Log($"Se cargaron {encontradas.Count} señales.");
    }
}