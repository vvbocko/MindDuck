using UnityEngine;
using UnityEngine.InputSystem;

public class AnyKeyPanelChanger : MonoBehaviour
{
    [SerializeField] private GameObject currentPanel;
    [SerializeField] private GameObject nextPanel;

    void Update()
    {
        if (Keyboard.current?.anyKey.wasPressedThisFrame == true ||
            Mouse.current?.leftButton.wasPressedThisFrame == true ||
            Gamepad.current?.buttonSouth.wasPressedThisFrame == true)
        {
            Debug.Log("Input detected!");
            currentPanel.gameObject.SetActive(false);
            nextPanel.gameObject.SetActive(true);
        }
    }
}
