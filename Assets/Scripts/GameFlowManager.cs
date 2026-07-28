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

    // Drives the defeat banner fade-in so it appears with a short transition
    // instead of popping in, matching the panel fades elsewhere.
    private const float FadeDuration = 0.3f;
    private float fadeElapsed;

    // Cached GUI styles and textures, built once on first draw.
    private bool stylesBuilt;
    private Texture2D dimTexture;
    private Texture2D panelTexture;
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
        instance.fadeElapsed = 0f;

        Debug.Log("Run finished with outcome: Defeat");

        // Freeze all gameplay while the outcome banner is shown.
        Time.timeScale = 0f;
    }

    private void Update()
    {
        // Keep repainting while the banner fades in. OnGUI only repaints on change,
        // and gameplay is frozen, so without this the fade would not animate.
        if (runOver && fadeElapsed < FadeDuration)
        {
            fadeElapsed += Time.unscaledDeltaTime;
        }
    }

    private void OnGUI()
    {
        if (!runOver)
        {
            return;
        }

        BuildStyles();

        // Fade progress is advanced in Update using unscaled time, since gameplay
        // is frozen (Time.timeScale == 0) while the banner is shown.
        float fade = FadeDuration <= 0f ? 1f : Mathf.Clamp01(fadeElapsed / FadeDuration);

        // Tint everything by the fade alpha so the whole banner eases in.
        Color previousColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, fade);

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

        GUI.color = previousColor;
    }

    private void BuildStyles()
    {
        if (stylesBuilt)
        {
            return;
        }

        dimTexture = MakeTexture(new Color(0f, 0f, 0f, 0.72f));
        panelTexture = MakeTexture(new Color(0.11f, 0.10f, 0.13f, 1f));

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

        primaryButtonStyle = MakeButtonStyle(new Color(0.72f, 0.19f, 0.20f, 1f), Color.white);
        secondaryButtonStyle = MakeButtonStyle(new Color(0.24f, 0.23f, 0.28f, 1f), new Color(0.90f, 0.90f, 0.92f, 1f));

        stylesBuilt = true;
    }

    // Builds a button style that reacts to the mouse: lighter when hovered,
    // darker when pressed, so the buttons feel responsive.
    private static GUIStyle MakeButtonStyle(Color baseColor, Color textColor)
    {
        Texture2D normalTexture = MakeTexture(baseColor);
        Texture2D hoverTexture = MakeTexture(ScaleColor(baseColor, 1.18f));
        Texture2D activeTexture = MakeTexture(ScaleColor(baseColor, 0.82f));

        GUIStyle style = new GUIStyle
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        style.normal.background = normalTexture;
        style.hover.background = hoverTexture;
        style.active.background = activeTexture;
        style.normal.textColor = textColor;
        style.hover.textColor = textColor;
        style.active.textColor = textColor;

        return style;
    }

    // Multiplies the RGB channels by a factor and clamps, keeping alpha intact.
    private static Color ScaleColor(Color color, float factor)
    {
        return new Color(
            Mathf.Clamp01(color.r * factor),
            Mathf.Clamp01(color.g * factor),
            Mathf.Clamp01(color.b * factor),
            color.a);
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
        // Reload the current gameplay scene for a fresh run, with a fade.
        runOver = false;
        ScreenFader.Instance.FadeToScene(SceneManager.GetActiveScene().name);
    }

    private void ReturnToMainMenu()
    {
        runOver = false;
        ScreenFader.Instance.FadeToScene(MainMenuSceneName);
    }
}

// Applies a small correction to narrower Windows build viewports without
// changing the Editor Game view or any screen-space HUD elements.
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
internal sealed class GameplayCameraAspectFitter : MonoBehaviour
{
    private const string GameplaySceneName = "SampleScene";
    private const float ReferenceAspect = 16f / 9f;
    private const float MaximumZoomOutScale = 1.4f;

    private Camera gameplayCamera;
    private float referenceOrthographicSize;
    private int lastScreenWidth;
    private int lastScreenHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterForSceneLoads()
    {
#if !UNITY_EDITOR
        SceneManager.sceneLoaded -= AddToGameplayCamera;
        SceneManager.sceneLoaded += AddToGameplayCamera;
#endif
    }

    private static void AddToGameplayCamera(Scene scene, LoadSceneMode loadMode)
    {
        if (scene.name != GameplaySceneName)
        {
            return;
        }

        Camera activeCamera = Camera.main;
        if (activeCamera != null &&
            activeCamera.orthographic &&
            activeCamera.GetComponent<GameplayCameraAspectFitter>() == null)
        {
            activeCamera.gameObject.AddComponent<GameplayCameraAspectFitter>();
        }
    }

    private void Awake()
    {
        gameplayCamera = GetComponent<Camera>();
        referenceOrthographicSize = gameplayCamera.orthographicSize;
        ApplyAspectFit();
    }

    private void Update()
    {
        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
        {
            ApplyAspectFit();
        }
    }

    private void ApplyAspectFit()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        if (gameplayCamera == null || lastScreenWidth <= 0 || lastScreenHeight <= 0)
        {
            return;
        }

        float currentAspect = (float)lastScreenWidth / lastScreenHeight;
        float aspectScale = Mathf.Clamp(ReferenceAspect / currentAspect, 1f, MaximumZoomOutScale);
        gameplayCamera.orthographicSize = referenceOrthographicSize * aspectScale;
    }
}
