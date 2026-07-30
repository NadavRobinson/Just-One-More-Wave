using System.Collections;
using UnityEngine;

// Purpose: Small helper for a quick fade-in when a UI panel is shown, so
// panel swaps (main menu, pause menu) read as a transition instead of a hard cut.
// A CanvasGroup is added at runtime if the panel does not already have one.
[RequireComponent(typeof(CanvasGroup))]
public class UIPanelTransition : MonoBehaviour
{
    // Kept short so frequent panel swaps stay snappy and readable.
    private const float FadeDuration = 0.3f;

    private CanvasGroup canvasGroup;
    private Coroutine activeFade;

    // Activate the panel (if needed) and fade it in from transparent.
    public static void Show(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }

        UIPanelTransition transition = GetOrAdd(panel);
        panel.SetActive(true);
        transition.BeginFadeIn();
    }

    // Fade the panel out, then deactivate it, so hiding reads as a transition
    // instead of a hard cut (e.g. resuming from the pause menu). If the panel
    // is already inactive there is nothing to fade, so hide immediately.
    public static void Hide(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }

        if (!panel.activeInHierarchy)
        {
            panel.SetActive(false);
            return;
        }

        UIPanelTransition transition = GetOrAdd(panel);
        transition.BeginFadeOut();
    }

    private static UIPanelTransition GetOrAdd(GameObject panel)
    {
        UIPanelTransition transition = panel.GetComponent<UIPanelTransition>();
        if (transition == null)
        {
            transition = panel.AddComponent<UIPanelTransition>();
        }

        return transition;
    }

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void BeginFadeIn()
    {
        // GetComponent in case Show ran before Awake on a freshly added component.
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        if (activeFade != null)
        {
            StopCoroutine(activeFade);
        }

        activeFade = StartCoroutine(FadeIn());
    }

    private void BeginFadeOut()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        if (activeFade != null)
        {
            StopCoroutine(activeFade);
        }

        activeFade = StartCoroutine(FadeOut());
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;
        canvasGroup.alpha = 0f;

        while (elapsed < FadeDuration)
        {
            // Unscaled time so it works while the game is paused (pause menu).
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(elapsed / FadeDuration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        activeFade = null;
    }

    private IEnumerator FadeOut()
    {
        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < FadeDuration)
        {
            // Unscaled time so the fade still plays after Resume restores the
            // gameplay time scale (Time.timeScale is no longer 0 here).
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / FadeDuration);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        activeFade = null;

        // Deactivate only after the fade so the panel is fully gone, and reset
        // alpha so the next Show starts from a clean, fully visible state.
        gameObject.SetActive(false);
        canvasGroup.alpha = 1f;
    }
}
