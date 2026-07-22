using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EmotionalDamageAbilityController : MonoBehaviour
{
    private const int Damage = 8;
    private const float StunDuration = 1.5f;
    private const float EffectRadius = 2.75f;
    private const float BaseCooldown = 25f;
    private const float ImpactDuration = 0.9f;

    private static EmotionalDamageAbilityController instance;
    private static Sprite cachedAbilitySprite;
    private static Sprite cachedTargetingSprite;
    private static AudioClip cachedImpactSound;

    private float nextReadyTime;
    private bool isUnlockedForRun;
    private bool isTargeting;
    private int targetingStartedFrame;
    private GameObject hudRoot;
    private Button hudButton;
    private Image hudIconImage;
    private Image hudCooldownFillImage;
    private TextMeshProUGUI hotkeyText;
    private TextMeshProUGUI stateText;
    private GameObject targetingRoot;
    private RectTransform targetingRect;
    private Coroutine activeImpact;
    private GameObject impactRoot;

    public static bool IsUnlockedForRun => instance != null && instance.isUnlockedForRun;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        GameObject controllerObject = new GameObject("EmotionalDamageAbilityController");
        DontDestroyOnLoad(controllerObject);
        instance = controllerObject.AddComponent<EmotionalDamageAbilityController>();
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

        if (!AbilitySlotBindings.IsGameplaySceneActive)
        {
            CancelTargeting();
            StopImpactVisual();
            SetHudVisible(false);
            return;
        }

        if (!isUnlockedForRun)
        {
            CancelTargeting();
            SetHudVisible(false);
            return;
        }

        SetHudVisible(true);

        if (AbilitySlotBindings.CanUseAbilities && Input.GetKeyDown(AbilitySlotBindings.GetKey(AbilitySlot.Third)))
        {
            if (isTargeting)
            {
                CancelTargeting();
            }
            else
            {
                TryBeginTargeting();
            }
        }

        if (isTargeting)
        {
            if (AbilitySlotBindings.CanUseAbilities)
            {
                UpdateTargeting();
            }
            else
            {
                CancelTargeting();
            }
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
        instance.CancelTargeting();
        instance.StopImpactVisual();
        instance.isUnlockedForRun = false;
        instance.nextReadyTime = 0f;
    }

    public static void LockForRun()
    {
        ResetForRun();
    }

    public static void SetCooldownRemaining(float seconds)
    {
        EnsureInstance();
        instance.nextReadyTime = Time.time + Mathf.Max(0f, seconds);
        if (seconds > 0f)
        {
            instance.CancelTargeting();
        }
    }

    public static float GetCooldownRemaining()
    {
        EnsureInstance();
        return Mathf.Max(0f, instance.nextReadyTime - Time.time);
    }

    private bool IsReady => Time.time >= nextReadyTime;

    private void TryBeginTargeting()
    {
        if (!IsReady || !AbilitySlotBindings.CanUseAbilities)
        {
            return;
        }

        isTargeting = true;
        targetingStartedFrame = Time.frameCount;
        SetTargetingVisible(true);
        UpdateTargetingPosition();
        UpdateHudState();
    }

    private void UpdateTargeting()
    {
        UpdateTargetingPosition();

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
        {
            CancelTargeting();
            return;
        }

        if (Time.frameCount == targetingStartedFrame || !Input.GetMouseButtonDown(0))
        {
            return;
        }

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        Camera activeCamera = Camera.main;
        if (activeCamera == null)
        {
            Debug.LogWarning("Emotional Damage needs a Main Camera to select a target.");
            return;
        }

        Vector3 targetWorldPosition = ScreenToWorldPosition(activeCamera, Input.mousePosition);
        CastAt(targetWorldPosition);
    }

    private void CastAt(Vector3 targetWorldPosition)
    {
        int hitCount = 0;
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyHealth enemy = enemies[i];
            if (enemy == null || enemy.IsDead)
            {
                continue;
            }

            if (Vector2.Distance(enemy.transform.position, targetWorldPosition) > EffectRadius)
            {
                continue;
            }

            enemy.TakeDamage(Damage);
            if (!enemy.IsDead)
            {
                enemy.ApplyStun(StunDuration);
            }

            hitCount++;
        }

        nextReadyTime = Time.time + BaseCooldown;
        CancelTargeting();
        PlayImpactSound();
        ShowImpactVisual(targetWorldPosition);
        Debug.Log("Emotional Damage hit " + hitCount + " enemies.");
        UpdateHudState();
    }

    private static Vector3 ScreenToWorldPosition(Camera activeCamera, Vector3 screenPosition)
    {
        float distanceToGameplayPlane = Mathf.Abs(activeCamera.transform.position.z);
        Vector3 targetWorldPosition = activeCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, distanceToGameplayPlane));
        targetWorldPosition.z = 0f;
        return targetWorldPosition;
    }

    private void CancelTargeting()
    {
        isTargeting = false;
        SetTargetingVisible(false);
    }

    private void EnsureHudUi()
    {
        if (hudRoot != null)
        {
            return;
        }

        Canvas canvas = AbilitySlotBindings.GetOrCreateHudCanvas();

        hudRoot = new GameObject("EmotionalDamageAbilityHud", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rootRect = hudRoot.GetComponent<RectTransform>();
        rootRect.SetParent(canvas.transform, false);
        rootRect.anchorMin = new Vector2(0.5f, 0f);
        rootRect.anchorMax = new Vector2(0.5f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.anchoredPosition = AbilitySlotBindings.GetHudPosition(AbilitySlot.Third);
        rootRect.sizeDelta = new Vector2(112f, 112f);

        Image backgroundImage = hudRoot.GetComponent<Image>();
        backgroundImage.color = new Color(0.12f, 0.06f, 0.18f, 0.92f);
        backgroundImage.raycastTarget = true;

        hudButton = hudRoot.GetComponent<Button>();
        hudButton.onClick.AddListener(TryBeginTargeting);

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.SetParent(rootRect, false);
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(96f, 84f);

        hudIconImage = iconObject.GetComponent<Image>();
        hudIconImage.sprite = GetAbilitySprite();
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
        hudCooldownFillImage.sprite = GetAbilitySprite();
        hudCooldownFillImage.type = Image.Type.Filled;
        hudCooldownFillImage.fillMethod = Image.FillMethod.Radial360;
        hudCooldownFillImage.fillOrigin = (int)Image.Origin360.Top;
        hudCooldownFillImage.fillClockwise = false;
        hudCooldownFillImage.color = new Color(0.14f, 0.02f, 0.2f, 0.75f);
        hudCooldownFillImage.raycastTarget = false;

        hotkeyText = CreateHudText(rootRect, "HotkeyText", AbilitySlotBindings.GetKeyLabel(AbilitySlot.Third), new Vector2(0f, 42f), new Vector2(72f, 36f), 28f);
        hotkeyText.color = new Color(1f, 0.95f, 0.35f, 1f);

        stateText = CreateHudText(rootRect, "StateText", "Ready", new Vector2(0f, -40f), new Vector2(120f, 32f), 18f);
        stateText.color = new Color(0.98f, 0.92f, 1f, 1f);

        CreateTargetingUi(canvas);
        SetHudVisible(false);
    }

    private void CreateTargetingUi(Canvas canvas)
    {
        targetingRoot = new GameObject("EmotionalDamageTarget", typeof(RectTransform), typeof(Image));
        targetingRect = targetingRoot.GetComponent<RectTransform>();
        targetingRect.SetParent(canvas.transform, false);
        targetingRect.anchorMin = new Vector2(0.5f, 0.5f);
        targetingRect.anchorMax = new Vector2(0.5f, 0.5f);
        targetingRect.pivot = new Vector2(0.5f, 0.5f);

        Image targetingImage = targetingRoot.GetComponent<Image>();
        targetingImage.sprite = GetTargetingSprite();
        targetingImage.color = new Color(1f, 0.2f, 0.75f, 0.9f);
        targetingImage.raycastTarget = false;
        targetingImage.preserveAspect = true;

        targetingRoot.SetActive(false);
    }

    private void UpdateTargetingPosition()
    {
        if (targetingRect == null || !isTargeting)
        {
            return;
        }

        Canvas canvas = targetingRect.GetComponentInParent<Canvas>();
        RectTransform canvasRect = canvas != null ? canvas.transform as RectTransform : null;
        if (canvasRect == null)
        {
            return;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, null, out Vector2 localPoint);
        targetingRect.anchoredPosition = localPoint;

        Camera activeCamera = Camera.main;
        if (activeCamera != null)
        {
            Vector3 centerWorld = ScreenToWorldPosition(activeCamera, Input.mousePosition);
            Vector3 edgeScreen = activeCamera.WorldToScreenPoint(centerWorld + (Vector3.right * EffectRadius));
            float screenRadius = Mathf.Abs(edgeScreen.x - Input.mousePosition.x);
            float scaleFactor = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            float diameter = Mathf.Clamp((screenRadius * 2f) / scaleFactor, 100f, 700f);
            targetingRect.sizeDelta = new Vector2(diameter, diameter);
        }
    }

    private void ShowImpactVisual(Vector3 targetWorldPosition)
    {
        StopImpactVisual();
        activeImpact = StartCoroutine(AnimateImpact(targetWorldPosition));
    }

    private IEnumerator AnimateImpact(Vector3 targetWorldPosition)
    {
        Canvas canvas = AbilitySlotBindings.GetOrCreateHudCanvas();
        RectTransform canvasRect = canvas.transform as RectTransform;
        Vector3 screenPoint = Camera.main != null ? Camera.main.WorldToScreenPoint(targetWorldPosition) : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 localPoint);

        impactRoot = new GameObject("EmotionalDamageImpact", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        RectTransform impactRect = impactRoot.GetComponent<RectTransform>();
        impactRect.SetParent(canvas.transform, false);
        impactRect.anchorMin = new Vector2(0.5f, 0.5f);
        impactRect.anchorMax = new Vector2(0.5f, 0.5f);
        impactRect.pivot = new Vector2(0.5f, 0.5f);
        impactRect.anchoredPosition = localPoint + new Vector2(0f, 180f);
        impactRect.sizeDelta = new Vector2(620f, 340f);

        Image impactImage = impactRoot.GetComponent<Image>();
        impactImage.sprite = GetAbilitySprite();
        impactImage.preserveAspect = true;
        impactImage.raycastTarget = false;

        CanvasGroup canvasGroup = impactRoot.GetComponent<CanvasGroup>();
        float elapsed = 0f;

        while (elapsed < ImpactDuration && impactRoot != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / ImpactDuration);
            float slamProgress = Mathf.Clamp01(progress / 0.28f);
            float easedSlam = 1f - Mathf.Pow(1f - slamProgress, 3f);
            float bounce = progress < 0.5f ? Mathf.Sin(progress * Mathf.PI * 4f) * 0.08f : 0f;

            impactRect.anchoredPosition = Vector2.Lerp(localPoint + new Vector2(0f, 180f), localPoint, easedSlam);
            impactRect.localScale = Vector3.one * (Mathf.Lerp(2.1f, 1f, easedSlam) + bounce);
            canvasGroup.alpha = progress < 0.7f ? 1f : 1f - Mathf.InverseLerp(0.7f, 1f, progress);
            yield return null;
        }

        if (impactRoot != null)
        {
            Destroy(impactRoot);
        }

        impactRoot = null;
        activeImpact = null;
    }

    private void StopImpactVisual()
    {
        if (activeImpact != null)
        {
            StopCoroutine(activeImpact);
            activeImpact = null;
        }

        if (impactRoot != null)
        {
            Destroy(impactRoot);
            impactRoot = null;
        }
    }

    private void SetHudVisible(bool visible)
    {
        if (hudRoot != null && hudRoot.activeSelf != visible)
        {
            hudRoot.SetActive(visible);
        }
    }

    private void SetTargetingVisible(bool visible)
    {
        if (targetingRoot != null && targetingRoot.activeSelf != visible)
        {
            targetingRoot.SetActive(visible);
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
        hudButton.interactable = isReady && AbilitySlotBindings.CanUseAbilities;
        stateText.text = isTargeting ? "Pick target" : (isReady ? "Ready" : Mathf.CeilToInt(cooldownRemaining) + "s");
        hudIconImage.color = isTargeting
            ? new Color(1f, 0.65f, 1f, 1f)
            : (isReady ? Color.white : new Color(0.62f, 0.5f, 0.72f, 0.8f));
        hudCooldownFillImage.enabled = !isReady;
        hudCooldownFillImage.fillAmount = isReady ? 0f : Mathf.Clamp01(cooldownRemaining / BaseCooldown);
        hotkeyText.alpha = isReady ? 1f : 0.75f;
    }

    private static Sprite GetAbilitySprite()
    {
        if (cachedAbilitySprite != null)
        {
            return cachedAbilitySprite;
        }

        cachedAbilitySprite = Resources.Load<Sprite>("EmotionalDamage");
        if (cachedAbilitySprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            cachedAbilitySprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }

        return cachedAbilitySprite;
    }

    private static void PlayImpactSound()
    {
        if (cachedImpactSound == null)
        {
            cachedImpactSound = Resources.Load<AudioClip>("emotional-damage");
        }

        if (AudioManager.Instance != null && cachedImpactSound != null)
        {
            AudioManager.Instance.PlaySFXWithPitch(cachedImpactSound, 2f);
        }
    }

    private static Sprite GetTargetingSprite()
    {
        if (cachedTargetingSprite != null)
        {
            return cachedTargetingSprite;
        }

        const int textureSize = 128;
        const float ringThickness = 4f;
        Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        texture.name = "EmotionalDamageTargetRing";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[textureSize * textureSize];
        Vector2 center = new Vector2((textureSize - 1) * 0.5f, (textureSize - 1) * 0.5f);
        float radius = (textureSize * 0.5f) - ringThickness;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = 1f - Mathf.Clamp01(Mathf.Abs(distance - radius) / ringThickness);
                pixels[(y * textureSize) + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        cachedTargetingSprite = Sprite.Create(texture, new Rect(0f, 0f, textureSize, textureSize), new Vector2(0.5f, 0.5f), textureSize);
        return cachedTargetingSprite;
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
        textComponent.textWrappingMode = TextWrappingModes.NoWrap;
        textComponent.raycastTarget = false;
        return textComponent;
    }
}
