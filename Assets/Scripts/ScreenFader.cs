using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Purpose: Short fade-to-black transitions when moving between scenes.
// Any scene load routed through FadeToScene fades out, loads, then fades back in.
// Self-creates at runtime, so no scene setup is needed.
public class ScreenFader : MonoBehaviour
{
    // Duration of a single fade (out or in). Long enough to read as a smooth
    // transition without dragging.
    private const float FadeDuration = 0.7f;

    private static ScreenFader instance;

    private Texture2D blackTexture;
    private float alpha;
    private bool isTransitioning;

    public static ScreenFader Instance
    {
        get
        {
            if (instance == null)
            {
                EnsureInstance();
            }

            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        GameObject faderObject = new GameObject("ScreenFader");
        DontDestroyOnLoad(faderObject);
        instance = faderObject.AddComponent<ScreenFader>();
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

        blackTexture = new Texture2D(1, 1);
        blackTexture.SetPixel(0, 0, Color.black);
        blackTexture.Apply();
        blackTexture.hideFlags = HideFlags.HideAndDontSave;

        // A fresh scene starts fully black, then fades in.
        alpha = 1f;
        StartCoroutine(Fade(1f, 0f));
    }

    // Fade to black, load the target scene, then fade back in.
    public void FadeToScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("ScreenFader was asked to load an empty scene name.");
            return;
        }

        // Ignore new requests while a transition is already running.
        if (isTransitioning)
        {
            return;
        }

        StartCoroutine(FadeAndLoad(sceneName));
    }

    private IEnumerator FadeAndLoad(string sceneName)
    {
        isTransitioning = true;

        // Fade the music down in sync with the screen fading to black. The next
        // scene's MusicPlayer fades its own track back in after the load.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.FadeOutMusic(FadeDuration);
        }

        // Fade out over the current (possibly paused) game.
        yield return Fade(alpha, 1f);

        // Make sure gameplay is not left paused across the scene change.
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);

        // Awake() on the reloaded fader would fade in, but this instance
        // survives the load, so fade in here instead.
        yield return Fade(1f, 0f);

        isTransitioning = false;
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        alpha = from;

        while (elapsed < FadeDuration)
        {
            // Unscaled time so fades still run while the game is paused.
            elapsed += Time.unscaledDeltaTime;
            alpha = Mathf.Lerp(from, to, elapsed / FadeDuration);
            yield return null;
        }

        alpha = to;
    }

    private void OnGUI()
    {
        if (alpha <= 0f)
        {
            return;
        }

        // Draw above everything else.
        GUI.depth = -1000;

        Color previousColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alpha);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), blackTexture);
        GUI.color = previousColor;
    }
}
