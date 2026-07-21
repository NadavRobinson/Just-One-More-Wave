using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UpgradeCardUI : MonoBehaviour
{
    [Header("Text References")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI rarityText;
    [SerializeField] private Image iconImage;

    private UpgradeData currentUpgrade;
    private UpgradeManager upgradeManager;
    private Button button;
    private Color defaultRarityColor = Color.white;

    private void Awake()
    {
        // Get the Button on this card.
        button = GetComponent<Button>();

        if (rarityText != null)
        {
            defaultRarityColor = rarityText.color;
        }

        // Register the click event through code.
        button.onClick.AddListener(OnCardClicked);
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

        if (iconImage != null)
        {
            iconImage.sprite = currentUpgrade.icon;
            iconImage.enabled = currentUpgrade.icon != null;
        }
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
