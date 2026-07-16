using UnityEngine;

// Purpose: Central place for scene navigation and quitting the game.
// Button OnClick events call these public methods so scene names live in one file.
public class SceneLoader : MonoBehaviour
{
    [Header("Scene Names (must match Build Settings)")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string gameplaySceneName = "SampleScene";

    // Load the main gameplay scene. Hooked to the Play button.
    public void LoadGameplay()
    {
        LoadSceneByName(gameplaySceneName);
    }

    // Load the main menu scene. Hooked to "back to menu" style buttons.
    public void LoadMainMenu()
    {
        LoadSceneByName(mainMenuSceneName);
    }

    // Load any scene by name, with a safety check and time-scale reset.
    // Routed through ScreenFader so the change fades to black and back.
    public void LoadSceneByName(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("SceneLoader was asked to load an empty scene name.");
            return;
        }

        // ScreenFader resets the time scale before loading (pause menu safety).
        ScreenFader.Instance.FadeToScene(sceneName);
    }

    // Quit the game. Stops play mode in the editor, quits the app in a build.
    public void QuitGame()
    {
        Debug.Log("Quit requested.");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
