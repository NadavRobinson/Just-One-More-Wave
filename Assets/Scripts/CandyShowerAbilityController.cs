using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CandyShowerAbilityController : MonoBehaviour
{
    private const float ShowerDuration = 3f;
    private const int DamageWaves = 4;
    private const int DamagePerWave = 1;
    private const float BaseCooldown = 20f;
    private const float MinimumCandySpawnInterval = 0.08f;
    private const float MaximumCandySpawnInterval = 0.16f;
    private const float MinimumCandyFallDuration = 0.9f;
    private const float MaximumCandyFallDuration = 1.45f;

    private sealed class FallingCandyVisual
    {
        public Image Image;
        public RectTransform RectTransform;
        public Vector2 StartPosition;
        public Vector2 EndPosition;
        public float Duration;
        public float Elapsed;
        public float RotationSpeed;
        public float DriftAmount;
        public float DriftPhase;
    }

    private static CandyShowerAbilityController instance;
    private static Sprite cachedCandyShowerSprite;
    private static Sprite[] cachedFallingCandySprites;

    private float nextReadyTime;
    private bool isUnlockedForRun;
    private Coroutine activeShower;
    private GameObject hudRoot;
    private Button hudButton;
    private Image hudIconImage;
    private Image hudCooldownFillImage;
    private TextMeshProUGUI hotkeyText;
    private TextMeshProUGUI stateText;
    private RectTransform showerEffectLayer;
    private readonly List<FallingCandyVisual> fallingCandyVisuals = new List<FallingCandyVisual>();

    public static bool IsUnlockedForRun => instance != null && instance.isUnlockedForRun;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        GameObject controllerObject = new GameObject("CandyShowerAbilityController");
        DontDestroyOnLoad(controllerObject);
        instance = controllerObject.AddComponent<CandyShowerAbilityController>();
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
            if (activeShower != null || fallingCandyVisuals.Count > 0)
            {
                StopActiveShower();
            }

            SetHudVisible(false);
            return;
        }

        if (!isUnlockedForRun)
        {
            SetHudVisible(false);
            return;
        }

        SetHudVisible(true);

        if (AbilitySlotBindings.CanUseAbilities && Input.GetKeyDown(AbilitySlotBindings.GetKey(AbilitySlot.Second)))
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
        instance.StopActiveShower();
        instance.isUnlockedForRun = false;
        instance.nextReadyTime = 0f;
    }

    public static void LockForRun()
    {
        EnsureInstance();
        instance.StopActiveShower();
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

    private bool IsReady => activeShower == null && Time.time >= nextReadyTime;

    private void TryActivate()
    {
        if (!isUnlockedForRun || !IsReady || !AbilitySlotBindings.CanUseAbilities)
        {
            return;
        }

        nextReadyTime = Time.time + BaseCooldown;
        activeShower = StartCoroutine(RunCandyShower());
        UpdateHudState();
    }

    private IEnumerator RunCandyShower()
    {
        float startTime = Time.time;
        float damageInterval = DamageWaves > 1 ? ShowerDuration / (DamageWaves - 1) : ShowerDuration;
        int damageWaveIndex = 0;
        int totalTargetsHit = 0;
        float nextCandySpawnTime = 0f;

        while (Time.time - startTime < ShowerDuration)
        {
            float elapsed = Time.time - startTime;

            while (damageWaveIndex < DamageWaves && elapsed >= damageWaveIndex * damageInterval)
            {
                totalTargetsHit += DamageAllLivingEnemies();
                damageWaveIndex++;
            }

            if (elapsed >= nextCandySpawnTime)
            {
                SpawnFallingCandy();
                nextCandySpawnTime = elapsed + Random.Range(MinimumCandySpawnInterval, MaximumCandySpawnInterval);
            }

            UpdateFallingCandyVisuals(Time.deltaTime);
            yield return null;
        }

        while (damageWaveIndex < DamageWaves)
        {
            totalTargetsHit += DamageAllLivingEnemies();
            damageWaveIndex++;
        }

        float visualCleanupDeadline = Time.time + MaximumCandyFallDuration;
        while (fallingCandyVisuals.Count > 0 && Time.time < visualCleanupDeadline)
        {
            UpdateFallingCandyVisuals(Time.deltaTime);
            yield return null;
        }

        ClearFallingCandyVisuals();
        activeShower = null;
        Debug.Log("Candy Shower completed with " + totalTargetsHit + " total enemy hits.");
        UpdateHudState();
    }

    private int DamageAllLivingEnemies()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int targetsHit = 0;

        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null || enemies[i].IsDead)
            {
                continue;
            }

            enemies[i].TakeDamage(DamagePerWave);
            targetsHit++;
        }

        return targetsHit;
    }

    private void StopActiveShower()
    {
        if (activeShower != null)
        {
            StopCoroutine(activeShower);
            activeShower = null;
        }

        ClearFallingCandyVisuals();
    }

    private void EnsureHudUi()
    {
        if (hudRoot != null)
        {
            return;
        }

        Canvas canvas = AbilitySlotBindings.GetOrCreateHudCanvas();

        hudRoot = new GameObject("CandyShowerAbilityHud", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rootRect = hudRoot.GetComponent<RectTransform>();
        rootRect.SetParent(canvas.transform, false);
        rootRect.anchorMin = new Vector2(0.5f, 0f);
        rootRect.anchorMax = new Vector2(0.5f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.anchoredPosition = AbilitySlotBindings.GetHudPosition(AbilitySlot.Second);
        rootRect.sizeDelta = new Vector2(112f, 112f);

        Image backgroundImage = hudRoot.GetComponent<Image>();
        backgroundImage.color = new Color(0.16f, 0.07f, 0.17f, 0.92f);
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
        hudCooldownFillImage.color = new Color(0.23f, 0.04f, 0.22f, 0.72f);
        hudCooldownFillImage.raycastTarget = false;

        hotkeyText = CreateHudText(rootRect, "HotkeyText", AbilitySlotBindings.GetKeyLabel(AbilitySlot.Second), new Vector2(0f, 42f), new Vector2(72f, 36f), 28f);
        hotkeyText.color = new Color(1f, 0.95f, 1f, 1f);

        stateText = CreateHudText(rootRect, "StateText", "Ready", new Vector2(0f, -40f), new Vector2(96f, 32f), 20f);
        stateText.color = new Color(1f, 0.9f, 1f, 1f);

        CreateShowerEffectLayer(canvas.transform);
        SetHudVisible(false);
    }

    private void CreateShowerEffectLayer(Transform canvasTransform)
    {
        GameObject effectObject = new GameObject("CandyShowerScreenEffect", typeof(RectTransform));
        showerEffectLayer = effectObject.GetComponent<RectTransform>();
        showerEffectLayer.SetParent(canvasTransform, false);
        showerEffectLayer.anchorMin = Vector2.zero;
        showerEffectLayer.anchorMax = Vector2.one;
        showerEffectLayer.offsetMin = Vector2.zero;
        showerEffectLayer.offsetMax = Vector2.zero;
        showerEffectLayer.SetAsFirstSibling();
    }

    private void SpawnFallingCandy()
    {
        Sprite[] sprites = GetFallingCandySprites();
        if (showerEffectLayer == null || sprites.Length == 0)
        {
            return;
        }

        GameObject candyObject = new GameObject("FallingCandy", typeof(RectTransform), typeof(Image));
        RectTransform candyRect = candyObject.GetComponent<RectTransform>();
        candyRect.SetParent(showerEffectLayer, false);
        candyRect.anchorMin = new Vector2(0.5f, 0.5f);
        candyRect.anchorMax = new Vector2(0.5f, 0.5f);
        candyRect.pivot = new Vector2(0.5f, 0.5f);

        float size = Random.Range(72f, 126f);
        candyRect.sizeDelta = new Vector2(size, size);
        candyRect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        Image candyImage = candyObject.GetComponent<Image>();
        candyImage.sprite = sprites[Random.Range(0, sprites.Length)];
        candyImage.preserveAspect = true;
        candyImage.raycastTarget = false;

        float halfWidth = Mathf.Max(480f, showerEffectLayer.rect.width * 0.5f);
        float halfHeight = Mathf.Max(270f, showerEffectLayer.rect.height * 0.5f);
        Vector2 startPosition = new Vector2(Random.Range(-halfWidth * 0.94f, halfWidth * 0.94f), halfHeight + size);
        Vector2 endPosition = new Vector2(startPosition.x + Random.Range(-80f, 80f), -halfHeight - size);
        candyRect.anchoredPosition = startPosition;

        fallingCandyVisuals.Add(new FallingCandyVisual
        {
            Image = candyImage,
            RectTransform = candyRect,
            StartPosition = startPosition,
            EndPosition = endPosition,
            Duration = Random.Range(MinimumCandyFallDuration, MaximumCandyFallDuration),
            RotationSpeed = Random.Range(-240f, 240f),
            DriftAmount = Random.Range(8f, 34f),
            DriftPhase = Random.Range(0f, Mathf.PI * 2f)
        });
    }

    private void UpdateFallingCandyVisuals(float deltaTime)
    {
        for (int i = fallingCandyVisuals.Count - 1; i >= 0; i--)
        {
            FallingCandyVisual candy = fallingCandyVisuals[i];
            if (candy.Image == null || candy.RectTransform == null)
            {
                fallingCandyVisuals.RemoveAt(i);
                continue;
            }

            candy.Elapsed += deltaTime;
            float progress = Mathf.Clamp01(candy.Elapsed / candy.Duration);
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
            Vector2 position = Vector2.Lerp(candy.StartPosition, candy.EndPosition, easedProgress);
            position.x += Mathf.Sin(progress * Mathf.PI * 3f + candy.DriftPhase) * candy.DriftAmount;
            candy.RectTransform.anchoredPosition = position;
            candy.RectTransform.Rotate(0f, 0f, candy.RotationSpeed * deltaTime);

            float alpha = progress < 0.82f ? 1f : Mathf.InverseLerp(1f, 0.82f, progress);
            candy.Image.color = new Color(1f, 1f, 1f, alpha);

            if (progress >= 1f)
            {
                Destroy(candy.Image.gameObject);
                fallingCandyVisuals.RemoveAt(i);
            }
        }
    }

    private void ClearFallingCandyVisuals()
    {
        for (int i = 0; i < fallingCandyVisuals.Count; i++)
        {
            if (fallingCandyVisuals[i].Image != null)
            {
                Destroy(fallingCandyVisuals[i].Image.gameObject);
            }
        }

        fallingCandyVisuals.Clear();
    }

    private static Sprite[] GetFallingCandySprites()
    {
        if (cachedFallingCandySprites == null || cachedFallingCandySprites.Length == 0)
        {
            cachedFallingCandySprites = Resources.LoadAll<Sprite>("CandyShowerCandies");
        }

        return cachedFallingCandySprites ?? new Sprite[0];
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
        hudButton.interactable = isReady && AbilitySlotBindings.CanUseAbilities;
        stateText.text = isReady ? "Ready" : Mathf.CeilToInt(cooldownRemaining) + "s";
        hudIconImage.color = isReady ? Color.white : new Color(0.82f, 0.52f, 0.86f, 0.82f);
        hudCooldownFillImage.enabled = !isReady;
        hudCooldownFillImage.fillAmount = isReady ? 0f : Mathf.Clamp01(cooldownRemaining / BaseCooldown);
        hotkeyText.alpha = isReady ? 1f : 0.75f;
    }

    private static Sprite GetHudSprite()
    {
        if (cachedCandyShowerSprite != null)
        {
            return cachedCandyShowerSprite;
        }

        cachedCandyShowerSprite = Resources.Load<Sprite>("CandyShower");
        if (cachedCandyShowerSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            cachedCandyShowerSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }

        return cachedCandyShowerSprite;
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
