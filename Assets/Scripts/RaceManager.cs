
using UnityEngine;
using TMPro;
using System;
using System.Collections;
using UnityEngine.SceneManagement;

public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance;

    [Header("UI Canvases")]
    [SerializeField] private GameObject countdownCanvas;
    [SerializeField] private GameObject gameHUD;
    [SerializeField] private GameObject finishPanel;

    [Header("Race UI")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text countdownText;

    [Header("Finish UI")]
    [SerializeField] private TMP_Text currentTimeText;
    [SerializeField] private TMP_Text bestTimeText;
    [SerializeField] private TMP_Text recordText;

    [Header("Race")]
    [SerializeField] private int countdownDuration = 3;
    [SerializeField] private float startMessageDuration = 0.7f;
    [SerializeField] private CarController carController;

    [Header("Ghost Car")]
    [SerializeField] private bool enableGhostMechanic = true;
    [SerializeField] private GhostRecorder ghostRecorder;
    [SerializeField] private GhostCarPlayback ghostPlayback;

    [Header("Finish")]
    [SerializeField] private float finishBrakeDuration = 2f;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string raceSceneName = "RaceScene";

    [Header("Haptics")]
    [SerializeField] private VestHaptics vestHaptics;

    [Header("Audio")]
    [SerializeField] private RaceAudioController raceAudio;

    public bool raceStarted = false;
    public bool raceFinished = false;

    private float raceTime = 0f;

    private Coroutine countdownCoroutine;
    private Coroutine finishCoroutine;

    private const string BestTimeKey = "BestRaceTime";

    private void Awake()
    {
        Instance = this;

        if (carController == null)
        {
            carController =
                FindFirstObjectByType<CarController>();
        }

        if (ghostRecorder == null && carController != null)
        {
            ghostRecorder =
                carController.GetComponent<GhostRecorder>();
        }

        if (ghostPlayback == null)
        {
            ghostPlayback =
                FindFirstObjectByType<GhostCarPlayback>();
        }

        if (vestHaptics == null && carController != null)
        {
            vestHaptics =
                carController.GetComponent<VestHaptics>();
        }

        if (raceAudio == null && carController != null)
        {
            raceAudio =
                carController.GetComponent<RaceAudioController>();
        }
    }

    private void Start()
    {
        raceStarted = false;
        raceFinished = false;
        raceTime = 0f;

        SetCanvasActive(countdownCanvas, false);
        SetCanvasActive(gameHUD, false);
        SetCanvasActive(finishPanel, false);

        if (timerText != null)
            timerText.text = FormatTime(0f);

        if (currentTimeText != null)
            currentTimeText.text = FormatTime(0f);

        UpdateBestTimeText();

        if (recordText != null)
            recordText.gameObject.SetActive(false);

        SetCarControl(false);

        StartRace();
    }

    private void Update()
    {
        if (!raceStarted || raceFinished)
            return;

        raceTime += Time.deltaTime;

        if (timerText != null)
            timerText.text = FormatTime(raceTime);
    }

    public void StartRace()
    {
        if (countdownCoroutine != null)
            StopCoroutine(countdownCoroutine);

        countdownCoroutine =
            StartCoroutine(CountdownRoutine());
    }

    private IEnumerator CountdownRoutine()
    {
        raceStarted = false;
        raceFinished = false;
        raceTime = 0f;

        if (vestHaptics != null)
            vestHaptics.CancelRace();

        // Prepare audio for a new race.
        if (raceAudio != null)
            raceAudio.PrepareRace();

        SetCarControl(false);

        if (ghostPlayback != null)
            ghostPlayback.StopPlayback();

        SetCanvasActive(finishPanel, false);
        SetCanvasActive(gameHUD, false);

        if (recordText != null)
            recordText.gameObject.SetActive(false);

        if (timerText != null)
            timerText.text = FormatTime(0f);

        if (countdownText != null)
            countdownText.gameObject.SetActive(true);

        SetCanvasActive(countdownCanvas, true);

        // Countdown: 3, 2, 1.
        for (int i = countdownDuration; i > 0; i--)
        {
            if (countdownText != null)
                countdownText.text = i.ToString();

            // Play countdown sound.
            if (raceAudio != null)
                raceAudio.PlayCountdown();

            yield return new WaitForSeconds(1f);
        }

        // Start the race.
        if (countdownText != null)
            countdownText.text = "—“¿–“!";

        raceTime = 0f;
        raceStarted = true;

        // Play start signal and enable engine sounds.
        if (raceAudio != null)
            raceAudio.PlayStart();

        SetCanvasActive(gameHUD, true);

        if (enableGhostMechanic)
        {
            if (ghostPlayback != null)
                ghostPlayback.PlayBestGhost();

            if (ghostRecorder != null)
                ghostRecorder.BeginRecording();
        }

        if (vestHaptics != null)
            vestHaptics.BeginRace();

        SetCarControl(true);

        yield return new WaitForSeconds(
            startMessageDuration
        );

        SetCanvasActive(countdownCanvas, false);

        countdownCoroutine = null;
    }

    public void FinishRace()
    {
        if (!raceStarted || raceFinished)
            return;

        raceFinished = true;
        raceStarted = false;

        SetCanvasActive(countdownCanvas, false);

        if (timerText != null)
            timerText.text = FormatTime(raceTime);

        // Play finish sound.
        if (raceAudio != null)
            raceAudio.PlayFinish();

        if (vestHaptics != null)
            vestHaptics.FinishRace();

        // Stop the car smoothly.
        if (carController != null)
        {
            carController.StartFinishBraking(
                finishBrakeDuration
            );
        }

        if (ghostPlayback != null)
            ghostPlayback.StopPlayback();

        GhostRecordingData currentRecording = null;

        if (enableGhostMechanic && ghostRecorder != null)
        {
            currentRecording =
                ghostRecorder.StopRecording(raceTime);
        }

        // Check the best race time.
        float bestTime =
            PlayerPrefs.GetFloat(BestTimeKey, 0f);

        bool isNewRecord =
            bestTime <= 0f || raceTime < bestTime;

        if (isNewRecord)
        {
            bestTime = raceTime;

            PlayerPrefs.SetFloat(
                BestTimeKey,
                bestTime
            );

            PlayerPrefs.Save();
        }

        // Save the best ghost recording.
        if (enableGhostMechanic &&
            currentRecording != null &&
            ghostRecorder != null)
        {
            if (isNewRecord ||
                !ghostRecorder.HasBestRecording())
            {
                ghostRecorder.SaveBestRecording(
                    currentRecording
                );
            }
        }

        UpdateFinishUI(
            raceTime,
            bestTime,
            isNewRecord
        );

        finishCoroutine =
            StartCoroutine(FinishSequenceRoutine());
    }

    private IEnumerator FinishSequenceRoutine()
    {
        yield return new WaitForSeconds(
            finishBrakeDuration
        );

        SetCarControl(false);

        // Fade out engine sounds after braking.
        if (raceAudio != null)
            raceAudio.StopDriving();

        if (vestHaptics != null)
            vestHaptics.CancelRace();

        SetCanvasActive(countdownCanvas, false);
        SetCanvasActive(gameHUD, false);
        PositionFinishCanvas();
        SetCanvasActive(finishPanel, true);

        finishCoroutine = null;
    }

    private void PositionFinishCanvas()
    {
        if (finishPanel == null || !finishPanel.TryGetComponent(out Canvas canvas) ||
            canvas.renderMode != RenderMode.WorldSpace)
            return;

        Camera view = canvas.worldCamera;
        if (view == null || !view.isActiveAndEnabled)
            view = Camera.main;
        if (view == null)
            return;

        canvas.worldCamera = view;
        RectTransform panel = (RectTransform)canvas.transform;
        const float distance = 0.6f;
        panel.SetParent(view.transform, false);
        panel.localRotation = Quaternion.identity;
        panel.localPosition = Vector3.forward * distance;

        // Fit the whole results panel inside the camera view with a margin.
        Vector3 corner = view.ViewportToWorldPoint(new Vector3(1f, 1f, distance));
        Vector3 extent = view.transform.InverseTransformPoint(corner);
        if (panel.rect.width > 0f && panel.rect.height > 0f)
        {
            float scale = 1.6f * Mathf.Min(Mathf.Abs(extent.x) / panel.rect.width,
                Mathf.Abs(extent.y) / panel.rect.height);
            panel.localScale = Vector3.one * scale;
        }
    }

    private void UpdateFinishUI(
        float currentTime,
        float bestTime,
        bool isNewRecord
    )
    {
        if (currentTimeText != null)
        {
            currentTimeText.text =
                FormatTime(currentTime);
        }

        if (bestTimeText != null)
        {
            bestTimeText.text =
                bestTime > 0f
                    ? FormatTime(bestTime)
                    : "--:--.--";
        }

        if (recordText != null)
        {
            recordText.text = "ÕŒ¬€… –≈ Œ–ƒ!";

            recordText.gameObject.SetActive(
                isNewRecord
            );
        }
    }

    private void UpdateBestTimeText()
    {
        float bestTime =
            PlayerPrefs.GetFloat(BestTimeKey, 0f);

        if (bestTimeText != null)
        {
            bestTimeText.text =
                bestTime > 0f
                    ? FormatTime(bestTime)
                    : "--:--.--";
        }
    }

    private void SetCanvasActive(
        GameObject canvasObject,
        bool active
    )
    {
        if (canvasObject != null)
            canvasObject.SetActive(active);
    }

    private void SetCarControl(bool canDrive)
    {
        if (carController != null)
            carController.enabled = canDrive;
    }

    public void ResetRecords()
    {
        PlayerPrefs.DeleteKey(BestTimeKey);
        PlayerPrefs.Save();

        if (ghostRecorder != null)
            ghostRecorder.DeleteBestRecording();

        if (currentTimeText != null)
        {
            currentTimeText.text =
                FormatTime(raceTime);
        }

        if (bestTimeText != null)
            bestTimeText.text = "--:--.--";

        if (recordText != null)
            recordText.gameObject.SetActive(false);

        Debug.Log(
            "RaceManager: All records have been reset."
        );
    }

    public void ReplayRace()
    {
        if (vestHaptics != null)
            vestHaptics.CancelRace();

        SceneManager.LoadScene(raceSceneName);
    }

    public void ReturnToMainMenu()
    {
        if (vestHaptics != null)
            vestHaptics.CancelRace();

        SceneManager.LoadScene(mainMenuSceneName);
    }

    private string FormatTime(float time)
    {
        TimeSpan t = TimeSpan.FromSeconds(time);

        return $"{(int)t.TotalMinutes:00}:" +
               $"{t.Seconds:00}." +
               $"{t.Milliseconds / 10:00}";
    }
}
