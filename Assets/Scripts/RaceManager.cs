
using UnityEngine;
using TMPro;
using System;
using System.Collections;
using UnityEngine.SceneManagement;

public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance;

    [Header("UI")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private TMP_Text resultText;

    [SerializeField] private GameObject gameHUD;
    [SerializeField] private GameObject finishPanel;

    [Header("Race")]
    [SerializeField] private int countdownDuration = 3;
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
            carController = FindFirstObjectByType<CarController>();

        if (ghostRecorder == null && carController != null)
            ghostRecorder = carController.GetComponent<GhostRecorder>();

        if (ghostPlayback == null)
            ghostPlayback = FindFirstObjectByType<GhostCarPlayback>();
    }

    private void Start()
    {
        raceStarted = false;
        raceFinished = false;
        raceTime = 0f;

        if (finishPanel != null)
            finishPanel.SetActive(false);

        if (gameHUD != null)
            gameHUD.SetActive(true);

        if (timerText != null)
            timerText.text = FormatTime(0f);

        if (countdownText != null)
            countdownText.gameObject.SetActive(false);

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

        countdownCoroutine = StartCoroutine(CountdownRoutine());
    }

    private IEnumerator CountdownRoutine()
    {
        raceStarted = false;
        raceFinished = false;
        raceTime = 0f;

        SetCarControl(false);

        if (ghostPlayback != null)
            ghostPlayback.StopPlayback();

        if (finishPanel != null)
            finishPanel.SetActive(false);

        if (gameHUD != null)
            gameHUD.SetActive(true);

        if (timerText != null)
            timerText.text = FormatTime(0f);

        if (countdownText != null)
            countdownText.gameObject.SetActive(true);

        for (int i = countdownDuration; i > 0; i--)
        {
            if (countdownText != null)
                countdownText.text = i.ToString();

            yield return new WaitForSeconds(1f);
        }

        if (countdownText != null)
            countdownText.text = "Старт!";

        yield return new WaitForSeconds(1f);

        if (countdownText != null)
            countdownText.gameObject.SetActive(false);

        raceTime = 0f;
        raceStarted = true;

        if (enableGhostMechanic)
        {
            if (ghostPlayback != null)
                ghostPlayback.PlayBestGhost();

            if (ghostRecorder != null)
                ghostRecorder.BeginRecording();
        }

        SetCarControl(true);

        countdownCoroutine = null;
    }

    public void FinishRace()
    {
        if (!raceStarted || raceFinished)
            return;

        raceFinished = true;
        raceStarted = false;

        // Начинаем принудительную остановку машины.
        // Сам CarController пока остаётся включённым.
        if (carController != null)
        {
            carController.StartFinishBraking(finishBrakeDuration);
        }

        // Останавливаем призрака.
        if (ghostPlayback != null)
            ghostPlayback.StopPlayback();

        // Завершаем запись текущего заезда.
        GhostRecordingData currentRecording = null;

        if (enableGhostMechanic && ghostRecorder != null)
        {
            currentRecording = ghostRecorder.StopRecording(raceTime);
        }

        // Проверяем лучший результат.
        float bestTime = PlayerPrefs.GetFloat(BestTimeKey, 0f);

        bool isNewRecord =
            bestTime <= 0f || raceTime < bestTime;

        if (isNewRecord)
        {
            bestTime = raceTime;

            PlayerPrefs.SetFloat(BestTimeKey, bestTime);
            PlayerPrefs.Save();
        }

        // Сохраняем запись при новом рекорде.
        if (enableGhostMechanic &&
            currentRecording != null &&
            ghostRecorder != null)
        {
            if (isNewRecord || !ghostRecorder.HasBestRecording())
            {
                ghostRecorder.SaveBestRecording(currentRecording);
            }
        }

        // Подготавливаем текст результатов.
        if (resultText != null)
        {
            resultText.text =
                "Финиш!\n\n" +
                "Текущий результат: " + FormatTime(raceTime) + "\n" +
                "Лучший результат: " + FormatTime(bestTime) +
                (isNewRecord ? "\n\nНовый рекорд!" : "");
        }

        // Окно результатов пока не показываем.
        // Сначала ждём завершения торможения.
        finishCoroutine = StartCoroutine(FinishSequenceRoutine());
    }

    private IEnumerator FinishSequenceRoutine()
    {
        yield return new WaitForSeconds(finishBrakeDuration);

        // После остановки окончательно отключаем управление.
        SetCarControl(false);

        if (gameHUD != null)
            gameHUD.SetActive(false);

        if (finishPanel != null)
            finishPanel.SetActive(true);

        finishCoroutine = null;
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

        if (resultText != null)
        {
            resultText.text =
                "Данные рекордов сброшены!\n\n" +
                "Текущий результат: " + FormatTime(raceTime) + "\n" +
                "Лучший результат: --:--.--";
        }

        Debug.Log("RaceManager: все рекорды сброшены.");
    }

    public void ReplayRace()
    {
        SceneManager.LoadScene(raceSceneName);
    }

    public void ReturnToMainMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private string FormatTime(float time)
    {
        TimeSpan t = TimeSpan.FromSeconds(time);

        return
            $"{(int)t.TotalMinutes:00}:" +
            $"{t.Seconds:00}." +
            $"{t.Milliseconds / 10:00}";
    }
}
