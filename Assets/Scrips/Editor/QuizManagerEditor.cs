using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
 
[CustomEditor(typeof(QuizManager))]
public class QuizManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
 
        QuizManager quizManager = (QuizManager)target;
 
        GUILayout.Space(10);
 
        if (GUILayout.Button("Cargar todas las señales (Assets/Data/Signal)"))
        {
            CargarSenales(quizManager);
        }
    }
 
    void CargarSenales(QuizManager quizManager)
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
 
        quizManager.allSignals = encontradas;
 
        EditorUtility.SetDirty(quizManager);
 
        Debug.Log($"Se cargaron {encontradas.Count} señales.");
    }
}