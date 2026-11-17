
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

    [Header("Drive Settings - 4WD")]
    [SerializeField] private float maxForwardSpeed = 15f;
    [SerializeField] private float maxReverseSpeed = 4f;
    [SerializeField] private float motorTorque = 400f;
    [SerializeField] private float brakeTorque = 2500f;
    [SerializeField] private float reverseTorque = 250f;

    [Header("Throttle Response")]
    [SerializeField] private float throttleIncreaseRate = 3f;
    [SerializeField] private float throttleReleaseRate = 5f;

    [Header("Coasting and Engine Braking")]
    [SerializeField] private float engineBrakingTorque = 120f;
    [SerializeField] private float rollingResistanceTorque = 25f;

    [Header("Steering")]
    [SerializeField] private float maxSteeringAngle = 20f;
    [SerializeField] private float steeringSpeed = 5f;
    [SerializeField] private float highSpeedSteeringReduction = 0.5f;

    [Header("Anti-Roll Bar")]
    [SerializeField] private float frontAntiRoll = 2500f;
    [SerializeField] private float rearAntiRoll = 2500f;

    [Header("Input")]
    [SerializeField] private InputControllerReader inputControllerReader;
    [SerializeField] private bool useKeyboard = false;

    [Header("Rigidbody")]
    [SerializeField]
    private Vector3 centerOfMass =
        new Vector3(-1.987f, -0.5f, 1.35f);

    [Header("Braking")]
    [SerializeField] private float directionChangeSpeedThreshold = 0.5f;

    [Header("Finish Braking")]
    [SerializeField] private float finishBrakeTorque = 3500f;

    private Rigidbody rb;

    private float throttle;
    private float currentThrottle;
    private float brake;
    private float reverse;
    private float steering;

    private float currentSteeringAngle;

    private bool finishBraking;
    private bool finishBrakingComplete;
    private float finishBrakingDuration = 2f;
    private float finishBrakingElapsed;

    public bool FinishBrakingComplete
    {
        get { return finishBrakingComplete; }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.mass = 1200f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.centerOfMass = centerOfMass;
    }

    private void Update()
    {
        // ѕосле финиша переключение управлени€ запрещено.
        if (finishBraking)
            return;

        if (Input.GetKeyDown(KeyCode.F1))
        {
            useKeyboard = true;
            Debug.Log("”правление: клавиатура");
        }

        if (Input.GetKeyDown(KeyCode.F2))
        {
            if (inputControllerReader == null)
            {
                Debug.LogWarning("InputControllerReader не назначен!");
            }
            else
            {
                useKeyboard = false;
                Debug.Log("”правление: Logitech G29");
            }
        }
    }

    private void FixedUpdate()
    {
        if (frontLeftWheel == null ||
            frontRightWheel == null ||
            rearLeftWheel == null ||
            rearRightWheel == null)
        {
            Debug.LogError("Ќе все WheelCollider назначены!");
            return;
        }

        // —пециальный режим остановки после финиша.
        // ¬ этом режиме ввод игрока вообще не считываетс€.
        if (finishBraking)
        {
            UpdateFinishBraking();

            ApplyAntiRollBar();

            if (finishBrakingComplete)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            UpdateWheelModels();
            return;
        }

        ReadInput();
        UpdateThrottle();

        float speed = Vector3.Dot(
            rb.linearVelocity,
            transform.forward
        );

        float absoluteSpeed = Mathf.Abs(speed);

        UpdateSteering(absoluteSpeed);
        UpdateDrive(speed);

        ApplyAntiRollBar();
        UpdateWheelModels();
    }

    // FINISH BRAKING

    public void StartFinishBraking(float duration)
    {
        if (finishBraking)
            return;

        finishBraking = true;
        finishBrakingComplete = false;

        finishBrakingDuration = Mathf.Max(0.1f, duration);
        finishBrakingElapsed = 0f;

        // —брасываем ранее накопленные команды управлени€.
        throttle = 0f;
        currentThrottle = 0f;
        brake = 0f;
        reverse = 0f;
        steering = 0f;

        ApplyTorque(0f);

        Debug.Log("CarController: начата принудительна€ остановка после финиша.");
    }

    private void UpdateFinishBraking()
    {
        finishBrakingElapsed += Time.fixedDeltaTime;

        float progress = Mathf.Clamp01(
            finishBrakingElapsed / finishBrakingDuration
        );

        // ѕлавно увеличиваем тормозное усилие.
        float currentFinishBrake = Mathf.Lerp(
            0f,
            finishBrakeTorque,
            progress
        );

        ApplyTorque(0f);
        ApplyBrake(currentFinishBrake);

        // ѕостепенно возвращаем передние колЄса пр€мо.
        currentSteeringAngle = Mathf.MoveTowards(
            currentSteeringAngle,
            0f,
            steeringSpeed * maxSteeringAngle * Time.fixedDeltaTime
        );

        frontLeftWheel.steerAngle = currentSteeringAngle;
        frontRightWheel.steerAngle = currentSteeringAngle;

        // „ерез заданное врем€ полностью останавливаем машину.
        if (finishBrakingElapsed >= finishBrakingDuration)
        {
            finishBrakingComplete = true;

            ApplyTorque(0f);
            ApplyBrake(finishBrakeTorque);

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            Debug.Log("CarController: машина полностью остановлена.");
        }
    }

    // INPUT

    private void ReadInput()
    {
        if (!useKeyboard && inputControllerReader != null)
        {
            steering = inputControllerReader.Steering;
            throttle = inputControllerReader.Throttle;
            brake = inputControllerReader.Brake;
            reverse = inputControllerReader.Clutch;
        }
        else
        {
            steering = Input.GetAxis("Horizontal");

            throttle = Mathf.Clamp01(
                Input.GetAxis("Vertical")
            );

            brake = Mathf.Clamp01(
                -Input.GetAxis("Vertical")
            );

            reverse = Input.GetKey(KeyCode.Q) ? 1f : 0f;
        }

        steering = Mathf.Clamp(steering, -1f, 1f);
        throttle = Mathf.Clamp01(throttle);
        brake = Mathf.Clamp01(brake);
        reverse = Mathf.Clamp01(reverse);
    }

    // SMOOTH THROTTLE

    private void UpdateThrottle()
    {
        float targetThrottle = throttle;

        if (brake > 0.01f || reverse > 0.01f)
        {
            targetThrottle = 0f;
        }

        float changeRate;

        if (targetThrottle > currentThrottle)
        {
            changeRate = throttleIncreaseRate;
        }
        else
        {
            changeRate = throttleReleaseRate;
        }

        currentThrottle = Mathf.MoveTowards(
            currentThrottle,
            targetThrottle,
            changeRate * Time.fixedDeltaTime
        );
    }

    // STEERING

    private void UpdateSteering(float speed)
    {
        float speedFactor = Mathf.InverseLerp(
            0f,
            maxForwardSpeed,
            speed
        );

        float steeringFactor = Mathf.Lerp(
            1f,
            highSpeedSteeringReduction,
            speedFactor
        );

        float targetAngle =
            steering * maxSteeringAngle * steeringFactor;

        currentSteeringAngle = Mathf.MoveTowards(
            currentSteeringAngle,
            targetAngle,
            steeringSpeed * maxSteeringAngle * Time.fixedDeltaTime
        );

        frontLeftWheel.steerAngle = currentSteeringAngle;
        frontRightWheel.steerAngle = currentSteeringAngle;
    }

    // DRIVE

    private void UpdateDrive(float speed)
    {
        float torque = 0f;
        float currentBrakeTorque = 0f;

        float absoluteSpeed = Mathf.Abs(speed);

        if (brake > 0.01f)
        {
            currentBrakeTorque = brakeTorque * brake;
        }
        else if (reverse > 0.01f)
        {
            if (speed > directionChangeSpeedThreshold)
            {
                currentBrakeTorque = brakeTorque * reverse;
            }
            else if (speed > -maxReverseSpeed)
            {
                torque = -reverseTorque * reverse;
            }
        }
        else if (currentThrottle > 0.01f)
        {
            if (speed < -directionChangeSpeedThreshold)
            {
                currentBrakeTorque = brakeTorque * currentThrottle;
            }
            else if (speed < maxForwardSpeed)
            {
                torque = motorTorque * currentThrottle;
            }
        }
        else
        {
            if (absoluteSpeed > 0.15f)
            {
                float speedFactor = Mathf.Clamp01(
                    absoluteSpeed / maxForwardSpeed
                );

                float resistanceTorque =
                    (engineBrakingTorque + rollingResistanceTorque)
                    * speedFactor;

                if (speed > 0f)
                    torque = -resistanceTorque;
                else
                    torque = resistanceTorque;
            }
        }

        ApplyTorque(torque);
        ApplyBrake(currentBrakeTorque);
    }

    // 4WD MOTOR TORQUE

    private void ApplyTorque(float torque)
    {
        frontLeftWheel.motorTorque = torque;
        frontRightWheel.motorTorque = torque;

        rearLeftWheel.motorTorque = torque;
        rearRightWheel.motorTorque = torque;
    }

    // BRAKES

    private void ApplyBrake(float torque)
    {
        frontLeftWheel.brakeTorque = torque;
        frontRightWheel.brakeTorque = torque;

        rearLeftWheel.brakeTorque = torque;
        rearRightWheel.brakeTorque = torque;
    }

    // ANTI-ROLL BAR

    private void ApplyAntiRollBar()
    {
        ApplyAntiRoll(
            frontLeftWheel,
            frontRightWheel,
            frontAntiRoll
        );

        ApplyAntiRoll(
            rearLeftWheel,
            rearRightWheel,
            rearAntiRoll
        );
    }

    private void ApplyAntiRoll(
        WheelCollider leftWheel,
        WheelCollider rightWheel,
        float antiRollForce)
    {
        WheelHit hit;

        float leftTravel = 1f;
        float rightTravel = 1f;

        bool leftGrounded = leftWheel.GetGroundHit(out hit);

        if (leftGrounded)
        {
            leftTravel = GetSuspensionTravel(leftWheel, hit);
        }

        bool rightGrounded = rightWheel.GetGroundHit(out hit);

        if (rightGrounded)
        {
            rightTravel = GetSuspensionTravel(rightWheel, hit);
        }

        float antiRoll =
            (leftTravel - rightTravel) * antiRollForce;

        if (leftGrounded)
        {
            rb.AddForceAtPosition(
                leftWheel.transform.up * -antiRoll,
                leftWheel.transform.position
            );
        }

        if (rightGrounded)
        {
            rb.AddForceAtPosition(
                rightWheel.transform.up * antiRoll,
                rightWheel.transform.position
            );
        }
    }

    private float GetSuspensionTravel(
        WheelCollider wheel,
        WheelHit hit)
    {
        Vector3 localHitPoint =
            wheel.transform.InverseTransformPoint(hit.point);

        float suspensionDistance = wheel.suspensionDistance;

        if (suspensionDistance <= 0.001f)
            return 0f;

        float travel =
            (-localHitPoint.y - wheel.radius) /
            suspensionDistance;

        return Mathf.Clamp01(travel);
    }

    // WHEEL MODELS

    private void UpdateWheelModels()
    {
        UpdateWheelModel(frontLeftWheel, frontLeftModel);
        UpdateWheelModel(frontRightWheel, frontRightModel);

        UpdateWheelModel(rearLeftWheel, rearLeftModel);
        UpdateWheelModel(rearRightWheel, rearRightModel);
    }

    private void UpdateWheelModel(
        WheelCollider wheelCollider,
        Transform wheelModel)
    {
        if (wheelCollider == null || wheelModel == null)
            return;

        Vector3 position;
        Quaternion rotation;

        wheelCollider.GetWorldPose(
            out position,
            out rotation
        );

        wheelModel.position = position;
        wheelModel.rotation = rotation;
    }
}
