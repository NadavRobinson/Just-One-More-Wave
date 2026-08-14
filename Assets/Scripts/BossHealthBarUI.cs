using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BossHealthBarUI : MonoBehaviour
{
    private static BossHealthBarUI _instance;
    public static BossHealthBarUI Instance => _instance;

    private Canvas _canvas;
    private RectTransform _rootPanel;
    private Image _bgImage;
    private Image _fillMain;
    private Image _fillDelayed;
    private TextMeshProUGUI _nameText;
    private TextMeshProUGUI _hpText;
    private CanvasGroup _canvasGroup;

    private EnemyHealth _currentBossHealth;
    private BossBase _currentBossBase;

    private float _targetFillAmount;
    private float _currentFillAmount;
    private float _delayedFillAmount;

    private float _lerpSpeedMain = 10f;
    private float _lerpSpeedDelayed = 5f;

    private bool _isVisible;
    private float _hideDelayTimer;
    private const float HIDE_DELAY = 2f;

    private static Sprite _whiteSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (_instance == null)
        {
            var go = new GameObject("BossHealthBarUI");
            _instance = go.AddComponent<BossHealthBarUI>();
            DontDestroyOnLoad(go);
            _instance.InitializeUI();
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void InitializeUI()
    {
        // Canvas
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 200;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;
        _isVisible = false;

        // Root Panel
        var rootGO = new GameObject("RootPanel", typeof(RectTransform));
        rootGO.transform.SetParent(transform, false);
        _rootPanel = rootGO.GetComponent<RectTransform>();
        _rootPanel.anchorMin = new Vector2(0.5f, 1f);
        _rootPanel.anchorMax = new Vector2(0.5f, 1f);
        _rootPanel.pivot = new Vector2(0.5f, 1f);
        _rootPanel.anchoredPosition = new Vector2(0, -50f);
        _rootPanel.sizeDelta = new Vector2(600f, 60f);

        // Background Image
        _bgImage = rootGO.AddComponent<Image>();
        _bgImage.color = new Color(0.06f, 0.06f, 0.08f, 0.85f);

        // Delayed Fill (Behind Main)
        var delayedGO = new GameObject("DelayedFill", typeof(RectTransform), typeof(Image));
        delayedGO.transform.SetParent(_rootPanel, false);
        SetupFillImage(delayedGO, new Color(0.95f, 0.35f, 0.15f, 0.7f), out _fillDelayed);

        // Main Fill
        var mainFillGO = new GameObject("MainFill", typeof(RectTransform), typeof(Image));
        mainFillGO.transform.SetParent(_rootPanel, false);
        SetupFillImage(mainFillGO, new Color(0.85f, 0.15f, 0.15f, 1f), out _fillMain);

        // Boss Name Text
        var nameGO = new GameObject("BossNameText", typeof(RectTransform), typeof(TextMeshProUGUI));
        nameGO.transform.SetParent(_rootPanel, false);
        var nameRect = nameGO.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.pivot = new Vector2(0.5f, 0f);
        nameRect.anchoredPosition = new Vector2(0, 10f);
        nameRect.sizeDelta = new Vector2(0, 40f);
        
        _nameText = nameGO.GetComponent<TextMeshProUGUI>();
        _nameText.text = "BOSS NAME";
        _nameText.color = Color.white;
        _nameText.fontSize = 32f;
        _nameText.alignment = TextAlignmentOptions.Center;
        _nameText.fontStyle = FontStyles.Bold;

        // HP Text
        var hpGO = new GameObject("HPText", typeof(RectTransform), typeof(TextMeshProUGUI));
        hpGO.transform.SetParent(_rootPanel, false);
        var hpRect = hpGO.GetComponent<RectTransform>();
        hpRect.anchorMin = new Vector2(0f, 0f);
        hpRect.anchorMax = new Vector2(1f, 1f);
        hpRect.sizeDelta = Vector2.zero;
        hpRect.anchoredPosition = Vector2.zero;

        _hpText = hpGO.GetComponent<TextMeshProUGUI>();
        _hpText.text = "0 / 0";
        _hpText.color = new Color(0.9f, 0.9f, 0.92f, 1f);
        _hpText.fontSize = 28f;
        _hpText.alignment = TextAlignmentOptions.Center;
        _hpText.fontStyle = FontStyles.Bold;
    }

    private void SetupFillImage(GameObject go, Color color, out Image image)
    {
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.sizeDelta = new Vector2(-10f, -10f);
        rect.anchoredPosition = Vector2.zero;

        image = go.GetComponent<Image>();
        image.color = color;
        // A Filled image only clips to fillAmount when it has a sprite to clip.
        // Without one, Unity draws a plain quad and fillAmount is ignored — which
        // is why the bar's number changed but the fill never visibly moved.
        image.sprite = GetWhiteSprite();
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.fillAmount = 1f;
    }

    private static Sprite GetWhiteSprite()
    {
        if (_whiteSprite != null)
        {
            return _whiteSprite;
        }

        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        _whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return _whiteSprite;
    }

    public static void RegisterBoss(EnemyHealth bossHealth, BossBase bossBase)
    {
        if (_instance == null) return;
        _instance.DoRegisterBoss(bossHealth, bossBase);
    }

    public static void UnregisterBoss()
    {
        if (_instance == null) return;
        _instance.DoUnregisterBoss();
    }

    private void DoRegisterBoss(EnemyHealth bossHealth, BossBase bossBase)
    {
        _currentBossHealth = bossHealth;
        _currentBossBase = bossBase;
        
        if (_currentBossBase != null && _nameText != null)
        {
            _nameText.text = _currentBossBase.BossDisplayName;
        }

        UpdateHealthData(true);
        _isVisible = true;
        _hideDelayTimer = 0f;
    }

    private void DoUnregisterBoss()
    {
        _currentBossHealth = null;
        _currentBossBase = null;
        _isVisible = false;
    }

    private void Update()
    {
        if (_currentBossHealth != null)
        {
            if (_currentBossHealth.IsDead)
            {
                UpdateHealthData(false);
                
                _hideDelayTimer += Time.unscaledDeltaTime;
                if (_hideDelayTimer >= HIDE_DELAY)
                {
                    _isVisible = false;
                    _currentBossHealth = null;
                }
            }
            else
            {
                UpdateHealthData(false);
                _hideDelayTimer = 0f;
            }
        }
        else if (_isVisible)
        {
            // Auto-hide if destroyed abruptly
            _isVisible = false;
        }

        UpdateVisuals();
    }

    private void UpdateHealthData(bool instant)
    {
        if (_currentBossHealth == null) return;

        float maxHp = _currentBossHealth.MaxHealth;
        float currentHp = _currentBossHealth.CurrentHealth;

        if (maxHp <= 0) maxHp = 1f;
        _targetFillAmount = Mathf.Clamp01(currentHp / maxHp);

        if (instant)
        {
            _currentFillAmount = _targetFillAmount;
            _delayedFillAmount = _targetFillAmount;
        }

        if (_hpText != null)
        {
            _hpText.text = $"{Mathf.CeilToInt(currentHp)} / {Mathf.CeilToInt(maxHp)}";
        }
    }

    private void UpdateVisuals()
    {
        // Handle canvas group alpha for fading
        float targetAlpha = _isVisible ? 1f : 0f;
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 3f);
        }

        // Handle fill lerping
        if (_fillMain != null)
        {
            _currentFillAmount = Mathf.Lerp(_currentFillAmount, _targetFillAmount, Time.unscaledDeltaTime * _lerpSpeedMain);
            _fillMain.fillAmount = _currentFillAmount;
        }

        if (_fillDelayed != null)
        {
            _delayedFillAmount = Mathf.Lerp(_delayedFillAmount, _currentFillAmount, Time.unscaledDeltaTime * _lerpSpeedDelayed);
            _fillDelayed.fillAmount = _delayedFillAmount;
        }
    }
}
