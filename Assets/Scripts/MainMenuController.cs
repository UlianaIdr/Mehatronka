using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public class MainMenuController : MonoBehaviour
{
    [Header("Game Scene")]
    [SerializeField] private string gameSceneName = "RaceScene";

    private const string BestTimeKey = "BestRaceTime";

    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void ResetRecords()
    {
        string ghostPath = Path.Combine(
            Application.persistentDataPath,
            "best_ghost.json"
        );

        try
        {
            if (File.Exists(ghostPath))
                File.Delete(ghostPath);

            PlayerPrefs.DeleteKey(BestTimeKey);
            PlayerPrefs.Save();

            Debug.Log("All race records have been reset.");
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "Failed to reset records: " + exception.Message
            );
        }
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}