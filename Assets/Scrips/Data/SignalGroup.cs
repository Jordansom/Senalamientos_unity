using UnityEngine;
 
public enum SignalGroup
{
    Preventiva,
    Informativa,
    Restrictiva
}
 
[CreateAssetMenu(fileName = "SignalData", menuName = "Senalamientos/Signal")]
public class SignalData : ScriptableObject
{
    public string signalName;
    [TextArea] public string description;
    public SignalGroup group;
    public Sprite icon;
    public float uiScale = 0.7f;
}