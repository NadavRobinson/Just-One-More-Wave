using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class PauseMenu : MonoBehaviour
{
    private const int PauseOverlaySortingOrder = 1000;

    [Header("UI Panels")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject settingsPanel;

    private bool isPaused;
    private float timeScaleBeforePause = 1f;
    private static PauseMenu instance;

    public static bool IsPaused { get; private set; }

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        // Ensure menus are hidden at start
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        ConfigurePauseOverlay(pauseMenuPanel);
        ConfigurePauseOverlay(settingsPanel);
        EnsureRestartButton();
    }

    private void Update()
    {
        // Toggle pause menu when player presses Escape (or 'P')
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (GameFlowManager.IsRunOver || DefenderRosterManager.IsChoosingStarter)
            {
                return;
            }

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
        if (isPaused || DefenderRosterManager.IsChoosingStarter)
        {
            return;
        }

        isPaused = true;
        IsPaused = true;
        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f; // Stops the game time
        if (settingsPanel != null) settingsPanel.SetActive(false); // Make sure settings isn't open by default
        UpgradeManager.SetUpgradePanelHiddenForPause(true);
        BringOverlayToFront(pauseMenuPanel);
        UIPanelTransition.Show(pauseMenuPanel); // Fade the pause menu in
    }

    public void ResumeGame()
    {
        if (UpgradeManager.IsUpgradeMenuOpen)
        {
            HidePanels();
            isPaused = false;
            IsPaused = false;
            Time.timeScale = 0f;
            UpgradeManager.SetUpgradePanelHiddenForPause(false);
            return;
        }

        isPaused = false;
        IsPaused = false;
        Time.timeScale = timeScaleBeforePause; // Restore card/starter selection state or gameplay speed.
        HidePanels();
    }

    public void OpenSettings()
    {
        if (DefenderRosterManager.IsChoosingStarter)
        {
            return;
        }

        // Hide the pause menu and fade settings in
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        BringOverlayToFront(settingsPanel);
        UIPanelTransition.Show(settingsPanel);
    }

    public void CloseSettings()
    {
        // Hide the settings and fade the pause menu back in
        if (settingsPanel != null) settingsPanel.SetActive(false);
        BringOverlayToFront(pauseMenuPanel);
        UIPanelTransition.Show(pauseMenuPanel);
    }

    public void RestartGame()
    {
        isPaused = false;
        IsPaused = false;
        Time.timeScale = 1f;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        ScreenFader.Instance.FadeToScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
        Debug.Log("Quitting Game...");
        Application.Quit();
    }

    public void GoToMainMenu()
    {
        isPaused = false;
        IsPaused = false;
        // Fade to the main menu. ScreenFader resets the time scale before loading
        // so the next scene isn't frozen.
        ScreenFader.Instance.FadeToScene("MainMenu");
    }

    private void OnDisable()
    {
        if (isPaused)
        {
            isPaused = false;
            IsPaused = false;
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    // Return the gameplay speed beneath Pause/Settings. The card picker keeps
    // any existing pause overlay open above its cards and owns timeScale == 0
    // until a card is selected.
    public static float GetGameplayTimeScaleForUpgradeSelection()
    {
        if (instance == null)
        {
            return Time.timeScale;
        }

        return instance.isPaused
            ? instance.timeScaleBeforePause
            : Time.timeScale;
    }

    // If a card is somehow clicked while Pause/Settings is still open, keep
    // the game frozen and update the speed that Resume should restore.
    public static bool KeepPausedAfterUpgradeSelection(float gameplayTimeScale)
    {
        if (instance == null || !instance.isPaused)
        {
            return false;
        }

        instance.timeScaleBeforePause = gameplayTimeScale;
        Time.timeScale = 0f;
        return true;
    }

    private void HidePanels()
    {
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }

    private static void ConfigurePauseOverlay(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }

        Canvas canvas = panel.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = panel.AddComponent<Canvas>();
        }

        canvas.overrideSorting = true;
        canvas.sortingOrder = PauseOverlaySortingOrder;

        if (panel.GetComponent<GraphicRaycaster>() == null)
        {
            panel.AddComponent<GraphicRaycaster>();
        }
    }

    private static void BringOverlayToFront(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }

        panel.transform.SetAsLastSibling();
        ConfigurePauseOverlay(panel);
    }

    private void EnsureRestartButton()
    {
        if (pauseMenuPanel == null || pauseMenuPanel.transform.Find("Restart Button") != null)
        {
            return;
        }

        Button resumeButton = null;
        Button[] buttons = pauseMenuPanel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].name == "Resume Button")
            {
                resumeButton = buttons[i];
                break;
            }
        }

        if (resumeButton == null)
        {
            Debug.LogWarning("PauseMenu could not create Restart because Resume Button was not found.");
            return;
        }

        GameObject restartObject = Instantiate(resumeButton.gameObject, pauseMenuPanel.transform);
        restartObject.name = "Restart Button";

        RectTransform restartRect = restartObject.GetComponent<RectTransform>();
        restartRect.anchoredPosition = new Vector2(0f, -70f);

        Button restartButton = restartObject.GetComponent<Button>();
        restartButton.onClick = new Button.ButtonClickedEvent();
        restartButton.onClick.AddListener(RestartGame);

        TMP_Text restartLabel = restartObject.GetComponentInChildren<TMP_Text>(true);
        if (restartLabel != null)
        {
            restartLabel.text = "Restart";
        }

        Transform mainMenuButton = pauseMenuPanel.transform.Find("Main Menu Button");
        if (mainMenuButton != null && mainMenuButton.TryGetComponent(out RectTransform mainMenuRect))
        {
            mainMenuRect.anchoredPosition = new Vector2(0f, -140f);
        }
    }
}
