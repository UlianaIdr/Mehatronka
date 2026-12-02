
using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;

[Serializable]
public class GhostFrame
{
    public float time;
    public Vector3 position;
    public Quaternion rotation;
}

[Serializable]
public class GhostRecordingData
{
    public float raceTime;
    public GhostFrame[] frames;
}

public class GhostRecorder : MonoBehaviour
{
    private List<GhostFrame> frames = new List<GhostFrame>();

    private bool isRecording;
    private float recordingStartTime;

    private string SavePath
    {
        get
        {
            return Path.Combine(
                Application.persistentDataPath,
                "best_ghost.json"
            );
        }
    }

    public void BeginRecording()
    {
        frames.Clear();

        recordingStartTime = Time.time;
        isRecording = true;

        CaptureFrame(0f);

        Debug.Log("GhostRecorder: Race recording started.");
    }

    private void FixedUpdate()
    {
        if (!isRecording)
            return;

        float elapsedTime = Time.time - recordingStartTime;

        CaptureFrame(elapsedTime);
    }

    private void CaptureFrame(float elapsedTime)
    {
        GhostFrame frame = new GhostFrame();

        frame.time = elapsedTime;
        frame.position = transform.position;
        frame.rotation = transform.rotation;

        frames.Add(frame);
    }

    public GhostRecordingData StopRecording(float finalRaceTime)
    {
        if (!isRecording)
            return null;

        isRecording = false;

        float lastFrameTime = 0f;

        if (frames.Count > 0)
            lastFrameTime = frames[frames.Count - 1].time;

        float finalTime = Mathf.Max(finalRaceTime, lastFrameTime);

        CaptureFrame(finalTime);

        GhostRecordingData data = new GhostRecordingData();

        data.raceTime = finalTime;
        data.frames = frames.ToArray();

        Debug.Log(
            "GhostRecorder: Recording completed. Frames: " +
            data.frames.Length
        );

        return data;
    }

    public void SaveBestRecording(GhostRecordingData data)
    {
        if (data == null || data.frames == null || data.frames.Length < 2)
        {
            Debug.LogWarning(
                "GhostRecorder: Not enough data to save."
            );

            return;
        }

        try
        {
            string json = JsonUtility.ToJson(data);

            File.WriteAllText(SavePath, json);

            Debug.Log(
                "GhostRecorder: Best race saved. Time: " +
                data.raceTime
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "GhostRecorder: Save error: " +
                exception.Message
            );
        }
    }

    public GhostRecordingData LoadBestRecording()
    {
        if (!File.Exists(SavePath))
            return null;

        try
        {
            string json = File.ReadAllText(SavePath);

            GhostRecordingData data =
                JsonUtility.FromJson<GhostRecordingData>(json);

            if (data == null || data.frames == null || data.frames.Length < 2)
                return null;

            return data;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "GhostRecorder: Load error: " +
                exception.Message
            );

            return null;
        }
    }

    public bool HasBestRecording()
    {
        return File.Exists(SavePath);
    }

    public void DeleteBestRecording()
    {
        try
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
                Debug.Log("GhostRecorder: Ghost recording deleted.");
            }
            else
            {
                Debug.Log("GhostRecorder: Recording file not found.");
            }
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "GhostRecorder: Recording deletion error: " +
                exception.Message
            );
        }
    }
}
