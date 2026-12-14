
using UnityEngine;

public class CarInteriorAnimation : MonoBehaviour
{
    [Header("Input Manager")]
    [SerializeField] private CarInputManager inputManager;

    [Header("Interior Objects")]
    [SerializeField] private Transform steeringWheel;
    [SerializeField] private Transform gasPedal;
    [SerializeField] private Transform brakePedal;

    [Header("Steering Wheel Settings")]
    [SerializeField]
    private Vector3 steeringAxis =
        Vector3.forward;

    [SerializeField] private float maxSteeringRotation = 450f;
    [SerializeField] private bool invertSteering = false;
    [SerializeField] private float steeringSmooth = 15f;

    [Header("Gas Pedal Settings")]
    [SerializeField]
    private Vector3 gasPedalAxis =
        Vector3.right;

    [SerializeField] private float gasPedalRotation = 25f;
    [SerializeField] private bool invertGasPedal = false;

    [Header("Brake Pedal Settings")]
    [SerializeField]
    private Vector3 brakePedalAxis =
        Vector3.right;

    [SerializeField] private float brakePedalRotation = 20f;
    [SerializeField] private bool invertBrakePedal = false;

    [Header("Animation Settings")]
    [SerializeField] private float pedalSmooth = 20f;

    [Header("Keyboard Testing")]
    [SerializeField] private bool enableKeyboardTesting = false;

    private Quaternion steeringStartRotation;
    private Quaternion gasStartRotation;
    private Quaternion brakeStartRotation;

    private float currentSteering;
    private float currentGas;
    private float currentBrake;

    private void Awake()
    {
        if (inputManager == null)
        {
            inputManager = GetComponentInParent<CarInputManager>();
        }

        if (steeringWheel != null)
        {
            steeringStartRotation = steeringWheel.localRotation;
        }

        if (gasPedal != null)
        {
            gasStartRotation = gasPedal.localRotation;
        }

        if (brakePedal != null)
        {
            brakeStartRotation = brakePedal.localRotation;
        }
    }

    private void LateUpdate()
    {
        float steeringInput = 0f;
        float gasInput = 0f;
        float brakeInput = 0f;

        if (inputManager != null)
        {
            steeringInput = inputManager.Steering;
            gasInput = inputManager.Throttle;
            brakeInput = inputManager.Brake;
        }

        if (enableKeyboardTesting)
        {
            steeringInput = 0f;
            gasInput = 0f;
            brakeInput = 0f;

            if (Input.GetKey(KeyCode.A))
                steeringInput -= 1f;

            if (Input.GetKey(KeyCode.D))
                steeringInput += 1f;

            if (Input.GetKey(KeyCode.W))
                gasInput = 1f;

            if (Input.GetKey(KeyCode.S))
                brakeInput = 1f;
        }

        UpdateSteeringWheel(steeringInput);
        UpdateGasPedal(gasInput);
        UpdateBrakePedal(brakeInput);
    }

    private void UpdateSteeringWheel(float input)
    {
        if (steeringWheel == null)
            return;

        input = Mathf.Clamp(input, -1f, 1f);

        float direction = invertSteering ? -1f : 1f;

        if (!enableKeyboardTesting && MOZA.MozaWheelInput.IsConnected)
        {
            // The driving axis includes sensitivity and dead zone. Use shaft degrees instead.
            float angle = MOZA.MozaWheelInput.SteeringAngleDegrees;
            if (float.IsNaN(angle) || float.IsInfinity(angle) || angle == 0f)
            {
                // The SDK reports zero degrees when only the normalized axis is available.
                float range = MOZA.MozaWheelInput.SteeringRangeDegrees;
                angle = MOZA.MozaWheelInput.Steering *
                    (range > 0f ? range * 0.5f : maxSteeringRotation);
            }
            currentSteering = angle * direction;
        }
        else
        {
            currentSteering = Mathf.Lerp(currentSteering,
                input * maxSteeringRotation * direction,
                1f - Mathf.Exp(-steeringSmooth * Time.deltaTime));
        }

        steeringWheel.localRotation =
            steeringStartRotation *
            Quaternion.AngleAxis(
                currentSteering,
                steeringAxis.normalized
            );
    }

    private void UpdateGasPedal(float input)
    {
        if (gasPedal == null)
            return;

        input = Mathf.Clamp01(input);

        float direction = invertGasPedal ? -1f : 1f;

        float targetAngle =
            input * gasPedalRotation * direction;

        currentGas = Mathf.Lerp(
            currentGas,
            targetAngle,
            1f - Mathf.Exp(-pedalSmooth * Time.deltaTime)
        );

        gasPedal.localRotation =
            gasStartRotation *
            Quaternion.AngleAxis(
                currentGas,
                gasPedalAxis.normalized
            );
    }

    private void UpdateBrakePedal(float input)
    {
        if (brakePedal == null)
            return;

        input = Mathf.Clamp01(input);

        float direction = invertBrakePedal ? -1f : 1f;

        float targetAngle =
            input * brakePedalRotation * direction;

        currentBrake = Mathf.Lerp(
            currentBrake,
            targetAngle,
            1f - Mathf.Exp(-pedalSmooth * Time.deltaTime)
        );

        brakePedal.localRotation =
            brakeStartRotation *
            Quaternion.AngleAxis(
                currentBrake,
                brakePedalAxis.normalized
            );
    }
}
