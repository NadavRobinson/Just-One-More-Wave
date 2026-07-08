using UnityEngine;
using UnityEngine.SceneManagement;

// Purpose: Central place for the run's lose condition.
// The castle triggers defeat when it is destroyed. This manager freezes gameplay
// and shows a simple outcome banner with buttons to retry or return to the main menu.
public class GameFlowManager : MonoBehaviour
{
    private const string MainMenuSceneName = "MainMenu";
    private const float PanelWidth = 440f;
    private const float PanelHeight = 300f;

    private static GameFlowManager instance;

    private bool runOver;

    // Cached GUI styles and textures, built once on first draw.
    private bool stylesBuilt;
    private Texture2D dimTexture;
    private Texture2D panelTexture;
    private Texture2D primaryButtonTexture;
    private Texture2D secondaryButtonTexture;
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle primaryButtonStyle;
    private GUIStyle secondaryButtonStyle;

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

        BuildStyles();

        // Dim the whole screen behind the panel to focus attention.
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), dimTexture);

        float x = (Screen.width - PanelWidth) * 0.5f;
        float y = (Screen.height - PanelHeight) * 0.5f;
        Rect panelRect = new Rect(x, y, PanelWidth, PanelHeight);

        GUILayout.BeginArea(panelRect, panelStyle);

        GUILayout.Space(28f);
        GUILayout.Label("DEFEAT", titleStyle);
        GUILayout.Space(6f);
        GUILayout.Label("The castle has fallen.", subtitleStyle);

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Play Again", primaryButtonStyle, GUILayout.Height(48f)))
        {
            RestartRun();
        }

        GUILayout.Space(12f);

        if (GUILayout.Button("Main Menu", secondaryButtonStyle, GUILayout.Height(44f)))
        {
            ReturnToMainMenu();
        }

        GUILayout.Space(28f);

        GUILayout.EndArea();
    }

    private void BuildStyles()
    {
        if (stylesBuilt)
        {
            return;
        }

        dimTexture = MakeTexture(new Color(0f, 0f, 0f, 0.72f));
        panelTexture = MakeTexture(new Color(0.11f, 0.10f, 0.13f, 1f));
        primaryButtonTexture = MakeTexture(new Color(0.72f, 0.19f, 0.20f, 1f));
        secondaryButtonTexture = MakeTexture(new Color(0.24f, 0.23f, 0.28f, 1f));

        panelStyle = new GUIStyle
        {
            padding = new RectOffset(36, 36, 8, 8)
        };
        panelStyle.normal.background = panelTexture;

        titleStyle = new GUIStyle
        {
            fontSize = 46,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = new Color(0.90f, 0.28f, 0.28f, 1f);

        subtitleStyle = new GUIStyle
        {
            fontSize = 20,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        subtitleStyle.normal.textColor = new Color(0.80f, 0.80f, 0.84f, 1f);

        primaryButtonStyle = MakeButtonStyle(primaryButtonTexture, Color.white);
        secondaryButtonStyle = MakeButtonStyle(secondaryButtonTexture, new Color(0.90f, 0.90f, 0.92f, 1f));

        stylesBuilt = true;
    }

    private static GUIStyle MakeButtonStyle(Texture2D background, Color textColor)
    {
        GUIStyle style = new GUIStyle
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        style.normal.background = background;
        style.hover.background = background;
        style.active.background = background;
        style.normal.textColor = textColor;
        style.hover.textColor = textColor;
        style.active.textColor = textColor;

        return style;
    }

    private static Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        texture.hideFlags = HideFlags.HideAndDontSave;
        return texture;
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
