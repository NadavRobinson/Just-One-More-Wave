using UnityEngine;

// Purpose: Controls the Main Menu scene UI.
// Handles switching between the menu panels (Main / How to Play / Settings)
// and delegates scene changes + quitting to SceneLoader.
public class MainMenuController : MonoBehaviour
{
    [Header("Scene Loader")]
    [SerializeField] private SceneLoader sceneLoader;

    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject settingsPanel;

    private void Start()
    {
        // Always begin on the main panel with the others hidden.
        ShowMainPanel();
    }

    // --- Play ---
    // Hooked to the Play button. Starts a new run by loading the gameplay scene.
    public void OnPlayButton()
    {
        if (sceneLoader == null)
        {
            Debug.LogWarning("MainMenuController is missing a SceneLoader reference.");
            return;
        }

        sceneLoader.LoadGameplay();
    }

    // --- Exit ---
    // Hooked to the Exit button.
    public void OnExitButton()
    {
        if (sceneLoader == null)
        {
            Debug.LogWarning("MainMenuController is missing a SceneLoader reference.");
            return;
        }

        sceneLoader.QuitGame();
    }

    // --- Panel navigation ---
    // Show only the main buttons panel.
    public void ShowMainPanel()
    {
        SetPanel(mainPanel, true);
        SetPanel(howToPlayPanel, false);
        SetPanel(settingsPanel, false);
    }

    // Show the How to Play panel (issue #2 content lives here).
    public void ShowHowToPlayPanel()
    {
        SetPanel(mainPanel, false);
        SetPanel(howToPlayPanel, true);
        SetPanel(settingsPanel, false);
    }

    // Show the Settings panel (issue #3 content lives here).
    public void ShowSettingsPanel()
    {
        SetPanel(mainPanel, false);
        SetPanel(howToPlayPanel, false);
        SetPanel(settingsPanel, true);
    }

    // Safely toggle a panel that may not be assigned yet.
    // Showing a panel fades it in; hiding is immediate.
    private void SetPanel(GameObject panel, bool visible)
    {
        if (panel == null)
        {
            return;
        }

        if (visible)
        {
            UIPanelTransition.Show(panel);
        }
        else
        {
            panel.SetActive(false);
        }
    }
}
