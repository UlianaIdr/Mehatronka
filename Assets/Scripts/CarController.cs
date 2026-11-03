
using UnityEngine;
using LogitechG29.Sample.Input;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Wheel Colliders")]
    [SerializeField] private WheelCollider frontLeftWheel;
    [SerializeField] private WheelCollider frontRightWheel;
    [SerializeField] private WheelCollider rearLeftWheel;
    [SerializeField] private WheelCollider rearRightWheel;

    [Header("Wheel Models")]
    [SerializeField] private Transform frontLeftModel;
    [SerializeField] private Transform frontRightModel;
    [SerializeField] private Transform rearLeftModel;
    [SerializeField] private Transform rearRightModel;

    [Header("Скорость")]
    [SerializeField] private float maxForwardSpeed = 15f;
    [SerializeField] private float maxReverseSpeed = 4f;

    [Header("Разгон и замедление")]
    [SerializeField] private float acceleration = 4f;
    [SerializeField] private float brakeAcceleration = 10f;
    [SerializeField] private float rollingResistance = 1.2f;
    [SerializeField] private float reverseAcceleration = 2f;

    [Header("Рулевое управление")]
    [SerializeField] private float turnSpeed = 65f;
    [SerializeField] private float lateralGrip = 8f;
    [SerializeField] private float maxSteeringAngle = 30f;

    [Header("Визуальные колёса")]
    [SerializeField] private float visualWheelRadius = 0.35f;

    [Header("Ввод")]
    [SerializeField] private InputControllerReader inputControllerReader;
    [SerializeField] private bool useKeyboard = true;

    private Rigidbody rb;

    private float throttle;
    private float brake;
    private float steering;

    private float wheelRotationAngle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints |= RigidbodyConstraints.FreezeRotationX;
        rb.constraints |= RigidbodyConstraints.FreezeRotationZ;

        // Отключаем физику WheelCollider,
        // поскольку движение рассчитывается через Rigidbody.
        SetWheelCollidersEnabled(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
        {
            useKeyboard = true;
            Debug.Log("Управление переключено на клавиатуру");
        }

        if (Input.GetKeyDown(KeyCode.F2))
        {
            if (inputControllerReader == null)
            {
                Debug.LogWarning("InputControllerReader не назначен!");
                return;
            }

            useKeyboard = false;
            Debug.Log("Управление переключено на Logitech G29");
        }
    }

    private void FixedUpdate()
    {
        ReadInput();

        if (rb.isKinematic)
            return;

        float dt = Time.fixedDeltaTime;
        Vector3 velocity = rb.linearVelocity;

        float forwardSpeed =
            Vector3.Dot(velocity, transform.forward);

        if (throttle > 0.01f)
        {
            // Разгоняемся, но не превышаем максимальную скорость.
            forwardSpeed = Mathf.Min(
                forwardSpeed + acceleration * throttle * dt,
                maxForwardSpeed
            );
        }
        else if (brake > 0.01f)
        {
            // При движении вперёд сначала тормозим.
            if (forwardSpeed > 0.1f)
            {
                forwardSpeed = Mathf.MoveTowards(
                    forwardSpeed,
                    0f,
                    brakeAcceleration * brake * dt
                );
            }
            else
            {
                // После остановки можно двигаться назад.
                forwardSpeed = Mathf.MoveTowards(
                    forwardSpeed,
                    -maxReverseSpeed * brake,
                    reverseAcceleration * brake * dt
                );
            }
        }
        else
        {
            // Без газа машина постепенно замедляется.
            forwardSpeed = Mathf.MoveTowards(
                forwardSpeed,
                0f,
                rollingResistance * dt
            );
        }

        // Уменьшаем боковое скольжение.
        float lateralSpeed =
            Vector3.Dot(velocity, transform.right);

        lateralSpeed = Mathf.MoveTowards(
            lateralSpeed,
            0f,
            lateralGrip * dt
        );

        Vector3 newVelocity =
            transform.forward * forwardSpeed +
            transform.right * lateralSpeed;

        // Сохраняем вертикальное движение.
        newVelocity.y = velocity.y;
        rb.linearVelocity = newVelocity;

        if (throttle > 0.01f)
        {
            Debug.Log(
                $"Газ: {throttle:F2} | " +
                $"Скорость: {rb.linearVelocity.magnitude:F2} м/с | " +
                $"Скорость вперёд: {forwardSpeed:F2} м/с"
            );
        }

        // Поворот машины.
        float speedFactor =
            Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 5f);

        if (Mathf.Abs(forwardSpeed) > 0.2f)
        {
            float direction = Mathf.Sign(forwardSpeed);

            float turn =
                steering * turnSpeed * speedFactor * direction * dt;

            rb.MoveRotation(
                rb.rotation * Quaternion.Euler(0f, turn, 0f)
            );
        }

        // Вращение визуальных колёс.
        wheelRotationAngle +=
            (forwardSpeed / Mathf.Max(visualWheelRadius, 0.01f))
            * Mathf.Rad2Deg * dt;

        UpdateWheelModels(forwardSpeed);
    }

    private void ReadInput()
    {
        if (!useKeyboard && inputControllerReader != null)
        {
            steering = inputControllerReader.Steering;
            throttle = inputControllerReader.Throttle;
            brake = inputControllerReader.Brake;
        }
        else
        {
            steering = Input.GetAxis("Horizontal");

            float vertical = Input.GetAxis("Vertical");

            throttle = Mathf.Clamp01(vertical);
            brake = Mathf.Clamp01(-vertical);
        }

        steering = Mathf.Clamp(steering, -1f, 1f);
        throttle = Mathf.Clamp01(throttle);
        brake = Mathf.Clamp01(brake);
    }

    private void UpdateWheelModels(float forwardSpeed)
    {
        UpdateWheelModel(
            frontLeftWheel,
            frontLeftModel,
            true,
            forwardSpeed
        );

        UpdateWheelModel(
            frontRightWheel,
            frontRightModel,
            true,
            forwardSpeed
        );

        UpdateWheelModel(
            rearLeftWheel,
            rearLeftModel,
            false,
            forwardSpeed
        );

        UpdateWheelModel(
            rearRightWheel,
            rearRightModel,
            false,
            forwardSpeed
        );
    }

    private void UpdateWheelModel(
        WheelCollider wheel,
        Transform model,
        bool isFrontWheel,
        float forwardSpeed)
    {
        if (wheel == null || model == null)
            return;

        // Положение колеса относительно автомобиля.
        model.position = transform.TransformPoint(
            wheel.transform.localPosition
        );

        // Передние колёса поворачиваются вместе с рулём.
        float steerAngle = isFrontWheel
            ? steering * maxSteeringAngle
            : 0f;

        // Поворот вокруг оси колеса.
        // Предполагается, что локальная ось вращения модели — X.
        float rotationSign = wheel.transform.localPosition.x < 0f
            ? -1f
            : 1f;

        Quaternion steeringRotation = Quaternion.Euler(
            0f,
            steerAngle,
            0f
        );

        Quaternion spinRotation = Quaternion.AngleAxis(
            wheelRotationAngle * rotationSign,
            Vector3.right
        );

        model.rotation =
            transform.rotation * steeringRotation * spinRotation;
    }

    private void SetWheelCollidersEnabled(bool enabledState)
    {
        if (frontLeftWheel != null)
            frontLeftWheel.enabled = enabledState;

        if (frontRightWheel != null)
            frontRightWheel.enabled = enabledState;

        if (rearLeftWheel != null)
            rearLeftWheel.enabled = enabledState;

        if (rearRightWheel != null)
            rearRightWheel.enabled = enabledState;
    }
}
