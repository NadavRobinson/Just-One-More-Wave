using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UpgradeManager : MonoBehaviour
{
    public static bool IsUpgradeMenuOpen = false;

    [System.Serializable]
    private struct RarityWeight
    {
        public UpgradeRarity rarity;
        public int weight;
    }

    [Header("Upgrade Pool")]
    [SerializeField] private UpgradeData[] allUpgrades;

    [Header("Selection Settings")]
    [SerializeField] private int cardsToShow = 3;

    [Header("Rarity Weights")]
    [SerializeField] private RarityWeight[] rarityWeights =
    {
        new RarityWeight { rarity = UpgradeRarity.Common, weight = 60 },
        new RarityWeight { rarity = UpgradeRarity.Rare, weight = 25 },
        new RarityWeight { rarity = UpgradeRarity.Epic, weight = 10 },
        new RarityWeight { rarity = UpgradeRarity.Legendary, weight = 5 }
    };

    [Header("Upgrade Targets")]
    [SerializeField] private DefenderAttack defenderAttack;

    [Header("UI References")]
    [SerializeField] private Transform upgradePanel;

    [Header("Wave Reference")]
    [SerializeField] private WaveManager waveManager;

    [SerializeField] private CastleHealth castleHealth;

    private UpgradeCardUI[] cardSlots;
    private bool hasSelectedUpgrade;

    private void Awake()
    {
        if (!EnsureUpgradePanel())
        {
            Debug.LogWarning("UpgradeManager could not resolve or create an upgrade panel.");
            return;
        }

        RefreshCardSlots();
    }

    private void Start()
    {
        // Hide upgrade panel when the game starts.
        if (upgradePanel != null)
        {
            upgradePanel.gameObject.SetActive(false);
        }
    }

    public void ShowUpgradeChoices()
    {
        if (!EnsureUpgradePanel())
        {
            Debug.LogWarning("UpgradeManager cannot show cards because the upgrade panel is missing.");

            if (waveManager != null)
            {
                StartCoroutine(waveManager.StartNextWaveAfterDelay());
            }

            return;
        }

        // Allow the player to select one card again.
        hasSelectedUpgrade = false;

        // Show the upgrade card panel.
        upgradePanel.gameObject.SetActive(true);
        IsUpgradeMenuOpen = true;

        // Stop safely if no upgrades were assigned.
        if (allUpgrades == null || allUpgrades.Length == 0)
        {
            Debug.LogWarning("UpgradeManager has no upgrades assigned.");
            return;
        }

        // Stop safely if no card UI slots were found.
        if (cardSlots == null || cardSlots.Length == 0)
        {
            Debug.LogWarning("UpgradeManager has no card slots assigned.");
            return;
        }

        for (int i = 0; i < cardSlots.Length; i++)
        {
            cardSlots[i].gameObject.SetActive(false);
        }

        // Create a temporary list so each upgrade can only appear once.
        List<UpgradeData> availableUpgrades = new List<UpgradeData>();

        for (int i = 0; i < allUpgrades.Length; i++)
        {
            if (allUpgrades[i] != null && IsUpgradeAvailableThisRun(allUpgrades[i]))
            {
                availableUpgrades.Add(allUpgrades[i]);
            }
        }

        // Pick only as many cards as we can actually display.
        int amountToPick = Mathf.Min(cardsToShow, availableUpgrades.Count, cardSlots.Length);

        Debug.Log("Showing upgrade choices:");

        for (int i = 0; i < amountToPick; i++)
        {
            UpgradeData selectedUpgrade = GetWeightedRandomUpgrade(availableUpgrades);

            if (selectedUpgrade == null)
            {
                Debug.LogWarning("UpgradeManager could not find a valid upgrade to show.");
                break;
            }

            // Remove it so it cannot appear twice in the same selection.
            availableUpgrades.Remove(selectedUpgrade);

            // Send the selected upgrade to the matching card.
            cardSlots[i].gameObject.SetActive(true);
            cardSlots[i].SetUpgrade(selectedUpgrade);

            Debug.Log("Card " + (i + 1) + ": " + selectedUpgrade.upgradeName);
        }
    }

    public void OnUpgradeSelected(UpgradeData selectedUpgrade)
    {
        // Prevent the player from selecting more than one card.
        if (hasSelectedUpgrade)
        {
            return;
        }

        hasSelectedUpgrade = true;

        // Applying the upgrade must never be able to abort this method: the card is
        // already spent, so bailing out early would leave the panel open forever and
        // the next wave would never start.
        ApplyUpgrade(selectedUpgrade);

        // Hide the upgrade panel after one card is selected.
        if (upgradePanel != null)
        {
            upgradePanel.gameObject.SetActive(false);
        }

        IsUpgradeMenuOpen = false;

        // Continue to the next wave after the upgrade selection.
        if (waveManager == null)
        {
            Debug.LogError("UpgradeManager is missing WaveManager reference, the run cannot continue.");
            return;
        }

        StartCoroutine(waveManager.StartNextWaveAfterDelay());
    }

    /// <summary>
    /// Applies one upgrade. Missing targets are logged and skipped rather than
    /// aborting, so a broken reference can never stall the wave loop.
    /// </summary>
    private void ApplyUpgrade(UpgradeData selectedUpgrade)
    {
        if (selectedUpgrade == null)
        {
            Debug.LogWarning("Selected upgrade is null.");
            return;
        }

        Debug.Log("Selected upgrade: " + selectedUpgrade.upgradeName);

        switch (selectedUpgrade.upgradeType)
        {
            case UpgradeType.DefenderDamage:
                if (defenderAttack == null)
                {
                    Debug.LogWarning("UpgradeManager is missing DefenderAttack reference.");
                    break;
                }

                defenderAttack.IncreaseDamage(selectedUpgrade.amount);
                break;

            case UpgradeType.DefenderRange:
                if (defenderAttack == null)
                {
                    Debug.LogWarning("UpgradeManager is missing DefenderAttack reference.");
                    break;
                }

                defenderAttack.IncreaseRange(selectedUpgrade.amount);
                break;

            case UpgradeType.CastleMaxHealth:
                if (castleHealth == null)
                {
                    Debug.LogWarning("UpgradeManager is missing CastleHealth reference.");
                    break;
                }

                castleHealth.IncreaseMaxHealth(selectedUpgrade.amount);
                break;

            case UpgradeType.CastleHeal:
                if (castleHealth == null)
                {
                    Debug.LogWarning("UpgradeManager is missing CastleHealth reference.");
                    break;
                }

                castleHealth.Heal(selectedUpgrade.amount);
                break;

            case UpgradeType.DefenderAttackSpeed:
                if (defenderAttack == null)
                {
                    Debug.LogWarning("UpgradeManager is missing DefenderAttack reference.");
                    break;
                }

                defenderAttack.ReduceAttackDelay(selectedUpgrade.amount);
                break;

            case UpgradeType.FreezeAbilityUnlock:
                FreezeAbilityController.UnlockForRun();
                break;

            default:
                Debug.Log("Upgrade type not implemented yet: " + selectedUpgrade.upgradeType);
                break;
        }
    }

    private bool EnsureUpgradePanel()
    {
        if (upgradePanel == null)
        {
            upgradePanel = FindExistingUpgradePanel();
        }

        if (upgradePanel == null)
        {
            upgradePanel = CreateFallbackUpgradePanel();
        }

        if (upgradePanel == null)
        {
            return false;
        }

        if (cardSlots == null || cardSlots.Length == 0)
        {
            RefreshCardSlots();
        }

        return cardSlots != null && cardSlots.Length > 0;
    }

    private void RefreshCardSlots()
    {
        if (upgradePanel == null)
        {
            cardSlots = null;
            return;
        }

        cardSlots = upgradePanel.GetComponentsInChildren<UpgradeCardUI>(true);

        for (int i = 0; i < cardSlots.Length; i++)
        {
            cardSlots[i].SetManager(this);
        }
    }

    /// <summary>
    /// True when the object belongs to the DontDestroyOnLoad scene, i.e. it survived
    /// a scene reload. Panels built during a previous run end up there and must never
    /// be reused: they hang off a persistent canvas that is invisible to this run.
    /// </summary>
    private static bool IsLeftOverFromPreviousRun(GameObject candidate)
    {
        return candidate.scene != SceneManager.GetActiveScene();
    }

    private Transform FindExistingUpgradePanel()
    {
        UpgradeCardUI[] existingCards = FindObjectsByType<UpgradeCardUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < existingCards.Length; i++)
        {
            if (IsLeftOverFromPreviousRun(existingCards[i].gameObject))
            {
                continue;
            }

            Transform commonParent = existingCards[i].transform.parent;
            if (commonParent != null)
            {
                return commonParent;
            }
        }

        RectTransform[] rectTransforms = FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < rectTransforms.Length; i++)
        {
            if (rectTransforms[i].name == "UpgradePanel" && !IsLeftOverFromPreviousRun(rectTransforms[i].gameObject))
            {
                return rectTransforms[i];
            }
        }

        return null;
    }

    private Transform CreateFallbackUpgradePanel()
    {
        Canvas canvas = CreateUpgradeCanvas();
        if (canvas == null)
        {
            return null;
        }

        GameObject panelObject = new GameObject("UpgradePanel", typeof(RectTransform), typeof(Image));
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.SetParent(canvas.transform, false);
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(900f, 320f);
        panelRect.anchoredPosition = Vector2.zero;

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.1f, 0.08f, 0.05f, 0.92f);

        for (int i = 0; i < 3; i++)
        {
            CreateFallbackCard(panelRect, i);
        }

        return panelRect;
    }

    /// <summary>
    /// Builds a canvas owned by this scene for the generated panel. Adopting whatever
    /// canvas FindAnyObjectByType returned could attach the panel to a persistent
    /// (DontDestroyOnLoad) canvas, which both leaks it into the next run and can hide
    /// it behind that canvas's own fading/alpha.
    /// </summary>
    private Canvas CreateUpgradeCanvas()
    {
        GameObject canvasObject = new GameObject("UpgradeCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();

        return canvas;
    }

    /// <summary>
    /// UI buttons silently stop responding without an EventSystem.
    /// </summary>
    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            return;
        }

        if (FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private void CreateFallbackCard(RectTransform parent, int index)
    {
        GameObject cardObject = new GameObject("UpgradeCard" + (index + 1), typeof(RectTransform), typeof(Image), typeof(Button), typeof(UpgradeCardUI));
        RectTransform cardRect = cardObject.GetComponent<RectTransform>();
        cardRect.SetParent(parent, false);
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(240f, 240f);
        cardRect.anchoredPosition = new Vector2((index - 1) * 280f, 0f);

        Image cardImage = cardObject.GetComponent<Image>();
        cardImage.color = new Color(0.95f, 0.89f, 0.73f, 1f);
        Button button = cardObject.GetComponent<Button>();
        button.targetGraphic = cardImage;

        TextMeshProUGUI title = CreateCardText(cardRect, "Title", new Vector2(0f, 76f), new Vector2(210f, 44f), 24f, FontStyles.Bold);
        TextMeshProUGUI rarity = CreateCardText(cardRect, "Rarity", new Vector2(0f, 30f), new Vector2(180f, 32f), 18f, FontStyles.Normal);
        TextMeshProUGUI description = CreateCardText(cardRect, "Description", new Vector2(0f, -36f), new Vector2(210f, 110f), 18f, FontStyles.Normal);
        description.textWrappingMode = TextWrappingModes.Normal;

        UpgradeCardUI cardUi = cardObject.GetComponent<UpgradeCardUI>();
        cardUi.ConfigureTextReferences(title, description, rarity);
        cardUi.SetManager(this);
    }

    private TextMeshProUGUI CreateCardText(RectTransform parent, string objectName, Vector2 anchoredPosition, Vector2 size, float fontSize, FontStyles style)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(parent, false);
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = size;
        textRect.anchoredPosition = anchoredPosition;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = string.Empty;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.16f, 0.11f, 0.06f, 1f);

        return text;
    }

    public int CardsToShow
    {
        get => cardsToShow;
        set => cardsToShow = Mathf.Max(1, value);
    }

    private UpgradeData GetWeightedRandomUpgrade(List<UpgradeData> availableUpgrades)
    {
        if (availableUpgrades == null || availableUpgrades.Count == 0)
        {
            return null;
        }

        int totalWeight = 0;

        for (int i = 0; i < availableUpgrades.Count; i++)
        {
            totalWeight += GetWeightForRarity(availableUpgrades[i].rarity);
        }

        if (totalWeight <= 0)
        {
            return availableUpgrades[Random.Range(0, availableUpgrades.Count)];
        }

        int randomRoll = Random.Range(0, totalWeight);
        int currentWeight = 0;

        for (int i = 0; i < availableUpgrades.Count; i++)
        {
            currentWeight += GetWeightForRarity(availableUpgrades[i].rarity);

            if (randomRoll < currentWeight)
            {
                return availableUpgrades[i];
            }
        }

        return availableUpgrades[availableUpgrades.Count - 1];
    }

    private int GetWeightForRarity(UpgradeRarity rarity)
    {
        for (int i = 0; i < rarityWeights.Length; i++)
        {
            if (rarityWeights[i].rarity == rarity)
            {
                return Mathf.Max(0, rarityWeights[i].weight);
            }
        }

        return 0;
    }

    private bool IsUpgradeAvailableThisRun(UpgradeData upgradeData)
    {
        if (upgradeData.upgradeType == UpgradeType.FreezeAbilityUnlock && FreezeAbilityController.IsUnlockedForRun)
        {
            return false;
        }

        return true;
    }
}
