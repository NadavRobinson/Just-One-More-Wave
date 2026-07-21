using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections.Generic;

// Purpose: Controls the Main Menu scene UI.
// Handles switching between the menu panels (Main / How to Play / Settings / Shop)
// and delegates scene changes + quitting to SceneLoader.
public class MainMenuController : MonoBehaviour
{
    [Header("Scene Loader")]
    [SerializeField] private SceneLoader sceneLoader;

    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject shopPanel;

    private TMP_FontAsset sharedMenuFont;
    private readonly Dictionary<PermanentUpgradeId, Button> shopButtons = new Dictionary<PermanentUpgradeId, Button>();
    private readonly Dictionary<PermanentUpgradeId, TextMeshProUGUI> shopButtonTexts = new Dictionary<PermanentUpgradeId, TextMeshProUGUI>();
    private int lastDisplayedTotalCurrency = int.MinValue;
    private bool lastDisplayedInfiniteCurrency;

    private void Start()
    {
        EnsureSharedMenuFont();
        EnsureShopUi();
        EnsureHowToPlayUi();
        EnsureQuitButtonLabel();

        // Always begin on the main panel with the others hidden.
        ShowMainPanel();
    }

    private void Update()
    {
        if (shopPanel == null || !shopPanel.activeInHierarchy)
        {
            return;
        }

        int currentCurrency = RunProgressionManager.TotalCurrency;
        bool hasInfiniteCurrency = GameCheatSettings.HasInfiniteCurrency;
        if (currentCurrency != lastDisplayedTotalCurrency || hasInfiniteCurrency != lastDisplayedInfiniteCurrency)
        {
            RefreshShopPanelText();
        }
    }

    // Capture the font used by the main menu buttons so panels built at
    // runtime (Shop / How to Play) share the exact same typeface.
    private void EnsureSharedMenuFont()
    {
        if (sharedMenuFont != null || mainPanel == null)
        {
            return;
        }

        TextMeshProUGUI existingText = mainPanel.GetComponentInChildren<TextMeshProUGUI>(true);
        if (existingText != null)
        {
            sharedMenuFont = existingText.font;
        }
    }

    // --- Play ---
    // Hooked to the Play button. Starts a new run by loading the gameplay scene.
    public void OnPlayButton()
    {
        if (sceneLoader == null)
        {
            Debug.LogWarning("MainMenuController is missing a SceneLoader reference.");
            return;
        }

        sceneLoader.LoadGameplay();
    }

    // --- Exit ---
    // Hooked to the Exit button.
    public void OnExitButton()
    {
        if (sceneLoader == null)
        {
            Debug.LogWarning("MainMenuController is missing a SceneLoader reference.");
            return;
        }

        sceneLoader.QuitGame();
    }

    // --- Panel navigation ---
    // Show only the main buttons panel.
    public void ShowMainPanel()
    {
        SetPanel(mainPanel, true);
        SetPanel(howToPlayPanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(shopPanel, false);
    }

    // Show the How to Play panel (issue #2 content lives here).
    public void ShowHowToPlayPanel()
    {
        SetPanel(mainPanel, false);
        SetPanel(howToPlayPanel, true);
        SetPanel(settingsPanel, false);
        SetPanel(shopPanel, false);
    }

    // Show the Settings panel (issue #3 content lives here).
    public void ShowSettingsPanel()
    {
        SetPanel(mainPanel, false);
        SetPanel(howToPlayPanel, false);
        SetPanel(settingsPanel, true);
        SetPanel(shopPanel, false);
    }

    // Show the shop panel with the current run currency summary.
    public void ShowShopPanel()
    {
        EnsureShopUi();
        RefreshShopPanelText();

        SetPanel(mainPanel, false);
        SetPanel(howToPlayPanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(shopPanel, true);
    }

    // Safely toggle a panel that may not be assigned yet.
    // Showing a panel fades it in; hiding is immediate.
    private void SetPanel(GameObject panel, bool visible)
    {
        if (panel == null)
        {
            return;
        }

        if (visible)
        {
            UIPanelTransition.Show(panel);
        }
        else
        {
            panel.SetActive(false);
        }
    }

    private void EnsureShopUi()
    {
        if (mainPanel == null)
        {
            return;
        }

        EnsureSharedMenuFont();

        if (shopPanel == null)
        {
            shopPanel = FindPanelByName("ShopPanel");
        }

        if (shopPanel == null)
        {
            shopPanel = CreateShopPanel();
        }

        EnsureShopButton();
    }

    private void EnsureShopButton()
    {
        if (mainPanel == null)
        {
            return;
        }

        Transform existingButton = mainPanel.transform.Find("ShopButton");
        if (existingButton != null)
        {
            return;
        }

        RectTransform templateRect = FindButtonTemplateRect();
        if (templateRect == null)
        {
            return;
        }

        CreateMenuButton(
            "ShopButton",
            mainPanel.transform,
            templateRect,
            new Vector2(0f, -180f),
            "Shop",
            ShowShopPanel);
    }

    private GameObject CreateShopPanel()
    {
        Transform parent = mainPanel.transform.parent;
        if (parent == null)
        {
            return null;
        }

        GameObject panelObject = new GameObject("ShopPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.SetParent(parent, false);
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.05f, 0.06f, 0.09f, 0.92f);

        CreatePanelTitle(panelRect, "ShopTitle", "Upgrade Shop", new Vector2(0f, 340f), 60f);
        CreatePanelTextBlock(panelRect, "ShopStatsText", new Vector2(0f, 255f), new Vector2(760f, 110f), 24f, TextAlignmentOptions.Center);
        CreatePanelTextBlock(panelRect, "ShopInfoText", new Vector2(0f, 185f), new Vector2(960f, 70f), 19f, TextAlignmentOptions.Center);
        CreateUpgradeTree(panelRect);
        CreateResetButton(panelRect);
        CreateBackButton(panelRect);

        panelObject.SetActive(false);
        return panelObject;
    }

    // --- How to Play (issue #2) ---
    // Build the How to Play panel at runtime so it reuses the main menu's
    // font, button sprites, and shared backdrop without hand-editing the scene.
    private void EnsureHowToPlayUi()
    {
        if (mainPanel == null)
        {
            return;
        }

        EnsureSharedMenuFont();

        if (howToPlayPanel == null)
        {
            howToPlayPanel = FindPanelByName("HowToPlayPanel");
        }

        if (howToPlayPanel == null)
        {
            howToPlayPanel = CreateHowToPlayPanel();
        }
    }

    private GameObject CreateHowToPlayPanel()
    {
        Transform parent = mainPanel.transform.parent;
        if (parent == null)
        {
            return null;
        }

        GameObject panelObject = new GameObject("HowToPlayPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.SetParent(parent, false);
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // Light scrim only: keeps the main menu background visible behind the
        // text while dimming it enough to stay readable.
        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.04f, 0.05f, 0.08f, 0.66f);

        CreatePanelTitle(panelRect, "HowToPlayTitle", "How to Play", new Vector2(0f, 400f), 66f);

        GameObject bodyObject = new GameObject("HowToPlayBody", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform bodyRect = bodyObject.GetComponent<RectTransform>();
        bodyRect.SetParent(panelRect, false);
        bodyRect.anchorMin = new Vector2(0.5f, 0.5f);
        bodyRect.anchorMax = new Vector2(0.5f, 0.5f);
        bodyRect.pivot = new Vector2(0.5f, 0.5f);
        bodyRect.sizeDelta = new Vector2(1200f, 700f);
        bodyRect.anchoredPosition = new Vector2(0f, -10f);

        TextMeshProUGUI bodyText = bodyObject.GetComponent<TextMeshProUGUI>();
        bodyText.font = sharedMenuFont;
        bodyText.fontSize = 30f;
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.color = new Color(0.90f, 0.90f, 0.84f, 1f);
        bodyText.enableWordWrapping = true;
        bodyText.lineSpacing = 6f;
        // Section headers are drawn larger and in the menu's gold accent so
        // they read as distinct headings above each block of body text.
        const string headerOpen = "<size=42><b><color=#E9C978>";
        const string headerClose = "</color></b></size>";
        bodyText.text =
            headerOpen + "GOAL" + headerClose + "\n" +
            "Defend your castle from the waves of enemies marching in from the left. Survive as long as you can!\n\n" +
            headerOpen + "CONTROLS" + headerClose + "\n" +
            "Aim  —  Move the mouse to point your crosshair.\n" +
            "Shoot  —  Left Mouse Button fires an arrow toward the crosshair.\n" +
            "Abilities  —  After unlocking their cards: Q freezes, W rains candy, and E arms Emotional Damage; click the target area to cast it.\n\n" +
            headerOpen + "MECHANICS" + headerClose + "\n" +
            "Enemies damage the castle when they reach it. If its health drops to zero, the castle falls and the run ends.\n" +
            "After each wave, choose one of three upgrade cards to grow stronger before the next wave begins.\n" +
            "Surviving waves also earns gold to spend in the Shop on permanent upgrades that carry across every run.";

        // Reuse the menu button style for a matching Back button.
        RectTransform templateRect = FindButtonTemplateRect();
        if (templateRect != null)
        {
            CreateMenuButton(
                "BackButton",
                panelRect,
                templateRect,
                new Vector2(0f, -430f),
                "Back",
                ShowMainPanel);
        }

        panelObject.SetActive(false);
        return panelObject;
    }

    private void CreatePanelTextBlock(
        RectTransform parent,
        string objectName,
        Vector2 anchoredPosition,
        Vector2 size,
        float fontSize,
        TextAlignmentOptions alignment)
    {
        GameObject bodyObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform bodyRect = bodyObject.GetComponent<RectTransform>();
        bodyRect.SetParent(parent, false);
        bodyRect.anchorMin = new Vector2(0.5f, 0.5f);
        bodyRect.anchorMax = new Vector2(0.5f, 0.5f);
        bodyRect.pivot = new Vector2(0.5f, 0.5f);
        bodyRect.sizeDelta = size;
        bodyRect.anchoredPosition = anchoredPosition;

        TextMeshProUGUI bodyText = bodyObject.GetComponent<TextMeshProUGUI>();
        bodyText.font = sharedMenuFont;
        bodyText.fontSize = fontSize;
        bodyText.alignment = alignment;
        bodyText.color = new Color(0.88f, 0.88f, 0.82f, 1f);
        bodyText.enableWordWrapping = true;
    }

    private void CreateUpgradeTree(RectTransform parent)
    {
        shopButtons.Clear();
        shopButtonTexts.Clear();

        RectTransform templateRect = FindButtonTemplateRect();
        if (templateRect == null)
        {
            return;
        }

        for (int i = 0; i < PermanentUpgradeManager.AllDefinitions.Count; i++)
        {
            PermanentUpgradeDefinition definition = PermanentUpgradeManager.AllDefinitions[i];
            GameObject buttonObject = CreateMenuButton(
                definition.Id.ToString() + "Button",
                parent,
                templateRect,
                definition.AnchoredPosition,
                string.Empty,
                () => TryPurchaseUpgrade(definition.Id));

            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            if (buttonRect != null)
            {
                buttonRect.sizeDelta = new Vector2(170f, 74f);
            }

            Button button = buttonObject.GetComponent<Button>();
            TextMeshProUGUI buttonText = buttonObject.GetComponentInChildren<TextMeshProUGUI>(true);

            if (buttonText != null)
            {
                buttonText.fontSize = definition.Id == PermanentUpgradeId.ShopUnlock ? 18f : 16f;
            }

            if (button != null)
            {
                shopButtons[definition.Id] = button;
            }

            if (buttonText != null)
            {
                shopButtonTexts[definition.Id] = buttonText;
            }
        }
    }

    private void CreateBackButton(RectTransform parent)
    {
        RectTransform templateRect = FindButtonTemplateRect();
        if (templateRect == null)
        {
            return;
        }

        CreateMenuButton(
            "BackButton",
            parent,
            templateRect,
            new Vector2(0f, -560f),
            "Back",
            ShowMainPanel);
    }

    private void CreateResetButton(RectTransform parent)
    {
        RectTransform templateRect = FindButtonTemplateRect();
        if (templateRect == null)
        {
            return;
        }

        GameObject buttonObject = CreateMenuButton(
            "ResetShopButton",
            parent,
            templateRect,
            new Vector2(320f, -560f),
            "Reset Shop",
            ResetShopProgress);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        if (buttonRect != null)
        {
            buttonRect.sizeDelta = new Vector2(260f, templateRect.sizeDelta.y);
        }
    }

    private void CreatePanelTitle(RectTransform parent, string objectName, string text, Vector2 anchoredPosition, float fontSize)
    {
        GameObject titleObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.SetParent(parent, false);
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = new Vector2(900f, 100f);
        titleRect.anchoredPosition = anchoredPosition;

        TextMeshProUGUI titleText = titleObject.GetComponent<TextMeshProUGUI>();
        titleText.font = sharedMenuFont;
        titleText.fontSize = fontSize;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.94f, 0.90f, 0.78f, 1f);
        titleText.text = text;
    }

    private void RefreshShopPanelText()
    {
        if (shopPanel == null)
        {
            return;
        }

        TextMeshProUGUI statsText = shopPanel.transform.Find("ShopStatsText")?.GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI infoText = shopPanel.transform.Find("ShopInfoText")?.GetComponent<TextMeshProUGUI>();

        if (statsText == null || infoText == null)
        {
            return;
        }

        statsText.text =
            "TOTAL GOLD: " + RunProgressionManager.TotalCurrency +
            "\nLAST RUN REWARD: " + RunProgressionManager.LastRunReward +
            "\nBEST RECENT WAVE: " + RunProgressionManager.LastWaveReached;

        int startingWave = PermanentUpgradeManager.GetStartingWave();
        infoText.text =
            "Permanent upgrades are the next step." +
            "\nUnlock the tree first, then build each branch toward stronger runs." +
            "\nCurrent run start: wave " + startingWave + "." +
            "\nReset Shop refunds all spent gold and clears permanent upgrades.";

        lastDisplayedTotalCurrency = RunProgressionManager.TotalCurrency;
        lastDisplayedInfiniteCurrency = GameCheatSettings.HasInfiniteCurrency;

        RefreshUpgradeButtons();
    }

    public void RefreshShopForCheats()
    {
        RefreshShopPanelText();
    }

    private void RefreshUpgradeButtons()
    {
        foreach (KeyValuePair<PermanentUpgradeId, Button> pair in shopButtons)
        {
            PermanentUpgradeDefinition definition = PermanentUpgradeManager.GetDefinition(pair.Key);
            Button button = pair.Value;
            TextMeshProUGUI buttonText = shopButtonTexts.ContainsKey(pair.Key) ? shopButtonTexts[pair.Key] : null;

            bool isOwned = PermanentUpgradeManager.IsOwned(pair.Key);
            bool isUnlocked = PermanentUpgradeManager.IsUnlockedForPurchase(pair.Key);
            bool canBuy = PermanentUpgradeManager.CanPurchase(pair.Key);
            int currentLevel = PermanentUpgradeManager.GetLevel(pair.Key);

            if (button != null)
            {
                button.interactable = canBuy;
            }

            if (buttonText == null)
            {
                continue;
            }

            string status;
            if (definition.IsRepeatable)
            {
                status = isUnlocked
                    ? "LV " + currentLevel + " | " + PermanentUpgradeManager.GetCurrentCost(pair.Key) + "G"
                    : "LOCKED";
            }
            else if (isOwned)
            {
                status = "OWNED";
            }
            else if (!isUnlocked)
            {
                status = definition.RequiredDefenderDiscovery.HasValue &&
                         !DefenderRosterManager.HasDiscoveredCard(definition.RequiredDefenderDiscovery.Value)
                    ? "FIND MYSTIC CARD"
                    : "LOCKED";
            }
            else
            {
                status = definition.Cost + "G";
            }

            buttonText.text = definition.Name + "\n" + status;
        }
    }

    private void TryPurchaseUpgrade(PermanentUpgradeId upgradeId)
    {
        if (!PermanentUpgradeManager.TryPurchase(upgradeId))
        {
            RefreshShopPanelText();
            return;
        }

        RefreshShopPanelText();
    }

    private void ResetShopProgress()
    {
        PermanentUpgradeManager.RefundAndResetAll();
        RefreshShopPanelText();
    }

    private GameObject CreateMenuButton(
        string objectName,
        Transform parent,
        RectTransform templateRect,
        Vector2 anchoredPosition,
        string label,
        UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rectTransform = buttonObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        rectTransform.anchorMin = templateRect.anchorMin;
        rectTransform.anchorMax = templateRect.anchorMax;
        rectTransform.pivot = templateRect.pivot;
        rectTransform.sizeDelta = templateRect.sizeDelta;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.localScale = Vector3.one;

        Image image = buttonObject.GetComponent<Image>();
        Button button = buttonObject.GetComponent<Button>();
        CopyTemplateButtonStyle(templateRect.gameObject, image, button);

        // Match the scene buttons: play the shared UI click when pressed.
        buttonObject.AddComponent<UIButtonSound>();

        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }

        GameObject textObject = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(rectTransform, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI labelText = textObject.GetComponent<TextMeshProUGUI>();
        CopyTemplateTextStyle(templateRect.gameObject, labelText);
        labelText.text = label;

        return buttonObject;
    }

    private void CopyTemplateButtonStyle(GameObject templateButton, Image targetImage, Button targetButton)
    {
        Image templateImage = templateButton.GetComponent<Image>();
        Button templateButtonComponent = templateButton.GetComponent<Button>();

        if (templateImage != null)
        {
            targetImage.sprite = templateImage.sprite;
            targetImage.type = templateImage.type;
            targetImage.color = templateImage.color;
            targetImage.material = templateImage.material;
        }

        if (templateButtonComponent != null)
        {
            targetButton.transition = templateButtonComponent.transition;
            targetButton.colors = templateButtonComponent.colors;
            targetButton.spriteState = templateButtonComponent.spriteState;
            targetButton.animationTriggers = templateButtonComponent.animationTriggers;
            targetButton.targetGraphic = targetImage;
        }
    }

    private void CopyTemplateTextStyle(GameObject templateButton, TextMeshProUGUI targetText)
    {
        TextMeshProUGUI templateText = templateButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (templateText == null)
        {
            if (sharedMenuFont != null)
            {
                targetText.font = sharedMenuFont;
            }

            targetText.alignment = TextAlignmentOptions.Center;
            targetText.fontSize = 50f;
            targetText.color = Color.white;
            return;
        }

        targetText.font = templateText.font;
        targetText.fontSharedMaterial = templateText.fontSharedMaterial;
        targetText.fontSize = templateText.fontSize;
        targetText.fontStyle = templateText.fontStyle;
        targetText.alignment = templateText.alignment;
        targetText.color = templateText.color;
        targetText.enableWordWrapping = templateText.enableWordWrapping;
    }

    private RectTransform FindButtonTemplateRect()
    {
        if (mainPanel == null)
        {
            return null;
        }

        Transform playButton = mainPanel.transform.Find("PlayButton");
        return playButton as RectTransform;
    }

    private GameObject FindPanelByName(string panelName)
    {
        Transform parent = mainPanel != null ? mainPanel.transform.parent : null;
        if (parent == null)
        {
            return null;
        }

        Transform panelTransform = parent.Find(panelName);
        return panelTransform != null ? panelTransform.gameObject : null;
    }

    private void EnsureQuitButtonLabel()
    {
        if (mainPanel == null)
        {
            return;
        }

        Transform exitButton = mainPanel.transform.Find("ExitButton");
        if (exitButton == null)
        {
            return;
        }

        // Sit the Quit button below the Shop button so Shop reads above Quit.
        RectTransform exitRect = exitButton as RectTransform;
        if (exitRect != null)
        {
            exitRect.anchoredPosition = new Vector2(exitRect.anchoredPosition.x, -270f);
        }

        TextMeshProUGUI exitText = exitButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (exitText != null)
        {
            exitText.text = "Quit to Desktop";
            exitText.enableWordWrapping = false;
            exitText.fontSize = Mathf.Min(exitText.fontSize, 34f);
        }
    }
}
