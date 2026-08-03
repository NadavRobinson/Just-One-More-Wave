using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UpgradeCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Text References")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI rarityText;
    [SerializeField] private Image iconImage;

    [Header("Card Presentation")]
    [SerializeField] private Image frameImage;
    [SerializeField] private Sprite commonFrame;
    [SerializeField] private Sprite rareFrame;
    [SerializeField] private Sprite epicFrame;
    [SerializeField] private Sprite legendaryFrame;
    [SerializeField] private Sprite[] finishedCardSprites;
    [SerializeField, Range(1.03f, 1.05f)] private float hoverScale = 1.04f;
    [SerializeField] private Color hoverFrameTint = new Color(1f, 0.96f, 0.86f, 1f);

    private UpgradeData currentUpgrade;
    private UpgradeManager upgradeManager;
    private Button button;
    private Color defaultRarityColor = Color.white;
    private Color restingFrameColor = Color.white;
    private Vector3 restingScale = Vector3.one;
    private int restingSiblingIndex;
    private bool isHovered;

    private void Awake()
    {
        // Get the Button on this card.
        button = GetComponent<Button>();
        if (frameImage == null)
        {
            frameImage = GetComponent<Image>();
        }

        restingScale = transform.localScale;
        restingFrameColor = frameImage != null ? frameImage.color : Color.white;

        if (rarityText != null)
        {
            defaultRarityColor = rarityText.color;
        }

        // Register the click event through code.
        button.onClick.AddListener(OnCardClicked);
    }

    private void OnDisable()
    {
        RestoreHoverPresentation();
    }

    // Purpose: Gives this card access to the manager that controls upgrade selection.
    public void SetManager(UpgradeManager manager)
    {
        upgradeManager = manager;
    }

    public void ConfigureTextReferences(TextMeshProUGUI title, TextMeshProUGUI description, TextMeshProUGUI rarity)
    {
        titleText = title;
        descriptionText = description;
        rarityText = rarity;
        if (rarityText != null)
        {
            defaultRarityColor = rarityText.color;
        }
    }

    public void ConfigureIconReference(Image icon)
    {
        iconImage = icon;
    }

    public void ConfigureVisualReferences(
        Image frame,
        Sprite common,
        Sprite rare,
        Sprite epic,
        Sprite legendary)
    {
        frameImage = frame;
        restingFrameColor = frameImage != null ? frameImage.color : Color.white;
        commonFrame = common;
        rareFrame = rare;
        epicFrame = epic;
        legendaryFrame = legendary;
    }

    public void ConfigureFrameSprites(Sprite common, Sprite rare, Sprite epic, Sprite legendary)
    {
        commonFrame = common;
        rareFrame = rare;
        epicFrame = epic;
        legendaryFrame = legendary;
    }

    public void ConfigureFinishedCardSprites(Sprite[] sprites)
    {
        finishedCardSprites = sprites;
    }

    // Purpose: Displays one upgrade on this card.
    public void SetUpgrade(UpgradeData upgradeData)
    {
        currentUpgrade = upgradeData;

        if (currentUpgrade == null)
        {
            Debug.LogWarning("UpgradeCardUI received null upgrade data.");
            return;
        }

        if (titleText == null || descriptionText == null || rarityText == null)
        {
            Debug.LogWarning("UpgradeCardUI is missing one or more text references.");
            return;
        }

        titleText.text = currentUpgrade.upgradeName;
        descriptionText.text = currentUpgrade.description;
        rarityText.text = currentUpgrade.rarity.ToString();
        rarityText.color = currentUpgrade.rarity == UpgradeRarity.Mystic
            ? new Color(0.72f, 0.35f, 1f, 1f)
            : defaultRarityColor;

        Sprite finishedCardSprite = GetFinishedCardSprite(currentUpgrade.name);
        bool hasFinishedCard = finishedCardSprite != null;

        if (frameImage != null)
        {
            frameImage.sprite = hasFinishedCard
                ? finishedCardSprite
                : GetFrameForRarity(currentUpgrade.rarity);
            frameImage.type = Image.Type.Simple;
            frameImage.preserveAspect = true;
            frameImage.color = Color.white;
            restingFrameColor = frameImage.color;
        }

        titleText.enabled = !hasFinishedCard;
        rarityText.enabled = !hasFinishedCard;
        descriptionText.enabled = !hasFinishedCard;

        if (iconImage != null)
        {
            iconImage.sprite = currentUpgrade.icon;
            iconImage.enabled = !hasFinishedCard && currentUpgrade.icon != null;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isHovered)
        {
            return;
        }

        isHovered = true;
        restingScale = transform.localScale;
        restingSiblingIndex = transform.GetSiblingIndex();
        restingFrameColor = frameImage != null ? frameImage.color : Color.white;

        transform.SetAsLastSibling();
        transform.localScale = restingScale * hoverScale;
        if (frameImage != null)
        {
            frameImage.color = hoverFrameTint;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RestoreHoverPresentation();
    }

    private void RestoreHoverPresentation()
    {
        transform.localScale = restingScale;
        if (frameImage != null)
        {
            frameImage.color = restingFrameColor;
        }

        if (isHovered && transform.parent != null)
        {
            transform.SetSiblingIndex(restingSiblingIndex);
        }

        isHovered = false;
    }

    private Sprite GetFrameForRarity(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Rare:
                return rareFrame != null ? rareFrame : commonFrame;
            case UpgradeRarity.Epic:
                return epicFrame != null ? epicFrame : commonFrame;
            case UpgradeRarity.Legendary:
                return legendaryFrame != null ? legendaryFrame : commonFrame;
            default:
                return commonFrame;
        }
    }

    private Sprite GetFinishedCardSprite(string upgradeInternalName)
    {
        if (string.IsNullOrEmpty(upgradeInternalName) || finishedCardSprites == null)
        {
            return null;
        }

        string expectedAssetName = "UpgradeCard_" + upgradeInternalName;
        for (int i = 0; i < finishedCardSprites.Length; i++)
        {
            Sprite candidate = finishedCardSprites[i];
            if (candidate == null)
            {
                continue;
            }

            if (candidate.name == expectedAssetName ||
                candidate.name == expectedAssetName + "_0" ||
                (candidate.texture != null && candidate.texture.name == expectedAssetName))
            {
                return candidate;
            }
        }

        return null;
    }

    // Purpose: Called when the player clicks this card.
    private void OnCardClicked()
    {
        if (currentUpgrade == null)
        {
            Debug.LogWarning("Clicked card has no upgrade assigned.");
            return;
        }

        if (upgradeManager == null)
        {
            Debug.LogWarning("UpgradeCardUI has no UpgradeManager assigned.");
            return;
        }

        upgradeManager.OnUpgradeSelected(currentUpgrade);
    }
}
