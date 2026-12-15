
using UnityEngine;

public class CarInputDiagnostic : MonoBehaviour
{
    [SerializeField] private CarInputManager inputManager;
    [SerializeField] private CarController carController;

    [SerializeField] private bool showOnStart = true;
    [SerializeField] private int fontSize = 22;

    private bool showDisplay;
    private GUIStyle style;

    private void Start()
    {
        showDisplay = showOnStart;

        if (inputManager == null)
        {
            inputManager =
                FindFirstObjectByType<CarInputManager>();
        }

        if (carController == null)
        {
            carController =
                FindFirstObjectByType<CarController>();
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F4))
        {
            showDisplay = !showDisplay;
        }
    }

    private void OnGUI()
    {
        if (!showDisplay)
            return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = fontSize;
            style.normal.textColor = Color.white;
            style.wordWrap = true;
        }

        GUILayout.BeginArea(
            new Rect(20, 20, 550, Screen.height - 40),
            GUI.skin.box
        );

        GUILayout.Label("CAR INPUT DIAGNOSTIC", style);

        GUILayout.Space(10);

        GUILayout.Label("MOZA SDK", style);

        GUILayout.Label(
            "Connected: " +
            MOZA.MozaWheelInput.IsConnected,
            style
        );

        GUILayout.Label(
            "SDK Throttle: " +
            MOZA.MozaWheelInput.Throttle.ToString("F3"),
            style
        );

        GUILayout.Label(
            "SDK Brake: " +
            MOZA.MozaWheelInput.Brake.ToString("F3"),
            style
        );

        GUILayout.Space(10);

        if (inputManager != null)
        {
            GUILayout.Label("INPUT MANAGER", style);

            GUILayout.Label(
                "Connected: " +
                inputManager.MozaConnected,
                style
            );

            GUILayout.Label(
                "Calibrated: " +
                inputManager.IsCalibrated,
                style
            );

            GUILayout.Label(
                "Raw Steering: " +
                inputManager.RawSteering.ToString("F3"),
                style
            );

            GUILayout.Label(
                "Raw Throttle: " +
                inputManager.RawThrottle.ToString("F3"),
                style
            );

            GUILayout.Label(
                "Raw Brake: " +
                inputManager.RawBrake.ToString("F3"),
                style
            );

            GUILayout.Space(10);

            GUILayout.Label("PROCESSED INPUT", style);

            GUILayout.Label(
                "Steering: " +
                inputManager.Steering.ToString("F3"),
                style
            );

            GUILayout.Label(
                "Throttle: " +
                inputManager.Throttle.ToString("F3"),
                style
            );

            GUILayout.Label(
                "Brake: " +
                inputManager.Brake.ToString("F3"),
                style
            );

            GUILayout.Label(
                "Reverse: " +
                inputManager.Reverse.ToString("F3"),
                style
            );
        }
        else
        {
            GUILayout.Label(
                "CarInputManager NOT FOUND",
                style
            );
        }

        GUILayout.Space(10);

        if (carController != null)
        {
            GUILayout.Label(
                "Car Controller enabled: " +
                carController.isActiveAndEnabled,
                style
            );

            GUILayout.Label(
                "Speed: " +
                carController.CurrentSpeedKmh.ToString("F1") +
                " km/h",
                style
            );
        }

        GUILayout.Space(10);

        GUILayout.Label("F4 - Hide / Show", style);

        GUILayout.EndArea();
    }
}
