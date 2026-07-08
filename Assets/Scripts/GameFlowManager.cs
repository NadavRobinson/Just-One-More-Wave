using UnityEngine;
using UnityEngine.SceneManagement;

// Purpose: Central place for the run's lose condition.
// The castle triggers defeat when it is destroyed. This manager freezes gameplay
// and shows a simple outcome banner with buttons to retry or return to the main menu.
public class GameFlowManager : MonoBehaviour
{
    private const string MainMenuSceneName = "MainMenu";
    private const float BannerWidth = 360f;
    private const float BannerHeight = 170f;

    private static GameFlowManager instance;

    private bool runOver;

    // True once the run has ended, so callers can stop spawning or scoring.
    public static bool IsRunOver => instance != null && instance.runOver;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            // A fresh gameplay scene loaded, so reset the outcome for the new run.
            instance.runOver = false;
            return;
        }

        GameObject managerObject = new GameObject("GameFlowManager");
        DontDestroyOnLoad(managerObject);
        instance = managerObject.AddComponent<GameFlowManager>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Called by the castle when its health reaches zero.
    public static void TriggerDefeat()
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        // Ignore repeated calls so the run only ends once.
        if (instance.runOver)
        {
            return;
        }

        instance.runOver = true;

        Debug.Log("Run finished with outcome: Defeat");

        // Freeze all gameplay while the outcome banner is shown.
        Time.timeScale = 0f;
    }

    private void OnGUI()
    {
        if (!runOver)
        {
            return;
        }

        float x = (Screen.width - BannerWidth) * 0.5f;
        float y = (Screen.height - BannerHeight) * 0.5f;

        GUILayout.BeginArea(new Rect(x, y, BannerWidth, BannerHeight), GUI.skin.box);

        GUILayout.Label("Defeat");
        GUILayout.Label("The castle has fallen.");

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Play Again"))
        {
            RestartRun();
        }

        if (GUILayout.Button("Main Menu"))
        {
            ReturnToMainMenu();
        }

        GUILayout.EndArea();
    }

    private void RestartRun()
    {
        // Reload the current gameplay scene for a fresh run.
        runOver = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ReturnToMainMenu()
    {
        runOver = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuSceneName);
    }
}
