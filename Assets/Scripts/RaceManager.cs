using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;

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

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string raceSceneName = "RaceScene";

    public bool raceStarted = false;
    public bool raceFinished = false;

    private float raceTime = 0f;
    private Coroutine countdownCoroutine;

    private const string BestTimeKey = "BestRaceTime";

    private void Awake()
    {
        Instance = this;

        if (carController == null)
            carController = FindFirstObjectByType<CarController>();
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

        // Начинаем отсчёт автоматически при загрузке сцены.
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

            yield return new WaitForSeconds(i == countdownDuration ? 1f : 1f);
        }

        if (countdownText != null)
            countdownText.text = "Старт!";

        yield return new WaitForSeconds(1f);

        if (countdownText != null)
            countdownText.gameObject.SetActive(false);

        raceTime = 0f;
        raceStarted = true;

        SetCarControl(true);

        countdownCoroutine = null;
    }

    public void FinishRace()
    {
        if (!raceStarted || raceFinished)
            return;

        raceFinished = true;
        raceStarted = false;

        SetCarControl(false);

        float bestTime = PlayerPrefs.GetFloat(BestTimeKey, 0f);

        bool isNewRecord = bestTime <= 0f || raceTime < bestTime;

        if (isNewRecord)
        {
            bestTime = raceTime;

            PlayerPrefs.SetFloat(BestTimeKey, bestTime);
            PlayerPrefs.Save();
        }

        if (resultText != null)
        {
            resultText.text =
                "Финиш!\n\n" +
                "Текущий результат: " + FormatTime(raceTime) + "\n" +
                "Лучший результат: " + FormatTime(bestTime) +
                (isNewRecord ? "\n\nНовый рекорд!" : "");
        }

        if (gameHUD != null)
            gameHUD.SetActive(false);

        if (finishPanel != null)
            finishPanel.SetActive(true);
    }

    private void SetCarControl(bool canDrive)
    {
        if (carController != null)
            carController.enabled = canDrive;
    }

    public void ReplayRace()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(raceSceneName);
    }

    public void ReturnToMainMenu()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
    }

    private string FormatTime(float time)
    {
        TimeSpan t = TimeSpan.FromSeconds(time);

        return $"{(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}";
    }
}