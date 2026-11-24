using UnityEngine;

public class CarInputManager : MonoBehaviour
{
    public float Steering { get; private set; }
    public float Throttle { get; private set; }
    public float Brake { get; private set; }
    public float Reverse { get; private set; }

    public bool MozaConnected { get; private set; }
    public bool KeyboardActive { get; private set; }

    public string ActiveDevice { get; private set; }

    private void Update()
    {
        MozaConnected = MOZA.MozaWheelInput.IsConnected;

        if (MozaConnected)
        {
            ReadMoza();
        }
        else
        {
            ReadKeyboard();
        }
    }

    private void ReadMoza()
    {
        KeyboardActive = false;
        ActiveDevice = "MOZA";

        Steering = Mathf.Clamp(
            MOZA.MozaWheelInput.Steering, -1f, 1f);

        Throttle = Mathf.Clamp01(
            MOZA.MozaWheelInput.Throttle);

        Brake = Mathf.Clamp01(
            MOZA.MozaWheelInput.Brake);

        Reverse = Brake;
    }

    private void ReadKeyboard()
    {
        KeyboardActive = true;
        ActiveDevice = "Keyboard";

        Steering = Input.GetAxisRaw("Horizontal");
        Throttle = Input.GetKey(KeyCode.W) ? 1f : 0f;
        Brake = Input.GetKey(KeyCode.S) ? 1f : 0f;
        Reverse = Brake;
    }
}