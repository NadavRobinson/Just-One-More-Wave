using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeManager : MonoBehaviour
{
    private const int UpgradeOverlaySortingOrder = 500;
    private static UpgradeManager instance;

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
    private float timeScaleBeforeUpgradeSelection = 1f;
    private UpgradeRarity? forcedRarityForNextSelection;

    private void Awake()
    {
        instance = this;

        // Static modal state must not leak into a restarted gameplay scene.
        IsUpgradeMenuOpen = false;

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

        // Preserve the gameplay speed beneath a possible Pause/Settings
        // overlay. Cards stay paused until one is selected.
        timeScaleBeforeUpgradeSelection = PauseMenu.GetGameplayTimeScaleForUpgradeSelection();

        // Show the upgrade card panel with a short fade-in, matching the
        // menu/pause panel transitions. Re-shows after pause use a plain
        // SetActive (alpha already 1), so resuming does not re-fade.
        UIPanelTransition.Show(upgradePanel.gameObject);
        IsUpgradeMenuOpen = true;
        Time.timeScale = 0f;

        // If Pause/Settings was already open when the wave ended, keep the
        // cards hidden underneath it until the player resumes.
        SetUpgradePanelHiddenForPause(PauseMenu.IsPaused);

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
            if (allUpgrades[i] != null &&
                IsUpgradeAvailableThisRun(allUpgrades[i]) &&
                (!forcedRarityForNextSelection.HasValue ||
                 allUpgrades[i].rarity == forcedRarityForNextSelection.Value))
            {
                availableUpgrades.Add(allUpgrades[i]);
            }
        }

        forcedRarityForNextSelection = null;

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

    public bool ShowUpgradeChoicesForCheat(UpgradeRarity? forcedRarity)
    {
        if (allUpgrades == null || allUpgrades.Length == 0)
        {
            return false;
        }

        if (forcedRarity.HasValue)
        {
            bool hasMatchingUpgrade = false;
            for (int i = 0; i < allUpgrades.Length; i++)
            {
                if (allUpgrades[i] != null &&
                    allUpgrades[i].rarity == forcedRarity.Value &&
                    IsUpgradeAvailableThisRun(allUpgrades[i]))
                {
                    hasMatchingUpgrade = true;
                    break;
                }
            }

            if (!hasMatchingUpgrade)
            {
                return false;
            }
        }

        forcedRarityForNextSelection = forcedRarity;
        ShowUpgradeChoices();
        return IsUpgradeMenuOpen;
    }

    public void CloseUpgradeChoicesForCheat()
    {
        if (upgradePanel != null)
        {
            upgradePanel.gameObject.SetActive(false);
        }

        IsUpgradeMenuOpen = false;
        hasSelectedUpgrade = false;
        forcedRarityForNextSelection = null;
        Time.timeScale = Mathf.Max(1f, timeScaleBeforeUpgradeSelection);
    }

    public static void SetUpgradePanelHiddenForPause(bool hidden)
    {
        if (instance == null || instance.upgradePanel == null || !IsUpgradeMenuOpen)
        {
            return;
        }

        instance.upgradePanel.gameObject.SetActive(!hidden);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            IsUpgradeMenuOpen = false;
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

        // Stop safely if the selected upgrade is missing.
        if (selectedUpgrade == null)
        {
            Debug.LogWarning("Selected upgrade is null.");
            return;
        }

        Debug.Log("Selected upgrade: " + selectedUpgrade.upgradeName);

        // Apply the selected upgrade based on its type.
        switch (selectedUpgrade.upgradeType)
        {
            case UpgradeType.DefenderDamage:
                if (defenderAttack == null)
                {
                    Debug.LogWarning("UpgradeManager is missing DefenderAttack reference.");
                    return;
                }

                defenderAttack.IncreaseDamage(selectedUpgrade.amount);
                break;

            case UpgradeType.DefenderRange:
                if (defenderAttack == null)
                {
                    Debug.LogWarning("UpgradeManager is missing DefenderAttack reference.");
                    return;
                }

                defenderAttack.IncreaseRange(selectedUpgrade.amount);
                break;

            case UpgradeType.CastleMaxHealth:
                if (castleHealth == null)
                {
                    Debug.LogWarning("UpgradeManager is missing CastleHealth reference.");
                    return;
                }

                castleHealth.IncreaseMaxHealth(selectedUpgrade.amount);
                break;

            case UpgradeType.CastleHeal:
                if (castleHealth == null)
                {
                    Debug.LogWarning("UpgradeManager is missing CastleHealth reference.");
                    return;
                }

                castleHealth.Heal(selectedUpgrade.amount);
                break;

            case UpgradeType.DefenderAttackSpeed:
                if (defenderAttack == null)
                {
                    Debug.LogWarning("UpgradeManager is missing DefenderAttack reference.");
                    return;
                }

                defenderAttack.ReduceAttackDelay(selectedUpgrade.amount);
                break;
            case UpgradeType.FreezeAbilityUnlock:
                FreezeAbilityController.UnlockForRun();
                break;
            case UpgradeType.CandyShowerAbilityUnlock:
                CandyShowerAbilityController.UnlockForRun();
                break;
            case UpgradeType.SoldierDefenderRecruit:
                DefenderRosterManager.RecruitForRun(DefenderType.Soldier);
                break;
            case UpgradeType.WarriorDefenderRecruit:
                DefenderRosterManager.RecruitForRun(DefenderType.Warrior);
                break;
            case UpgradeType.WizardDefenderRecruit:
                DefenderRosterManager.RecruitForRun(DefenderType.Wizard);
                break;
            case UpgradeType.BomberDefenderRecruit:
                DefenderRosterManager.RecruitForRun(DefenderType.Bomber);
                break;
            case UpgradeType.EmotionalDamageAbilityUnlock:
                EmotionalDamageAbilityController.UnlockForRun();
                break;
            default:
                Debug.Log("Upgrade type not implemented yet: " + selectedUpgrade.upgradeType);
                break;
        }

        // Fade the upgrade panel out after one card is selected, matching the
        // fade-in when the cards appeared instead of popping away.
        UIPanelTransition.Hide(upgradePanel.gameObject);
        IsUpgradeMenuOpen = false;
        if (!PauseMenu.KeepPausedAfterUpgradeSelection(timeScaleBeforeUpgradeSelection))
        {
            Time.timeScale = timeScaleBeforeUpgradeSelection;
        }

        // Continue to the next wave after the upgrade selection.
        if (waveManager == null)
        {
            Debug.LogWarning("UpgradeManager is missing WaveManager reference.");
            return;
        }

        StartCoroutine(waveManager.StartNextWaveAfterDelay());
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

        ConfigureUpgradeOverlay(upgradePanel);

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

    private Transform FindExistingUpgradePanel()
    {
        UpgradeCardUI[] existingCards = FindObjectsByType<UpgradeCardUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (existingCards.Length > 0)
        {
            Transform commonParent = existingCards[0].transform.parent;
            if (commonParent != null)
            {
                return commonParent;
            }
        }

        RectTransform[] rectTransforms = FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < rectTransforms.Length; i++)
        {
            if (rectTransforms[i].name == "UpgradePanel")
            {
                return rectTransforms[i];
            }
        }

        return null;
    }

    private Transform CreateFallbackUpgradePanel()
    {
        Canvas canvas = FindGameplayCanvas();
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

    private Canvas FindGameplayCanvas()
    {
        PauseMenu pauseMenu = FindAnyObjectByType<PauseMenu>();
        if (pauseMenu != null)
        {
            Canvas pauseCanvas = pauseMenu.GetComponent<Canvas>();
            if (pauseCanvas != null)
            {
                return pauseCanvas;
            }
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i].isRootCanvas &&
                canvases[i].gameObject.scene == gameObject.scene)
            {
                return canvases[i];
            }
        }

        return null;
    }

    private static void ConfigureUpgradeOverlay(Transform panel)
    {
        if (panel == null)
        {
            return;
        }

        Canvas panelCanvas = panel.GetComponent<Canvas>();
        if (panelCanvas == null)
        {
            panelCanvas = panel.gameObject.AddComponent<Canvas>();
        }

        panelCanvas.overrideSorting = true;
        panelCanvas.sortingOrder = UpgradeOverlaySortingOrder;

        if (panel.GetComponent<GraphicRaycaster>() == null)
        {
            panel.gameObject.AddComponent<GraphicRaycaster>();
        }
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

        TextMeshProUGUI title = CreateCardText(cardRect, "Title", new Vector2(0f, 92f), new Vector2(210f, 38f), 22f, FontStyles.Bold);
        Image icon = CreateCardIcon(cardRect);
        TextMeshProUGUI rarity = CreateCardText(cardRect, "Rarity", new Vector2(0f, 18f), new Vector2(180f, 28f), 17f, FontStyles.Normal);
        TextMeshProUGUI description = CreateCardText(cardRect, "Description", new Vector2(0f, -62f), new Vector2(210f, 100f), 17f, FontStyles.Normal);
        description.textWrappingMode = TextWrappingModes.Normal;

        UpgradeCardUI cardUi = cardObject.GetComponent<UpgradeCardUI>();
        cardUi.ConfigureTextReferences(title, description, rarity);
        cardUi.ConfigureIconReference(icon);
        cardUi.SetManager(this);
    }

    private Image CreateCardIcon(RectTransform parent)
    {
        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.SetParent(parent, false);
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(58f, 58f);
        iconRect.anchoredPosition = new Vector2(0f, 53f);

        Image icon = iconObject.GetComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        return icon;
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

    public void RegisterRuntimeUpgrades(UpgradeData[] upgrades)
    {
        if (upgrades == null || upgrades.Length == 0)
        {
            return;
        }

        List<UpgradeData> combined = new List<UpgradeData>();
        if (allUpgrades != null)
        {
            combined.AddRange(allUpgrades);
        }

        for (int i = 0; i < upgrades.Length; i++)
        {
            if (upgrades[i] != null)
            {
                combined.Add(upgrades[i]);
            }
        }

        allUpgrades = combined.ToArray();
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

        return rarity == UpgradeRarity.Mystic ? 2 : 0;
    }

    private bool IsUpgradeAvailableThisRun(UpgradeData upgradeData)
    {
        if (upgradeData.upgradeType == UpgradeType.FreezeAbilityUnlock && FreezeAbilityController.IsUnlockedForRun)
        {
            return false;
        }

        if (upgradeData.upgradeType == UpgradeType.CandyShowerAbilityUnlock && CandyShowerAbilityController.IsUnlockedForRun)
        {
            return false;
        }

        if (upgradeData.upgradeType == UpgradeType.EmotionalDamageAbilityUnlock && EmotionalDamageAbilityController.IsUnlockedForRun)
        {
            return false;
        }

        if (upgradeData.upgradeType == UpgradeType.SoldierDefenderRecruit)
        {
            return DefenderRosterManager.CanRecruitForRun(DefenderType.Soldier);
        }

        if (upgradeData.upgradeType == UpgradeType.WarriorDefenderRecruit)
        {
            return DefenderRosterManager.CanRecruitForRun(DefenderType.Warrior);
        }

        if (upgradeData.upgradeType == UpgradeType.WizardDefenderRecruit)
        {
            return DefenderRosterManager.CanRecruitForRun(DefenderType.Wizard);
        }

        if (upgradeData.upgradeType == UpgradeType.BomberDefenderRecruit)
        {
            return DefenderRosterManager.CanRecruitForRun(DefenderType.Bomber);
        }

        return true;
    }
}
