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
}
