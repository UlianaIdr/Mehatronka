
using System;
using UnityEngine;
using Bhaptics.SDK2;

[RequireComponent(typeof(Rigidbody))]
public sealed class VestHaptics : MonoBehaviour
{
    [Header("General Settings")]
    [SerializeField] private bool enableHaptics = true;

    [SerializeField, Range(0f, 1f)]
    private float intensity = 0.4f;

    [Header("Haptic Events")]
    [SerializeField] private string carCollision = "car_collision";
    [SerializeField] private string ghostCollision = "ghost_collision";
    [SerializeField] private string acceleration = "acceleration";
    [SerializeField] private string braking = "braking";
    [SerializeField] private string sharpTurn = "sharp_turn";
    [SerializeField] private string roadBump = "road_bump";
    [SerializeField] private string raceFinish = "race_finish";

    [Header("Collision Settings")]
    [SerializeField] private float minCollisionSpeed = 1.8f;
    [SerializeField] private float maxCollisionSpeed = 13f;
    [SerializeField] private string ghostTag = "GhostCar";

    [Header("Acceleration Settings")]
    [SerializeField] private float accelerationThreshold = 2.5f;
    [SerializeField] private float brakingThreshold = 3.5f;

    [Header("Turn Settings")]
    [SerializeField] private float minTurnSpeed = 4f;
    [SerializeField] private float turnThreshold = 0.55f;

    [Header("Road Bump Settings")]
    [SerializeField] private float bumpThreshold = 12f;
    [SerializeField] private float minBumpSpeed = 2f;

    [Header("Testing")]
    [SerializeField] private bool enableKeyboardTesting = false;
    [SerializeField] private bool debugLogs = true;

    private Rigidbody rb;
    private WheelCollider[] wheels;

    private Vector3 previousVelocity;
    private Vector3 filteredAcceleration;

    private bool raceActive;
    private bool hasVelocitySample;
    private bool applicationPaused;

    private float nextAllowedTime;
    private float nextOutputRetry;

    private int currentRequest = -1;
    private int currentPriority;

    public bool RaceActive => raceActive;

    private bool CanRun =>
        enableHaptics &&
        isActiveAndEnabled &&
        Application.isFocused &&
        !applicationPaused &&
        Time.timeScale > 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        wheels = GetComponentsInChildren<WheelCollider>(true);
    }

    private void Update()
    {
        if (!CanRun)
        {
            StopCurrent();
            hasVelocitySample = false;
            return;
        }

        if (enableKeyboardTesting)
            HandleKeyboardTesting();
    }

    private void FixedUpdate()
    {
        if (!CanRun || !raceActive)
        {
            hasVelocitySample = false;
            return;
        }

        Vector3 velocity = rb.linearVelocity;

        if (!hasVelocitySample)
        {
            previousVelocity = velocity;
            filteredAcceleration = Vector3.zero;
            hasVelocitySample = true;
            return;
        }

        Vector3 worldAcceleration =
            (velocity - previousVelocity) /
            Mathf.Max(Time.fixedDeltaTime, 0.001f);

        previousVelocity = velocity;

        Vector3 localAcceleration =
            transform.InverseTransformDirection(worldAcceleration);

        Vector3 localVelocity =
            transform.InverseTransformDirection(velocity);

        Vector3 localAngularVelocity =
            transform.InverseTransformDirection(rb.angularVelocity);

        filteredAcceleration = Vector3.Lerp(
            filteredAcceleration,
            localAcceleration,
            1f - Mathf.Exp(-8f * Time.fixedDeltaTime)
        );

        float forwardSpeed = localVelocity.z;
        float speed = Mathf.Abs(forwardSpeed);

        if (speed >= minBumpSpeed &&
            Mathf.Abs(worldAcceleration.y) >= bumpThreshold &&
            HasGroundedWheel())
        {
            PlayRoadBump(Mathf.Abs(worldAcceleration.y));
            return;
        }

        if (forwardSpeed > 0.5f &&
            filteredAcceleration.z <= -brakingThreshold)
        {
            PlayBraking(-filteredAcceleration.z);
            return;
        }

        if (forwardSpeed >= 0f &&
            filteredAcceleration.z >= accelerationThreshold)
        {
            PlayAcceleration(filteredAcceleration.z);
            return;
        }

        if (speed >= minTurnSpeed &&
            Mathf.Abs(localAngularVelocity.y) >= turnThreshold)
        {
            PlaySharpTurn(localAngularVelocity.y);
        }
    }

    private bool HasGroundedWheel()
    {
        foreach (WheelCollider wheel in wheels)
        {
            if (wheel != null && wheel.isGrounded)
                return true;
        }

        return false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!CanRun || !raceActive)
            return;

        float impactSpeed = 0f;
        Vector3 impactDirection = Vector3.zero;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);

            Vector3 localNormal =
                transform.InverseTransformDirection(contact.normal);

            if (Mathf.Abs(localNormal.y) > 0.75f)
                continue;

            float normalSpeed = Mathf.Abs(
                Vector3.Dot(
                    collision.relativeVelocity,
                    contact.normal
                )
            );

            if (normalSpeed <= impactSpeed)
                continue;

            impactSpeed = normalSpeed;
            impactDirection = -localNormal;
        }

        if (impactSpeed < minCollisionSpeed)
            return;

        float strength = Mathf.Lerp(
            0.3f,
            1f,
            Mathf.InverseLerp(
                minCollisionSpeed,
                maxCollisionSpeed,
                impactSpeed
            )
        );

        float angle = Mathf.Repeat(
            Mathf.Atan2(
                -impactDirection.x,
                impactDirection.z
            ) * Mathf.Rad2Deg,
            360f
        );

        PlayEffect(
            carCollision,
            strength,
            1f,
            angle,
            0.5f,
            3
        );
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!CanRun || !raceActive)
            return;

        if (other.gameObject.tag == ghostTag)
        {
            PlayGhostCollision();
        }
    }

    public void PlayGhostCollision()
    {
        if (!raceActive)
            return;

        PlayEffect(
            ghostCollision,
            0.65f,
            1f,
            0f,
            0.8f,
            3
        );
    }

    private void PlayAcceleration(float value)
    {
        float strength = Mathf.Lerp(
            0.25f,
            0.5f,
            Mathf.InverseLerp(
                accelerationThreshold,
                8f,
                value
            )
        );

        PlayEffect(
            acceleration,
            strength,
            1f,
            0f,
            0.7f,
            1
        );
    }

    private void PlayBraking(float value)
    {
        float strength = Mathf.Lerp(
            0.3f,
            0.65f,
            Mathf.InverseLerp(
                brakingThreshold,
                10f,
                value
            )
        );

        PlayEffect(
            braking,
            strength,
            1f,
            0f,
            0.65f,
            1
        );
    }

    private void PlaySharpTurn(float angularSpeed)
    {
        float angle = angularSpeed > 0f
            ? 270f
            : 90f;

        float strength = Mathf.Lerp(
            0.25f,
            0.5f,
            Mathf.InverseLerp(
                turnThreshold,
                1.5f,
                Mathf.Abs(angularSpeed)
            )
        );

        PlayEffect(
            sharpTurn,
            strength,
            1f,
            angle,
            0.65f,
            1
        );
    }

    private void PlayRoadBump(float value)
    {
        float strength = Mathf.Lerp(
            0.2f,
            0.45f,
            Mathf.InverseLerp(
                bumpThreshold,
                35f,
                value
            )
        );

        PlayEffect(
            roadBump,
            strength,
            1f,
            0f,
            0.4f,
            2
        );
    }

    public void BeginRace()
    {
        StopCurrent();

        raceActive = true;
        hasVelocitySample = false;
        filteredAcceleration = Vector3.zero;

        nextAllowedTime = 0f;
        currentPriority = 0;
    }

    public void FinishRace()
    {
        if (!raceActive)
            return;

        raceActive = false;
        hasVelocitySample = false;

        StopCurrent();

        nextAllowedTime = 0f;
        currentPriority = 0;

        PlayEffect(
            raceFinish,
            0.65f,
            1f,
            0f,
            1.5f,
            4
        );
    }

    public void CancelRace()
    {
        raceActive = false;
        hasVelocitySample = false;

        StopCurrent();

        nextAllowedTime = 0f;
        currentPriority = 0;
    }

    private void PlayEffect(
        string eventId,
        float strength,
        float duration,
        float angle,
        float cooldown,
        int priority
    )
    {
        if (!CanRun ||
            intensity <= 0f ||
            string.IsNullOrWhiteSpace(eventId))
        {
            return;
        }

        float now = Time.unscaledTime;

        if (now < nextAllowedTime &&
            priority <= currentPriority)
        {
            return;
        }

        nextAllowedTime = now + cooldown;
        currentPriority = priority;

        float finalIntensity =
            Mathf.Clamp01(intensity * strength);

        if (debugLogs)
        {
            Debug.Log(
                "bHaptics: " + eventId +
                " | Intensity: " +
                finalIntensity.ToString("F2") +
                " | Angle: " +
                angle.ToString("F0"),
                this
            );
        }

        if (now < nextOutputRetry)
            return;

        try
        {
            if (!BhapticsSDK2.IsInitialized)
                return;

            if (!BhapticsLibrary.IsConnect(PositionType.Vest))
                return;

            StopCurrent();

            currentRequest = BhapticsLibrary.PlayParam(
                eventId,
                finalIntensity,
                duration,
                angle
            );

            if (currentRequest < 0 && debugLogs)
            {
                Debug.LogWarning(
                    "bHaptics: Playback request failed: " +
                    eventId,
                    this
                );
            }
        }
        catch (Exception exception)
        {
            nextOutputRetry = now + 2f;

            Debug.LogWarning(
                "bHaptics: " + exception.Message,
                this
            );
        }
    }

    private void StopCurrent()
    {
        if (currentRequest < 0)
            return;

        int request = currentRequest;
        currentRequest = -1;

        try
        {
            if (BhapticsSDK2.IsInitialized)
                BhapticsLibrary.StopInt(request);
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "bHaptics: Stop failed: " + exception.Message,
                this
            );
        }
    }

    private void HandleKeyboardTesting()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            PlayEffect(
                carCollision, 0.7f, 1f, 0f, 0.5f, 4
            );
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            PlayEffect(
                ghostCollision, 0.65f, 1f, 0f, 0.8f, 4
            );
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            PlayEffect(
                acceleration, 0.5f, 1f, 0f, 0.7f, 4
            );
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            PlayEffect(
                braking, 0.65f, 1f, 0f, 0.65f, 4
            );
        }
        else if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            PlayEffect(
                sharpTurn, 0.5f, 1f, 90f, 0.65f, 4
            );
        }
        else if (Input.GetKeyDown(KeyCode.Alpha6))
        {
            PlayEffect(
                roadBump, 0.45f, 1f, 0f, 0.4f, 4
            );
        }
        else if (Input.GetKeyDown(KeyCode.Alpha7))
        {
            PlayEffect(
                raceFinish, 0.65f, 1f, 0f, 1.5f, 4
            );
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            hasVelocitySample = false;
            StopCurrent();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;

        if (paused)
        {
            hasVelocitySample = false;
            StopCurrent();
        }
    }

    private void OnDisable()
    {
        CancelRace();
    }
}
