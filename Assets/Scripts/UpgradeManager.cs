using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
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

    [Header("Upgrade Card Frames")]
    [SerializeField] private Sprite commonCardFrame;
    [SerializeField] private Sprite rareCardFrame;
    [SerializeField] private Sprite epicCardFrame;
    [SerializeField] private Sprite legendaryCardFrame;
    [SerializeField] private Sprite[] finishedCardSprites;

    [Header("Wave Reference")]
    [SerializeField] private WaveManager waveManager;

    [SerializeField] private CastleHealth castleHealth;

    private UpgradeCardUI[] cardSlots;
    private readonly Dictionary<GameObject, bool> gameplayHudVisibility = new Dictionary<GameObject, bool>();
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
        HideGameplayHud();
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

        RestoreGameplayHud();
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
        RestoreGameplayHud();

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

        // Applying the upgrade must never be able to abort this method: the card is
        // already spent, so bailing out early would leave the panel open forever and
        // the next wave would never start.
        ApplyUpgrade(selectedUpgrade);

        // Fade the upgrade panel out after one card is selected, matching the
        // fade-in when the cards appeared instead of popping away.
        if (upgradePanel != null)
        {
            UIPanelTransition.Hide(upgradePanel.gameObject);
        }

        RestoreGameplayHud();
        IsUpgradeMenuOpen = false;

        if (!PauseMenu.KeepPausedAfterUpgradeSelection(timeScaleBeforeUpgradeSelection))
        {
            Time.timeScale = timeScaleBeforeUpgradeSelection;
        }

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
            case UpgradeType.ArcherDefenderRecruit:
                DefenderRosterManager.RecruitForRun(DefenderType.Archer);
                break;
            case UpgradeType.EmotionalDamageAbilityUnlock:
                EmotionalDamageAbilityController.UnlockForRun();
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

        ConfigureUpgradeOverlay(upgradePanel);

        RectTransform panelRect = upgradePanel as RectTransform;
        if (panelRect != null)
        {
            EnsureUpgradeOverlayBackground(panelRect);
        }

        if (cardSlots == null || cardSlots.Length == 0)
        {
            RefreshCardSlots();
        }

        if (cardSlots == null || cardSlots.Length == 0)
        {
            if (panelRect != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    CreateFallbackCard(panelRect, i);
                }

                RefreshCardSlots();
            }
        }

        return cardSlots != null && cardSlots.Length > 0;
    }

    private void LateUpdate()
    {
        if (IsUpgradeMenuOpen)
        {
            HideGameplayHud();
        }
    }

    private void HideGameplayHud()
    {
        if (upgradePanel == null || upgradePanel.parent == null)
        {
            return;
        }

        Transform safeArea = upgradePanel.parent;
        for (int i = 0; i < safeArea.childCount; i++)
        {
            GameObject sibling = safeArea.GetChild(i).gameObject;
            if (sibling == upgradePanel.gameObject)
            {
                continue;
            }

            if (!gameplayHudVisibility.ContainsKey(sibling))
            {
                gameplayHudVisibility.Add(sibling, sibling.activeSelf);
            }

            sibling.SetActive(false);
        }
    }

    private void RestoreGameplayHud()
    {
        foreach (KeyValuePair<GameObject, bool> entry in gameplayHudVisibility)
        {
            if (entry.Key != null)
            {
                entry.Key.SetActive(entry.Value);
            }
        }

        gameplayHudVisibility.Clear();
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
            cardSlots[i].ConfigureFrameSprites(
                commonCardFrame,
                rareCardFrame,
                epicCardFrame,
                legendaryCardFrame);
            cardSlots[i].ConfigureFinishedCardSprites(finishedCardSprites);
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
        Canvas canvas = FindGameplayCanvas();
        if (canvas == null)
        {
            return null;
        }

        // UI buttons silently stop responding without an EventSystem.
        EnsureEventSystem();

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

    private static void EnsureUpgradeOverlayBackground(RectTransform panel)
    {
        Transform existingBackdrop = panel.Find("UpgradeBackdrop");
        if (existingBackdrop != null)
        {
            existingBackdrop.SetAsFirstSibling();
            return;
        }

        GameObject backdropObject = new GameObject("UpgradeBackdrop", typeof(RectTransform), typeof(Image));
        RectTransform backdropRect = backdropObject.GetComponent<RectTransform>();
        backdropRect.SetParent(panel, false);
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.anchoredPosition = Vector2.zero;
        backdropRect.sizeDelta = Vector2.zero;
        backdropRect.SetAsFirstSibling();

        Image backdrop = backdropObject.GetComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.6f);
        backdrop.raycastTarget = true;
    }

    private void CreateFallbackCard(RectTransform parent, int index)
    {
        GameObject cardObject = new GameObject("UpgradeCard" + (index + 1), typeof(RectTransform), typeof(Image), typeof(Button), typeof(UpgradeCardUI));
        RectTransform cardRect = cardObject.GetComponent<RectTransform>();
        cardRect.SetParent(parent, false);
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(280f, 420f);
        cardRect.anchoredPosition = new Vector2((index - 1) * 290f, -10f);

        Image cardImage = cardObject.GetComponent<Image>();
        cardImage.sprite = commonCardFrame;
        cardImage.type = Image.Type.Simple;
        cardImage.color = Color.white;
        cardImage.raycastTarget = true;

        Button button = cardObject.GetComponent<Button>();
        button.targetGraphic = cardImage;
        ColorBlock buttonColors = button.colors;
        buttonColors.normalColor = Color.white;
        buttonColors.highlightedColor = Color.white;
        buttonColors.selectedColor = Color.white;
        buttonColors.pressedColor = new Color(0.9f, 0.86f, 0.78f, 1f);
        button.colors = buttonColors;

        TextMeshProUGUI title = CreateCardText(cardRect, "Title", new Vector2(0f, 118f), new Vector2(160f, 48f), 17f, FontStyles.Bold);
        title.textWrappingMode = TextWrappingModes.Normal;
        title.overflowMode = TextOverflowModes.Truncate;
        title.maxVisibleLines = 2;

        TextMeshProUGUI rarity = CreateCardText(cardRect, "Rarity", new Vector2(0f, 80f), new Vector2(82f, 18f), 10f, FontStyles.Bold);
        rarity.textWrappingMode = TextWrappingModes.NoWrap;
        rarity.overflowMode = TextOverflowModes.Truncate;

        Image icon = CreateCardIcon(cardRect);
        TextMeshProUGUI description = CreateCardText(cardRect, "Description", new Vector2(0f, -34f), new Vector2(190f, 82f), 12.5f, FontStyles.Normal);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.overflowMode = TextOverflowModes.Truncate;
        description.lineSpacing = 2f;

        UpgradeCardUI cardUi = cardObject.GetComponent<UpgradeCardUI>();
        cardUi.ConfigureTextReferences(title, description, rarity);
        cardUi.ConfigureIconReference(icon);
        cardUi.ConfigureVisualReferences(
            cardImage,
            commonCardFrame,
            rareCardFrame,
            epicCardFrame,
            legendaryCardFrame);
        cardUi.ConfigureFinishedCardSprites(finishedCardSprites);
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
        iconRect.sizeDelta = new Vector2(72f, 72f);
        iconRect.anchoredPosition = new Vector2(0f, 43f);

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
        text.raycastTarget = false;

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

        if (upgradeData.upgradeType == UpgradeType.ArcherDefenderRecruit)
        {
            return DefenderRosterManager.CanRecruitForRun(DefenderType.Archer);
        }

        return true;
    }
}
