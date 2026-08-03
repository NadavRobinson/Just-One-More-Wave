using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class StartingDefenderSelectionView : MonoBehaviour
{
    private const float FadeDuration = 0.3f;

    [SerializeField] private DefenderRosterManager rosterManager;
    [SerializeField] private GameObject[] gameplayHudRoots;
    [SerializeField] private Sprite sawsanPortrait;
    [SerializeField] private Sprite danielPortrait;
    [SerializeField] private Sprite yardenPortrait;
    [SerializeField] private Sprite yuvalPortrait;
    [SerializeField] private Sprite nadavPortrait;
    [SerializeField] private Sprite panelFrameSprite;
    [SerializeField] private Sprite tileFrameSprite;

    private CanvasGroup canvasGroup;
    private bool[] hudActiveStates;
    private bool isBuilt;
    private bool isOpen;
    private bool wasPaused;
    private float fadeElapsed;

    private static readonly DefenderType[] DefenderChoices =
    {
        DefenderType.Archer,
        DefenderType.Soldier,
        DefenderType.Warrior,
        DefenderType.Wizard,
        DefenderType.Bomber
    };

    private static readonly string[] DisplayNames =
    {
        "Sawsan",
        "Daniel",
        "Yarden",
        "Yuval",
        "Nadav"
    };

    private static readonly Color[] RoleAccentColors =
    {
        new Color(0.42f, 0.66f, 0.30f, 1f),
        new Color(0.42f, 0.60f, 0.72f, 1f),
        new Color(0.76f, 0.40f, 0.22f, 1f),
        new Color(0.48f, 0.54f, 0.92f, 1f),
        new Color(0.90f, 0.45f, 0.16f, 1f)
    };

    private static readonly float[] PortraitScales = { 1.30f, 1.32f, 1.42f, 1.40f, 1.32f };
    private static readonly Vector2[] PortraitOffsets =
    {
        new Vector2(0f, -16f),
        new Vector2(0f, -10f),
        new Vector2(0f, -30f),
        new Vector2(0f, -12f),
        new Vector2(0f, -18f)
    };

    public void Show()
    {
        EnsureBuilt();
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        isOpen = true;
        wasPaused = PauseMenu.IsPaused;
        fadeElapsed = 0f;

        hudActiveStates = new bool[gameplayHudRoots.Length];
        for (int i = 0; i < gameplayHudRoots.Length; i++)
        {
            GameObject hudRoot = gameplayHudRoots[i];
            if (hudRoot == null)
            {
                continue;
            }

            hudActiveStates[i] = hudRoot.activeSelf;
            hudRoot.SetActive(false);
        }

        RefreshPauseVisibility();
    }

    public void Hide()
    {
        if (!isOpen)
        {
            gameObject.SetActive(false);
            return;
        }

        isOpen = false;
        if (hudActiveStates != null)
        {
            for (int i = 0; i < gameplayHudRoots.Length && i < hudActiveStates.Length; i++)
            {
                if (gameplayHudRoots[i] != null)
                {
                    gameplayHudRoots[i].SetActive(hudActiveStates[i]);
                }
            }
        }

        gameObject.SetActive(false);
    }

    private void Update()
    {
        bool isPaused = PauseMenu.IsPaused;
        if (wasPaused && !isPaused)
        {
            // Replay the reveal after Pause/Settings gives the screen back to
            // the still-pending starter selection.
            fadeElapsed = 0f;
        }

        wasPaused = isPaused;
        RefreshPauseVisibility();
    }

    private void RefreshPauseVisibility()
    {
        if (canvasGroup == null)
        {
            return;
        }

        bool visible = isOpen && !PauseMenu.IsPaused;
        if (visible)
        {
            fadeElapsed += Time.unscaledDeltaTime;
        }

        canvasGroup.alpha = visible ? Mathf.Clamp01(fadeElapsed / FadeDuration) : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;
    }

    private void EnsureBuilt()
    {
        if (isBuilt)
        {
            return;
        }

        isBuilt = true;
        Stretch(GetComponent<RectTransform>());

        canvasGroup = gameObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        Image darkOverlay = CreateImage("DarkOverlay", transform, new Color(0.025f, 0.02f, 0.018f, 0.82f));
        Stretch(darkOverlay.rectTransform);

        Image selectionPanel = CreateImage("SelectionPanel", transform, Color.white);
        selectionPanel.sprite = panelFrameSprite;
        selectionPanel.preserveAspect = true;
        SetCenteredSize(selectionPanel.rectTransform, new Vector2(936f, 624f));

        TMP_Text title = CreateText(
            "Title",
            selectionPanel.transform,
            "Choose Your Starting Defender",
            31f,
            FontStyles.Bold,
            new Color(1f, 0.86f, 0.55f, 1f));
        SetTopRect(title.rectTransform, -158f, 42f, 820f);

        TMP_Text subtitle = CreateText(
            "Subtitle",
            selectionPanel.transform,
            "Defenders purchased in the Shop automatically join your castle party.",
            18f,
            FontStyles.Normal,
            new Color(0.88f, 0.83f, 0.72f, 1f));
        SetTopRect(subtitle.rectTransform, -199f, 32f, 820f);

        GameObject rowObject = new GameObject("DefenderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        rowObject.layer = gameObject.layer;
        RectTransform rowRect = rowObject.GetComponent<RectTransform>();
        rowRect.SetParent(selectionPanel.transform, false);
        rowRect.anchorMin = new Vector2(0.5f, 0.5f);
        rowRect.anchorMax = new Vector2(0.5f, 0.5f);
        rowRect.pivot = new Vector2(0.5f, 0.5f);
        rowRect.anchoredPosition = new Vector2(0f, -53f);
        rowRect.sizeDelta = new Vector2(738f, 247f);

        HorizontalLayoutGroup row = rowObject.GetComponent<HorizontalLayoutGroup>();
        row.spacing = -18f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = false;
        row.childControlHeight = false;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        Sprite[] portraits = { sawsanPortrait, danielPortrait, yardenPortrait, yuvalPortrait, nadavPortrait };
        for (int i = 0; i < DefenderChoices.Length; i++)
        {
            CreateDefenderTile(
                rowRect,
                DefenderChoices[i],
                DisplayNames[i],
                portraits[i],
                RoleAccentColors[i],
                PortraitScales[i],
                PortraitOffsets[i]);
        }
    }

    private void CreateDefenderTile(
        Transform parent,
        DefenderType defenderType,
        string displayName,
        Sprite portraitSprite,
        Color roleAccentColor,
        float portraitScale,
        Vector2 portraitOffset)
    {
        GameObject tile = new GameObject(
            defenderType + "Button",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement),
            typeof(Canvas),
            typeof(GraphicRaycaster),
            typeof(StartingDefenderTileHover));
        tile.layer = gameObject.layer;
        RectTransform tileRect = tile.GetComponent<RectTransform>();
        tileRect.SetParent(parent, false);
        tileRect.sizeDelta = new Vector2(162f, 243f);

        LayoutElement layoutElement = tile.GetComponent<LayoutElement>();
        layoutElement.preferredWidth = 162f;
        layoutElement.preferredHeight = 243f;

        Image tileBackground = tile.GetComponent<Image>();
        tileBackground.color = Color.clear;
        Canvas tileCanvas = tile.GetComponent<Canvas>();
        tileCanvas.overrideSorting = false;

        Image portraitFrame = CreateImage("PortraitViewport", tile.transform, Color.clear);
        RectTransform frameRect = portraitFrame.rectTransform;
        frameRect.anchorMin = new Vector2(0.5f, 1f);
        frameRect.anchorMax = new Vector2(0.5f, 1f);
        frameRect.pivot = new Vector2(0.5f, 1f);
        frameRect.anchoredPosition = new Vector2(0f, -23f);
        frameRect.sizeDelta = new Vector2(115f, 136f);
        portraitFrame.raycastTarget = false;
        portraitFrame.gameObject.AddComponent<RectMask2D>();

        Image portrait = CreateImage("Portrait", portraitFrame.transform, new Color(0.78f, 0.78f, 0.78f, 1f));
        RectTransform portraitRect = portrait.rectTransform;
        Stretch(portraitRect);
        portraitRect.anchoredPosition = portraitOffset;
        portraitRect.localScale = Vector3.one * portraitScale;
        portrait.sprite = portraitSprite;
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;

        Image accent = CreateImage("RoleAccent", tile.transform, new Color(
            roleAccentColor.r,
            roleAccentColor.g,
            roleAccentColor.b,
            0.72f));
        RectTransform accentRect = accent.rectTransform;
        accentRect.anchorMin = new Vector2(0.5f, 0f);
        accentRect.anchorMax = new Vector2(0.5f, 0f);
        accentRect.pivot = new Vector2(0.5f, 0f);
        accentRect.anchoredPosition = new Vector2(0f, 51f);
        accentRect.sizeDelta = new Vector2(106f, 2f);
        accent.raycastTarget = false;

        Image tileFrame = CreateImage("TileFrame", tile.transform, Color.white);
        Stretch(tileFrame.rectTransform);
        tileFrame.sprite = tileFrameSprite;
        tileFrame.preserveAspect = true;
        tileFrame.raycastTarget = false;

        TMP_Text nameText = CreateText(
            "Name",
            tile.transform,
            displayName,
            19f,
            FontStyles.Bold,
            new Color(0.98f, 0.91f, 0.72f, 1f));
        nameText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        nameText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        nameText.rectTransform.pivot = new Vector2(0.5f, 0f);
        nameText.rectTransform.anchoredPosition = new Vector2(0f, 55f);
        nameText.rectTransform.sizeDelta = new Vector2(122f, 30f);

        StartingDefenderTileHover hover = tile.GetComponent<StartingDefenderTileHover>();
        hover.Configure(portrait, tileFrame, tileCanvas, 1.03f);

        Button button = tile.GetComponent<Button>();
        button.targetGraphic = tileBackground;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => rosterManager.SelectStartingDefender(defenderType));
    }

    private static Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.layer = parent.gameObject.layer;
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(
        string objectName,
        Transform parent,
        string value,
        float fontSize,
        FontStyles style,
        Color color)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.layer = parent.gameObject.layer;
        textObject.transform.SetParent(parent, false);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private static void SetCenteredSize(RectTransform rectTransform, Vector2 size)
    {
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = size;
    }

    private static void SetTopRect(RectTransform rectTransform, float y, float height, float width)
    {
        rectTransform.anchorMin = new Vector2(0.5f, 1f);
        rectTransform.anchorMax = new Vector2(0.5f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);
        rectTransform.anchoredPosition = new Vector2(0f, y);
        rectTransform.sizeDelta = new Vector2(width, height);
    }
}

public sealed class StartingDefenderTileHover :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    private Image portrait;
    private Image tileFrame;
    private Canvas tileCanvas;
    private float hoverScale;
    private Vector3 originalScale;
    private Color originalPortraitColor;
    private Color originalFrameColor;
    private bool originalOverrideSorting;
    private int originalSortingOrder;
    private int originalSiblingIndex;
    private bool isConfigured;

    public void Configure(Image portraitImage, Image frame, Canvas canvas, float scale)
    {
        portrait = portraitImage;
        tileFrame = frame;
        tileCanvas = canvas;
        hoverScale = scale;
        originalScale = transform.localScale;
        originalPortraitColor = portrait.color;
        originalFrameColor = tileFrame.color;
        originalOverrideSorting = tileCanvas.overrideSorting;
        originalSortingOrder = tileCanvas.sortingOrder;
        originalSiblingIndex = transform.GetSiblingIndex();
        isConfigured = true;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isConfigured)
        {
            return;
        }

        transform.localScale = originalScale * hoverScale;
        portrait.color = Brighten(originalPortraitColor, 1.12f);
        tileFrame.color = new Color(1f, 0.92f, 0.72f, 1f);
        tileCanvas.overrideSorting = true;
        tileCanvas.sortingOrder = 100;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RestoreOriginalState();
    }

    private void OnDisable()
    {
        RestoreOriginalState();
    }

    private void RestoreOriginalState()
    {
        if (!isConfigured)
        {
            return;
        }

        transform.localScale = originalScale;
        portrait.color = originalPortraitColor;
        tileFrame.color = originalFrameColor;
        tileCanvas.overrideSorting = originalOverrideSorting;
        tileCanvas.sortingOrder = originalSortingOrder;
        if (transform.GetSiblingIndex() != originalSiblingIndex)
        {
            transform.SetSiblingIndex(originalSiblingIndex);
        }
    }

    private static Color Brighten(Color color, float multiplier)
    {
        return new Color(
            Mathf.Clamp01(color.r * multiplier),
            Mathf.Clamp01(color.g * multiplier),
            Mathf.Clamp01(color.b * multiplier),
            color.a);
    }
}
