using UnityEngine;
using System;
using System.Collections;

[RequireComponent(typeof(Rigidbody), typeof(CarInputManager))]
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

    [Header("Movement")]
    [SerializeField] private float maxForwardSpeed = 15f;
    [SerializeField] private float maxReverseSpeed = 4f;
    [SerializeField] private float motorTorque = 400f;
    [SerializeField] private float reverseTorque = 250f;
    [SerializeField] private float brakeTorque = 2500f;

    [Header("Acceleration")]
    [SerializeField] private float throttleIncreaseRate = 3f;
    [SerializeField] private float throttleReleaseRate = 5f;
    [SerializeField] private float engineBrakingTorque = 120f;
    [SerializeField] private float rollingResistanceTorque = 25f;

    [Header("Steering")]
    [SerializeField] private float maxSteeringAngle = 20f;
    [SerializeField] private float steeringSpeed = 5f;
    [SerializeField] private float highSpeedSteeringReduction = 0.5f;
    [SerializeField] private bool invertSteering = false;

    [Header("Anti Roll")]
    [SerializeField] private float frontAntiroll = 2500f;
    [SerializeField] private float rearAntiroll = 2500f;

    [Header("Rigidbody")]
    [SerializeField] private float carMass = 1200f;
    [SerializeField] private Vector3 centerOfMass = new Vector3(-1.987f, -0.5f, 1.35f);

    [Header("Direction Switching")]
    [SerializeField] private float directionChangeSpeedThreshold = 0.5f;

    [Header("Finish Braking")]
    [SerializeField] private float finishBrakeTorque = 3500f;
    [SerializeField] private float finishBrakeDuration = 2f;

    private Rigidbody rb;
    private CarInputManager inputManager;

    private float steering;
    private float throttle;
    private float reverse;
    private float currentSteeringAngle;
    private float currentThrottle;

    private bool finishBraking;
    private Coroutine finishBrakeCoroutine;

    public event Action FinishBrakingComplete;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        inputManager = GetComponent<CarInputManager>();

        rb.mass = carMass;
        rb.centerOfMass = centerOfMass;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        rb.constraints = RigidbodyConstraints.None;
    }

    private void FixedUpdate()
    {
        ReadInput();

        float speed = rb.linearVelocity.magnitude * 3.6f;

        UpdateSteering(speed);
        UpdateMotor(speed);
        UpdateBrakes();
        ApplyAntiRoll(frontLeftWheel, frontRightWheel, frontAntiroll);
        ApplyAntiRoll(rearLeftWheel, rearRightWheel, rearAntiroll);
        UpdateWheelVisuals();
    }

    private void ReadInput()
    {
        steering = inputManager.Steering;
        throttle = inputManager.Throttle;
        reverse = inputManager.Reverse;

        steering = Mathf.Clamp(steering, -1f, 1f);
        throttle = Mathf.Clamp01(throttle);
        reverse = Mathf.Clamp01(reverse);
    }

    private void UpdateSteering(float speed)
    {
        float steeringFactor = Mathf.Lerp(
            1f,
            highSpeedSteeringReduction,
            Mathf.Clamp01(speed / 100f)
        );

        float direction = invertSteering ? -1f : 1f;

        float targetAngle = steering * direction *
                           maxSteeringAngle * steeringFactor;

        currentSteeringAngle = Mathf.MoveTowards(
            currentSteeringAngle,
            targetAngle,
            steeringSpeed * maxSteeringAngle * Time.fixedDeltaTime
        );

        frontLeftWheel.steerAngle = currentSteeringAngle;
        frontRightWheel.steerAngle = currentSteeringAngle;
    }

    private void UpdateMotor(float speed)
    {
        frontLeftWheel.motorTorque = 0f;
        frontRightWheel.motorTorque = 0f;
        rearLeftWheel.motorTorque = 0f;
        rearRightWheel.motorTorque = 0f;

        if (finishBraking)
        {
            currentThrottle = 0f;
            return;
        }

        bool movingForward = Vector3.Dot(rb.linearVelocity, transform.forward) > 0.1f;
        bool movingBackward = Vector3.Dot(rb.linearVelocity, transform.forward) < -0.1f;

        if (throttle > 0f)
        {
            if (movingBackward && rb.linearVelocity.magnitude > directionChangeSpeedThreshold)
            {
                currentThrottle = 0f;
                ApplyBrake(brakeTorque);
                return;
            }

            currentThrottle = Mathf.MoveTowards(
                currentThrottle,
                throttle,
                throttleIncreaseRate * Time.fixedDeltaTime
            );

            if (speed < maxForwardSpeed * 3.6f)
            {
                ApplyMotor(currentThrottle * motorTorque);
            }
        }
        else
        {
            currentThrottle = Mathf.MoveTowards(
                currentThrottle,
                0f,
                throttleReleaseRate * Time.fixedDeltaTime
            );

            ApplyEngineBraking();
        }

        if (reverse > 0f)
        {
            if (movingForward && rb.linearVelocity.magnitude > directionChangeSpeedThreshold)
            {
                ApplyBrake(brakeTorque);
                return;
            }

            currentThrottle = 0f;

            if (speed < maxReverseSpeed * 3.6f)
            {
                ApplyMotor(-reverse * reverseTorque);
            }
        }
    }

    private void UpdateBrakes()
    {
        if (finishBraking)
            return;

        if (throttle > 0f && reverse <= 0f)
        {
            SetBrakeTorque(0f);
        }
    }

    private void ApplyMotor(float torque)
    {
        frontLeftWheel.motorTorque = torque;
        frontRightWheel.motorTorque = torque;
        rearLeftWheel.motorTorque = torque;
        rearRightWheel.motorTorque = torque;
    }

    private void ApplyBrake(float torque)
    {
        SetBrakeTorque(torque);
        ApplyMotor(0f);
    }

    private void ApplyEngineBraking()
    {
        float torque = engineBrakingTorque + rollingResistanceTorque;
        SetBrakeTorque(torque);
    }

    private void SetBrakeTorque(float torque)
    {
        frontLeftWheel.brakeTorque = torque;
        frontRightWheel.brakeTorque = torque;
        rearLeftWheel.brakeTorque = torque;
        rearRightWheel.brakeTorque = torque;
    }

    private void ApplyAntiRoll(WheelCollider leftWheel, WheelCollider rightWheel, float antiRoll)
    {
        WheelHit hit;
        float travelLeft = 1f;
        float travelRight = 1f;

        bool groundedLeft = leftWheel.GetGroundHit(out hit);
        if (groundedLeft)
        {
            travelLeft = (-leftWheel.transform.InverseTransformPoint(hit.point).y
                          - leftWheel.radius) / leftWheel.suspensionDistance;
        }

        bool groundedRight = rightWheel.GetGroundHit(out hit);
        if (groundedRight)
        {
            travelRight = (-rightWheel.transform.InverseTransformPoint(hit.point).y
                           - rightWheel.radius) / rightWheel.suspensionDistance;
        }

        float antiRollForce = (travelLeft - travelRight) * antiRoll;

        if (groundedLeft)
            rb.AddForceAtPosition(leftWheel.transform.up * -antiRollForce,
                leftWheel.transform.position);

        if (groundedRight)
            rb.AddForceAtPosition(rightWheel.transform.up * antiRollForce,
                rightWheel.transform.position);
    }

    private void UpdateWheelVisuals()
    {
        UpdateWheel(frontLeftWheel, frontLeftModel);
        UpdateWheel(frontRightWheel, frontRightModel);
        UpdateWheel(rearLeftWheel, rearLeftModel);
        UpdateWheel(rearRightWheel, rearRightModel);
    }

    private void UpdateWheel(WheelCollider collider, Transform model)
    {
        if (collider == null || model == null)
            return;

        collider.GetWorldPose(out Vector3 position, out Quaternion rotation);
        model.position = position;
        model.rotation = rotation;
    }

    public void StartFinishBraking(float duration = -1f)
    {
        if (finishBrakeCoroutine != null)
            StopCoroutine(finishBrakeCoroutine);

        if (duration <= 0f)
            duration = finishBrakeDuration;

        finishBrakeCoroutine = StartCoroutine(FinishBrakeRoutine(duration));
    }

    private IEnumerator FinishBrakeRoutine(float duration)
    {
        finishBraking = true;
        currentThrottle = 0f;

        float timer = 0f;

        while (timer < duration)
        {
            ApplyBrake(finishBrakeTorque);
            timer += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        ApplyBrake(finishBrakeTorque);
        ApplyMotor(0f);

        finishBraking = false;
        finishBrakeCoroutine = null;

        FinishBrakingComplete?.Invoke();
    }
}