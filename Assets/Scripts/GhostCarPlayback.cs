
using UnityEngine;

public class GhostCarPlayback : MonoBehaviour
{
    [Header("Ghost Settings")]
    [SerializeField] private GameObject ghostPrefab;
    [SerializeField] private GhostRecorder ghostRecorder;

    private GameObject ghostInstance;

    private GhostRecordingData recording;

    private bool isPlaying;

    private float playbackStartTime;

    private int currentFrameIndex;

    public void PlayBestGhost()
    {
        StopPlayback();

        if (ghostRecorder == null)
        {
            Debug.LogWarning(
                "GhostCarPlayback: GhostRecorder не назначен!"
            );

            return;
        }

        if (ghostPrefab == null)
        {
            Debug.LogWarning(
                "GhostCarPlayback: Ghost Prefab не назначен!"
            );

            return;
        }

        recording = ghostRecorder.LoadBestRecording();

        if (recording == null)
        {
            Debug.Log("GhostCarPlayback: сохранЄнного призрака пока нет.");
            return;
        }

        if (recording.frames.Length < 2)
            return;

        GhostFrame firstFrame = recording.frames[0];

        ghostInstance = Instantiate(
            ghostPrefab,
            firstFrame.position,
            firstFrame.rotation
        );

        currentFrameIndex = 0;

        playbackStartTime = Time.time;

        isPlaying = true;

        Debug.Log(
            "GhostCarPlayback: воспроизведение началось. " +
            "¬рем€ рекорда: " + recording.raceTime
        );
    }

    private void Update()
    {
        if (!isPlaying || ghostInstance == null)
            return;

        float elapsedTime = Time.time - playbackStartTime;

        GhostFrame[] frames = recording.frames;

        if (elapsedTime >= frames[frames.Length - 1].time)
        {
            GhostFrame lastFrame = frames[frames.Length - 1];

            ghostInstance.transform.SetPositionAndRotation(
                lastFrame.position,
                lastFrame.rotation
            );

            isPlaying = false;
            return;
        }

        while (
            currentFrameIndex < frames.Length - 2 &&
            frames[currentFrameIndex + 1].time < elapsedTime
        )
        {
            currentFrameIndex++;
        }

        GhostFrame from = frames[currentFrameIndex];
        GhostFrame to = frames[currentFrameIndex + 1];

        float frameDuration = to.time - from.time;

        float interpolation = 0f;

        if (frameDuration > 0.0001f)
        {
            interpolation =
                (elapsedTime - from.time) / frameDuration;
        }

        Vector3 position = Vector3.Lerp(
            from.position,
            to.position,
            interpolation
        );

        Quaternion rotation = Quaternion.Slerp(
            from.rotation,
            to.rotation,
            interpolation
        );

        ghostInstance.transform.SetPositionAndRotation(
            position,
            rotation
        );
    }

    public void StopPlayback()
    {
        isPlaying = false;

        if (ghostInstance != null)
        {
            Destroy(ghostInstance);
            ghostInstance = null;
        }
    }
}
