using _4DOF;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarTelemetryHandler : MonoBehaviour
{
    [Header("Машина")]
    [SerializeField] private Rigidbody body;
    [SerializeField] private Transform vehicleTransform;

    [Header("Сглаживание")]
    [Tooltip("Постоянная времени сглаживания, секунды")]
    [SerializeField] private float smoothing = 0.05f;

    [Tooltip("Время удержания пика вертикального удара")]
    [SerializeField] private float impactHold = 0.12f;

    [Header("Диагностика")]
    [SerializeField] private bool showDebugLogs = false;
    [SerializeField] private float debugInterval = 1f;

    private readonly MotionTelemetrySender sender =
        new MotionTelemetrySender();

    private Vector3 lastVelocity;
    private Vector3 smoothedAcceleration;

    private float yawRate;
    private float heave;
    private float holdTimer;
    private float debugTimer;

    private void Awake()
    {
        if (body == null)
            body = GetComponent<Rigidbody>();

        if (vehicleTransform == null)
            vehicleTransform = body.transform;
    }

    private void OnEnable()
    {
        if (body == null)
        {
            Debug.LogError(
                "CarTelemetryHandler: Rigidbody не назначен.",
                this);
            enabled = false;
            return;
        }

        lastVelocity = body.linearVelocity;

        smoothedAcceleration = Vector3.zero;
        yawRate = 0f;
        heave = 0f;
        holdTimer = 0f;

        sender.Start();

        if (showDebugLogs)
            Debug.Log("4DOF telemetry started.");
    }

    private void FixedUpdate()
    {
        if (body == null || vehicleTransform == null)
            return;

        float dt = Time.fixedDeltaTime;

        if (dt <= 0f)
            return;

        float smoothTime = Mathf.Max(smoothing, 0.001f);
        float k = 1f - Mathf.Exp(-dt / smoothTime);

        // 1. Рассчитываем ускорение машины
        Vector3 velocity = body.linearVelocity;

        Vector3 acceleration = vehicleTransform.InverseTransformDirection(
            (velocity - lastVelocity) / dt);

        lastVelocity = velocity;

        smoothedAcceleration = Vector3.Lerp(
            smoothedAcceleration,
            acceleration,
            k);

        // 2. Рассчитываем вертикальное ускорение (Heave)
        float vertical = Mathf.Clamp(acceleration.y, -20f, 20f);

        if (Mathf.Abs(vertical) >= Mathf.Abs(heave))
        {
            heave = vertical;
            holdTimer = impactHold;
        }
        else if (holdTimer > 0f)
        {
            holdTimer -= dt;
        }
        else
        {
            heave = Mathf.Lerp(heave, vertical, k);
        }

        // 3. Рассчитываем скорость вращения вокруг вертикальной оси
        Vector3 angular = vehicleTransform.InverseTransformDirection(
            body.angularVelocity);

        yawRate = Mathf.Lerp(
            yawRate,
            angular.y * Mathf.Rad2Deg,
            k);

        // 4. Получаем углы кузова
        Vector3 euler = vehicleTransform.eulerAngles;

        float pitch = Mathf.DeltaAngle(0f, euler.x);
        float roll = Mathf.DeltaAngle(0f, euler.z);

        // 5. Передаём шесть каналов в новый 4DOF отправитель
        // Порядок: Pitch, Roll, Yaw, Surge, Sway, Heave
        sender.Data.Set(
            pitch,
            roll,
            yawRate,
            smoothedAcceleration.z,
            smoothedAcceleration.x,
            heave
        );

        // 6. Диагностический вывод
        if (showDebugLogs)
        {
            debugTimer += dt;

            if (debugTimer >= debugInterval)
            {
                debugTimer = 0f;
                Debug.Log(sender.Data.ToString());
            }
        }
    }

    private void OnDisable()
    {
        sender.Stop();

        if (showDebugLogs)
            Debug.Log("4DOF telemetry stopped.");
    }

    private void OnDestroy()
    {
        sender.Dispose();
    }
}