using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FreezeAbilityController : MonoBehaviour
{
    private const float FreezeDuration = 3f;
    private const float BaseFreezeCooldown = 15f;

    private static FreezeAbilityController instance;

    private float nextReadyTime;
    private bool isUnlockedForRun;
    private GameObject hudRoot;
    private Button hudButton;
    private Image hudIconImage;
    private Image hudCooldownFillImage;
    private TextMeshProUGUI hotkeyText;
    private TextMeshProUGUI stateText;

    private static Sprite cachedFreezeHudSprite;

    public static bool IsUnlockedForRun => instance != null && instance.isUnlockedForRun;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        GameObject controllerObject = new GameObject("FreezeAbilityController");
        DontDestroyOnLoad(controllerObject);
        instance = controllerObject.AddComponent<FreezeAbilityController>();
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
        EnsureHudUi();
    }

    private void Update()
    {
        EnsureHudUi();

        if (!isUnlockedForRun)
        {
            SetHudVisible(false);
            return;
        }

        SetHudVisible(true);

        if (Input.GetKeyDown(KeyCode.Q))
        {
            TryActivate();
        }

        UpdateHudState();
    }

    public static void UnlockForRun()
    {
        EnsureInstance();
        instance.isUnlockedForRun = true;
        instance.nextReadyTime = 0f;
    }

    public static void ResetForRun()
    {
        EnsureInstance();
        instance.isUnlockedForRun = false;
        instance.nextReadyTime = 0f;
    }

    public static void LockForRun()
    {
        EnsureInstance();
        instance.isUnlockedForRun = false;
        instance.nextReadyTime = 0f;
    }

    public static void SetCooldownRemaining(float seconds)
    {
        EnsureInstance();
        instance.nextReadyTime = Time.time + Mathf.Max(0f, seconds);
    }

    public static float GetCooldownRemaining()
    {
        EnsureInstance();
        return Mathf.Max(0f, instance.nextReadyTime - Time.time);
    }

    private bool IsReady => Time.time >= nextReadyTime;

    private void TryActivate()
    {
        if (!IsReady)
        {
            return;
        }

        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && !enemies[i].IsDead)
            {
                enemies[i].ApplyFreeze(FreezeDuration);
            }
        }

        nextReadyTime = Time.time + GetCurrentCooldown();
        Debug.Log("Freeze ability activated for " + enemies.Length + " enemies.");
        UpdateHudState();
    }

    private float GetCurrentCooldown()
    {
        return Mathf.Max(4f, BaseFreezeCooldown - PermanentUpgradeManager.GetFreezeCooldownReduction());
    }

    private void EnsureHudUi()
    {
        if (hudRoot != null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("AbilityHudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(canvasObject);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        hudRoot = new GameObject("FreezeAbilityHud", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rootRect = hudRoot.GetComponent<RectTransform>();
        rootRect.SetParent(canvasObject.transform, false);
        rootRect.anchorMin = new Vector2(0.5f, 0f);
        rootRect.anchorMax = new Vector2(0.5f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.anchoredPosition = new Vector2(0f, 18f);
        rootRect.sizeDelta = new Vector2(112f, 112f);

        Image backgroundImage = hudRoot.GetComponent<Image>();
        backgroundImage.color = new Color(0.08f, 0.1f, 0.14f, 0.9f);
        backgroundImage.raycastTarget = true;

        hudButton = hudRoot.GetComponent<Button>();
        hudButton.onClick.AddListener(TryActivate);

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.SetParent(rootRect, false);
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(84f, 84f);

        hudIconImage = iconObject.GetComponent<Image>();
        hudIconImage.sprite = GetHudSprite();
        hudIconImage.preserveAspect = true;
        hudIconImage.color = Color.white;
        hudIconImage.raycastTarget = false;

        GameObject fillObject = new GameObject("CooldownFill", typeof(RectTransform), typeof(Image));
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.SetParent(iconRect, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        hudCooldownFillImage = fillObject.GetComponent<Image>();
        hudCooldownFillImage.sprite = GetHudSprite();
        hudCooldownFillImage.type = Image.Type.Filled;
        hudCooldownFillImage.fillMethod = Image.FillMethod.Radial360;
        hudCooldownFillImage.fillOrigin = (int)Image.Origin360.Top;
        hudCooldownFillImage.fillClockwise = false;
        hudCooldownFillImage.color = new Color(0.05f, 0.12f, 0.28f, 0.7f);
        hudCooldownFillImage.raycastTarget = false;

        hotkeyText = CreateHudText(rootRect, "HotkeyText", "Q", new Vector2(0f, 42f), new Vector2(72f, 36f), 28f);
        hotkeyText.color = new Color(0.95f, 0.98f, 1f, 1f);

        stateText = CreateHudText(rootRect, "StateText", "Ready", new Vector2(0f, -40f), new Vector2(96f, 32f), 20f);
        stateText.color = new Color(0.92f, 0.95f, 1f, 1f);

        SetHudVisible(false);
    }

    private void SetHudVisible(bool visible)
    {
        if (hudRoot != null && hudRoot.activeSelf != visible)
        {
            hudRoot.SetActive(visible);
        }
    }

    private void UpdateHudState()
    {
        if (hudButton == null || hudIconImage == null || hotkeyText == null || stateText == null || hudCooldownFillImage == null)
        {
            return;
        }

        bool isReady = IsReady;
        float cooldownRemaining = Mathf.Max(0f, nextReadyTime - Time.time);
        float cooldownDuration = GetCurrentCooldown();
        hudButton.interactable = isReady;
        stateText.text = isReady ? "Ready" : Mathf.CeilToInt(cooldownRemaining) + "s";
        hudIconImage.color = isReady ? Color.white : new Color(0.55f, 0.65f, 0.9f, 0.8f);
        hudCooldownFillImage.enabled = !isReady;
        hudCooldownFillImage.fillAmount = isReady || cooldownDuration <= 0f
            ? 0f
            : Mathf.Clamp01(cooldownRemaining / cooldownDuration);
        hotkeyText.alpha = isReady ? 1f : 0.75f;
    }

    private static Sprite GetHudSprite()
    {
        if (cachedFreezeHudSprite != null)
        {
            return cachedFreezeHudSprite;
        }

        cachedFreezeHudSprite = Resources.Load<Sprite>("FreezeOverlay");
        if (cachedFreezeHudSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            cachedFreezeHudSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }

        return cachedFreezeHudSprite;
    }

    private TextMeshProUGUI CreateHudText(
        RectTransform parent,
        string objectName,
        string textValue,
        Vector2 anchoredPosition,
        Vector2 size,
        float fontSize)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(parent, false);
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = anchoredPosition;
        textRect.sizeDelta = size;

        TextMeshProUGUI textComponent = textObject.GetComponent<TextMeshProUGUI>();
        textComponent.text = textValue;
        textComponent.fontSize = fontSize;
        textComponent.alignment = TextAlignmentOptions.Center;
        textComponent.color = Color.white;
        textComponent.enableWordWrapping = false;
        textComponent.raycastTarget = false;
        return textComponent;
    }
}
