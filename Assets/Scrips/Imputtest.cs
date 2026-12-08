using UnityEngine;
using UnityEngine.InputSystem;
public class Imputtest : MonoBehaviour
{
    public InputActionProperty testActionValue;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        float value= testActionValue.action.ReadValue<float>();
        Debug.Log("VALUE :" + value);
    }
}
