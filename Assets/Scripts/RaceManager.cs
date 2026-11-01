using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance;

    [Header("UI")]
    public TMP_Text timerText;
    public TMP_Text resultText;

    [Header("Race")]
    public bool raceStarted = false;
    public bool raceFinished = false;

    private float raceTime = 0f;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (raceStarted && !raceFinished)
        {
            raceTime += Time.deltaTime;

            if (timerText != null)
                timerText.text = FormatTime(raceTime);
        }
    }

    public void StartRace()
    {
        raceTime = 0f;
        raceStarted = true;
        raceFinished = false;

        if (resultText != null)
            resultText.text = "";
    }

    public void FinishRace()
    {
        if (!raceStarted || raceFinished)
            return;

        raceFinished = true;
        raceStarted = false;

        PlayerPrefs.SetFloat("BestRaceTime", raceTime);
        PlayerPrefs.Save();

        if (resultText != null)
            resultText.text = "Финиш!\nВремя: " + FormatTime(raceTime);
    }

    private string FormatTime(float time)
    {
        TimeSpan t = TimeSpan.FromSeconds(time);
        return $"{(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}";
    }
}