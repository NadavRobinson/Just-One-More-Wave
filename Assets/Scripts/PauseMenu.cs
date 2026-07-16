using UnityEngine;

public class PauseMenu : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject settingsPanel;

    private bool isPaused = false;

    private void Start()
    {
        // Ensure menus are hidden at start
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void Update()
    {
        // Toggle pause menu when player presses Escape (or 'P')
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f; // Stops the game time
        settingsPanel.SetActive(false); // Make sure settings isn't open by default
        UIPanelTransition.Show(pauseMenuPanel); // Fade the pause menu in
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f; // Resumes the game time
        pauseMenuPanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    public void OpenSettings()
    {
        // Hide the pause menu and fade settings in
        pauseMenuPanel.SetActive(false);
        UIPanelTransition.Show(settingsPanel);
    }

    public void CloseSettings()
    {
        // Hide the settings and fade the pause menu back in
        settingsPanel.SetActive(false);
        UIPanelTransition.Show(pauseMenuPanel);
    }

    public void QuitGame()
    {
        Debug.Log("Quitting Game...");
        Application.Quit();
    }

    public void GoToMainMenu()
    {
        // Fade to the main menu. ScreenFader resets the time scale before loading
        // so the next scene isn't frozen.
        ScreenFader.Instance.FadeToScene("MainMenu");
    }
}
