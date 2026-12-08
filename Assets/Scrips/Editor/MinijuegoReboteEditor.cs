using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(MinijuegoRebote))]
public class MinijuegoReboteEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
 
        MinijuegoRebote MinijuegoRebote = (MinijuegoRebote)target;
 
        GUILayout.Space(10);
 
        if (GUILayout.Button("Cargar todas las señales (Assets/Data/Signal)"))
        {
            CargarSenales(MinijuegoRebote);
        }
    }
 
    void CargarSenales(MinijuegoRebote MinijuegoRebote)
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
 
        MinijuegoRebote.allSignals = encontradas;
 
        EditorUtility.SetDirty(MinijuegoRebote);
 
        Debug.Log($"Se cargaron {encontradas.Count} señales.");
    }
}