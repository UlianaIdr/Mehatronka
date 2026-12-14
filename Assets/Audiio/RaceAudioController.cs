
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RaceAudioController : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource raceSignalsSource;
    [SerializeField] private AudioSource accelerationSource;
    [SerializeField] private AudioSource drivingSource;
    [SerializeField] private AudioSource collisionSource;

    [Header("Race Audio Clips")]
    [SerializeField] private AudioClip countdownClip;
    [SerializeField] private AudioClip raceStartClip;
    [SerializeField] private AudioClip raceFinishClip;

    [Header("Car Audio Clips")]
    [SerializeField] private AudioClip accelerationClip;
    [SerializeField] private AudioClip drivingClip;
    [SerializeField] private AudioClip collisionClip;

    [Header("Volume Settings")]
    [SerializeField, Range(0f, 1f)]
    private float raceVolume = 0.8f;

    [SerializeField, Range(0f, 1f)]
    private float accelerationVolume = 0.7f;

    [SerializeField, Range(0f, 1f)]
    private float drivingVolume = 0.5f;

    [SerializeField, Range(0f, 1f)]
    private float collisionVolume = 0.8f;

    [Header("Engine Settings")]
    [SerializeField] private float minPitch = 0.85f;
    [SerializeField] private float maxPitch = 1.3f;
    [SerializeField] private float maxPitchSpeedKmh = 54f;
    [SerializeField] private float volumeSmoothSpeed = 3f;
    [SerializeField] private float pitchSmoothSpeed = 3f;
    [SerializeField] private float accelerationThreshold = 0.2f;
    [SerializeField] private float fullAcceleration = 2f;

    [Header("Collision Settings")]
    [SerializeField] private float minCollisionSpeed = 1.5f;
    [SerializeField] private float maxCollisionSpeed = 10f;
    [SerializeField] private float collisionCooldown = 0.3f;

    private Rigidbody body;

    private bool drivingActive;
    private bool collisionActive;

    private float currentSpeed;
    private float lastSpeed;
    private float acceleration;
    private float nextCollisionTime;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();

        PrepareRace();
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        if (dt <= 0f)
            return;

        currentSpeed = GetSpeed();

        float rawAcceleration =
            (currentSpeed - lastSpeed) / dt;

        lastSpeed = currentSpeed;

        acceleration = Mathf.Lerp(
            acceleration,
            rawAcceleration,
            1f - Mathf.Exp(-6f * dt)
        );
    }

    private void Update()
    {
        UpdateEngineSounds();
    }

    public void PrepareRace()
    {
        drivingActive = false;
        collisionActive = false;

        currentSpeed = GetSpeed();
        lastSpeed = currentSpeed;
        acceleration = 0f;
        nextCollisionTime = 0f;

        StopSource(raceSignalsSource);
        StopSource(accelerationSource);
        StopSource(drivingSource);
        StopSource(collisionSource);

        if (accelerationSource != null)
            accelerationSource.volume = 0f;

        if (drivingSource != null)
            drivingSource.volume = 0f;
    }

    public void PlayCountdown()
    {
        PlaySound(
            raceSignalsSource,
            countdownClip,
            raceVolume
        );
    }

    public void PlayStart()
    {
        PlaySound(
            raceSignalsSource,
            raceStartClip,
            raceVolume
        );

        drivingActive = true;
        collisionActive = true;

        currentSpeed = GetSpeed();
        lastSpeed = currentSpeed;
        acceleration = 0f;

        StartLoop(accelerationSource, accelerationClip);
        StartLoop(drivingSource, drivingClip);
    }

    public void PlayFinish()
    {
        PlaySound(
            raceSignalsSource,
            raceFinishClip,
            raceVolume
        );

        collisionActive = false;
    }

    public void StopDriving()
    {
        drivingActive = false;
        collisionActive = false;
    }

    private void UpdateEngineSounds()
    {
        float speedKmh = currentSpeed * 3.6f;

        float speedFactor = Mathf.InverseLerp(
            0f,
            maxPitchSpeedKmh,
            speedKmh
        );

        float movingFactor = Mathf.InverseLerp(
            0.15f,
            3f,
            currentSpeed
        );

        float accelerationFactor = Mathf.InverseLerp(
            accelerationThreshold,
            fullAcceleration,
            acceleration
        );

        float targetPitch = Mathf.Lerp(
            minPitch,
            maxPitch,
            speedFactor
        );

        float targetDrivingVolume = 0f;
        float targetAccelerationVolume = 0f;

        if (drivingActive)
        {
            targetDrivingVolume =
                drivingVolume *
                movingFactor *
                (1f - accelerationFactor * 0.65f);

            targetAccelerationVolume =
                accelerationVolume *
                accelerationFactor *
                movingFactor;
        }

        UpdateLoop(
            drivingSource,
            targetDrivingVolume,
            targetPitch
        );

        UpdateLoop(
            accelerationSource,
            targetAccelerationVolume,
            targetPitch
        );
    }

    private void UpdateLoop(
        AudioSource source,
        float targetVolume,
        float targetPitch
    )
    {
        if (source == null)
            return;

        source.volume = Mathf.MoveTowards(
            source.volume,
            targetVolume,
            volumeSmoothSpeed * Time.deltaTime
        );

        source.pitch = Mathf.MoveTowards(
            source.pitch,
            targetPitch,
            pitchSmoothSpeed * Time.deltaTime
        );

        if (!drivingActive && source.volume <= 0.001f)
        {
            if (source.isPlaying)
                source.Stop();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collisionActive)
            return;

        if (Time.time < nextCollisionTime)
            return;

        float impactSpeed = 0f;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);

            Vector3 localNormal =
                transform.InverseTransformDirection(
                    contact.normal
                );

            if (Mathf.Abs(localNormal.y) > 0.7f)
                continue;

            float normalSpeed = Mathf.Abs(
                Vector3.Dot(
                    collision.relativeVelocity,
                    contact.normal
                )
            );

            impactSpeed = Mathf.Max(
                impactSpeed,
                normalSpeed
            );
        }

        if (impactSpeed < minCollisionSpeed)
            return;

        float impactFactor = Mathf.InverseLerp(
            minCollisionSpeed,
            maxCollisionSpeed,
            impactSpeed
        );

        float volume = collisionVolume *
            Mathf.Lerp(0.25f, 1f, impactFactor);

        PlaySound(
            collisionSource,
            collisionClip,
            volume
        );

        nextCollisionTime =
            Time.time + collisionCooldown;
    }

    private float GetSpeed()
    {
        if (body == null)
            return 0f;

        return Mathf.Abs(
            Vector3.Dot(
                body.linearVelocity,
                transform.forward
            )
        );
    }

    private void StartLoop(
        AudioSource source,
        AudioClip clip
    )
    {
        if (source == null || clip == null)
            return;

        source.Stop();

        source.clip = clip;
        source.loop = true;
        source.volume = 0f;
        source.pitch = minPitch;

        source.Play();
    }

    private void PlaySound(
        AudioSource source,
        AudioClip clip,
        float volume
    )
    {
        if (source == null || clip == null)
            return;

        source.PlayOneShot(
            clip,
            Mathf.Clamp01(volume)
        );
    }

    private void StopSource(AudioSource source)
    {
        if (source != null)
            source.Stop();
    }

    private void OnDisable()
    {
        PrepareRace();
    }
}
