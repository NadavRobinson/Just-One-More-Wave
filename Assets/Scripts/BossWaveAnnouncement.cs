using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class BossWaveAnnouncement : MonoBehaviour
{
    private static BossWaveAnnouncement instance;

    private Canvas canvas;
    private CanvasGroup canvasGroup;
    private RectTransform bannerRect;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI subtitleText;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("BossWaveAnnouncementManager");
            instance = go.AddComponent<BossWaveAnnouncement>();
            DontDestroyOnLoad(go);
            instance.SetupUI();
        }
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

    private void SetupUI()
    {
        // Setup Canvas
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        // Setup Banner Strip
        GameObject bannerObj = new GameObject("BannerStrip", typeof(RectTransform), typeof(Image));
        bannerObj.transform.SetParent(transform, false);
        bannerRect = bannerObj.GetComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0, 0.5f);
        bannerRect.anchorMax = new Vector2(1, 0.5f);
        bannerRect.pivot = new Vector2(0.5f, 0.5f);
        bannerRect.sizeDelta = new Vector2(0, 160); // Full width, 160 height
        bannerRect.anchoredPosition = Vector2.zero;

        Image bannerImage = bannerObj.GetComponent<Image>();
        bannerImage.color = new Color(0.08f, 0.02f, 0.02f, 0.88f);

        // Setup Title Text
        GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(bannerObj.transform, false);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 0.5f);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.sizeDelta = Vector2.zero;
        titleRect.anchoredPosition = new Vector2(0, -10);

        titleText = titleObj.GetComponent<TextMeshProUGUI>();
        titleText.text = "⚔ BOSS WAVE ⚔";
        titleText.fontSize = 52;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.3f, 0.15f, 1f);

        // Setup Subtitle Text
        GameObject subtitleObj = new GameObject("SubtitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
        subtitleObj.transform.SetParent(bannerObj.transform, false);
        RectTransform subtitleRect = subtitleObj.GetComponent<RectTransform>();
        subtitleRect.anchorMin = new Vector2(0, 0);
        subtitleRect.anchorMax = new Vector2(1, 0.5f);
        subtitleRect.sizeDelta = Vector2.zero;
        subtitleRect.anchoredPosition = new Vector2(0, 10);

        subtitleText = subtitleObj.GetComponent<TextMeshProUGUI>();
        subtitleText.fontSize = 32;
        subtitleText.alignment = TextAlignmentOptions.Center;
        subtitleText.color = new Color(0.95f, 0.85f, 0.7f, 1f);

        bannerRect.gameObject.SetActive(false);
    }

    public static void ShowAnnouncement(string bossName = null)
    {
        if (instance == null)
        {
            Initialize();
        }

        instance.bannerRect.gameObject.SetActive(true);
        if (instance.subtitleText != null)
        {
            instance.subtitleText.text = string.IsNullOrEmpty(bossName) ? "" : bossName;
        }

        instance.StopAllCoroutines();
        instance.StartCoroutine(instance.AnimateBanner());
    }

    private IEnumerator AnimateBanner()
    {
        canvasGroup.alpha = 0f;
        bannerRect.localScale = new Vector3(1, 0, 1);

        // Scale up/slide in over 0.3s
        float duration = 0.3f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            canvasGroup.alpha = t;
            bannerRect.localScale = new Vector3(1, t, 1);
            yield return null;
        }
        canvasGroup.alpha = 1f;
        bannerRect.localScale = Vector3.one;

        // Hold for 2s (using real time so it works even if gameplay is paused).
        yield return new WaitForSecondsRealtime(2f);

        // Fade out over 0.5s
        duration = 0.5f;
        elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = 1f - (elapsed / duration);
            canvasGroup.alpha = t;
            yield return null;
        }
        canvasGroup.alpha = 0f;

        bannerRect.gameObject.SetActive(false);
    }
}
