#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Globalization;
using UnityEngine;

public class CheatMenuController : MonoBehaviour
{
    private enum CheatTab
    {
        WaveCastle,
        Defender,
        Abilities,
        GoldShop,
        Enemies
    }

    private const float WindowWidth = 420f;
    private const float MaxWindowHeight = 700f;
    private const float LabelWidth = 185f;
    private const KeyCode ToggleKey = KeyCode.F1;

    private static readonly string[] TabLabels =
    {
        "Wave/Castle",
        "Defender",
        "Abilities",
        "Gold/Shop",
        "Enemies"
    };

    private Rect windowRect = new Rect(20f, 20f, WindowWidth, MaxWindowHeight);
    private Vector2 scrollPosition;
    private CheatTab selectedTab;
    private bool isVisible;
    private bool fieldsInitialized;

    private WaveManager waveManager;
    private DefenderAttack defenderAttack;
    private CastleHealth castleHealth;
    private UpgradeManager upgradeManager;

    private string enemyCountText = string.Empty;
    private string spawnDelayText = string.Empty;
    private string timeBetweenWavesText = string.Empty;
    private string enemyIncreasePerWaveText = string.Empty;
    private string cardsToShowText = string.Empty;

    private string defenderDamageText = string.Empty;
    private string defenderAttackDelayText = string.Empty;
    private string defenderRangeText = string.Empty;

    private string castleMaxHealthText = string.Empty;
    private string castleCurrentHealthText = string.Empty;

    private string totalCurrencyText = string.Empty;
    private string currentRunGoldText = string.Empty;
    private string pendingWaveGoldText = string.Empty;
    private string freezeCooldownText = string.Empty;
    private string candyShowerCooldownText = string.Empty;
    private string emotionalDamageCooldownText = string.Empty;

    private string enemyAttackDamageText = string.Empty;
    private string enemyMaxHealthText = string.Empty;
    private string enemyMoveSpeedText = string.Empty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateMenu()
    {
        if (FindAnyObjectByType<CheatMenuController>() != null)
        {
            return;
        }

        GameObject cheatMenuObject = new GameObject("CheatMenuController");
        DontDestroyOnLoad(cheatMenuObject);
        cheatMenuObject.AddComponent<CheatMenuController>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(ToggleKey))
        {
            isVisible = !isVisible;

            if (isVisible)
            {
                RefreshReferences();
                SyncFieldsFromGame();
            }
        }
    }

    private void OnGUI()
    {
        if (!isVisible)
        {
            GUI.Label(new Rect(20f, 20f, 220f, 25f), "Press F1 for cheat menu");
            return;
        }

        FitWindowToScreen();
        windowRect = GUI.Window(79131, windowRect, DrawWindow, "Cheat Menu");
        FitWindowToScreen();
    }

    private void FitWindowToScreen()
    {
        float screenWidth = Mathf.Max(1f, Screen.width);
        float screenHeight = Mathf.Max(1f, Screen.height);
        windowRect.width = Mathf.Min(WindowWidth, Mathf.Max(1f, screenWidth - 20f));
        windowRect.height = Mathf.Min(MaxWindowHeight, Mathf.Max(1f, screenHeight - 20f));
        windowRect.x = Mathf.Clamp(windowRect.x, 0f, Mathf.Max(0f, screenWidth - windowRect.width));
        windowRect.y = Mathf.Clamp(windowRect.y, 0f, Mathf.Max(0f, screenHeight - windowRect.height));
    }

    private void DrawWindow(int windowId)
    {
        DrawSpeedSection();
        GUILayout.Space(6f);

        int nextTab = GUILayout.Toolbar((int)selectedTab, TabLabels);
        if (nextTab != (int)selectedTab)
        {
            selectedTab = (CheatTab)nextTab;
            scrollPosition = Vector2.zero;
            SyncFieldsFromGame();
        }

        GUILayout.Space(6f);
        scrollPosition = GUILayout.BeginScrollView(
            scrollPosition,
            GUILayout.Width(windowRect.width - 10f),
            GUILayout.Height(Mathf.Max(100f, windowRect.height - 155f)));

        DrawSelectedTab();

        GUILayout.EndScrollView();

        GUILayout.Space(6f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Refresh"))
        {
            RefreshReferences();
            SyncFieldsFromGame();
        }

        if (GUILayout.Button("Close"))
        {
            isVisible = false;
        }
        GUILayout.EndHorizontal();

        GUI.DragWindow(new Rect(0f, 0f, WindowWidth, 24f));
    }

    private void DrawSpeedSection()
    {
        GUILayout.Label("Game Speed (available in every tab)");
        GUILayout.BeginHorizontal();
        DrawSpeedButton("x1", 1f);
        DrawSpeedButton("x2", 2f);
        DrawSpeedButton("x3", 3f);
        DrawSpeedButton("x5", 5f);
        DrawSpeedButton("x10", 10f);
        GUILayout.EndHorizontal();
        GUILayout.Label("Current time scale: " + Time.timeScale.ToString("0.##", CultureInfo.InvariantCulture));
    }

    private void DrawSelectedTab()
    {
        switch (selectedTab)
        {
            case CheatTab.WaveCastle:
                GUILayout.Label("Wave");
                DrawWaveSection();
                GUILayout.Space(12f);
                GUILayout.Label("Castle");
                DrawCastleSection();
                break;
            case CheatTab.Defender:
                GUILayout.Label("Active Defender");
                DrawDefenderSection();
                break;
            case CheatTab.Abilities:
                GUILayout.Label("Abilities");
                DrawAbilitySection();
                break;
            case CheatTab.GoldShop:
                GUILayout.Label("Gold");
                DrawProgressionSection();
                GUILayout.Space(12f);
                DrawShopDefenderSection();
                break;
            case CheatTab.Enemies:
                GUILayout.Label("Enemies");
                DrawEnemySection();
                break;
        }
    }

    private void DrawWaveSection()
    {
        if (waveManager == null || upgradeManager == null)
        {
            GUILayout.Label("Wave manager or upgrade manager not found.");
            return;
        }

        GUILayout.Label("Current wave: " + waveManager.WaveNumber);
        DrawTextFieldRow("Enemy count", ref enemyCountText);
        DrawTextFieldRow("Spawn delay", ref spawnDelayText);
        DrawTextFieldRow("Time between waves", ref timeBetweenWavesText);
        DrawTextFieldRow("Enemy increase / wave", ref enemyIncreasePerWaveText);
        DrawTextFieldRow("Upgrade cards", ref cardsToShowText);

        if (GUILayout.Button("Apply Wave Settings"))
        {
            ApplyWaveSettings();
        }
    }

    private void DrawDefenderSection()
    {
        if (defenderAttack == null)
        {
            GUILayout.Label("Defender not found.");
            return;
        }

        DrawTextFieldRow("Damage", ref defenderDamageText);
        DrawTextFieldRow("Attack delay", ref defenderAttackDelayText);
        DrawTextFieldRow("Range radius", ref defenderRangeText);

        if (GUILayout.Button("Apply Defender Settings"))
        {
            ApplyDefenderSettings();
        }
    }

    private void DrawCastleSection()
    {
        if (castleHealth == null)
        {
            GUILayout.Label("Castle not found.");
            return;
        }

        DrawTextFieldRow("Max health", ref castleMaxHealthText);
        DrawTextFieldRow("Current health", ref castleCurrentHealthText);

        if (GUILayout.Button("Apply Castle Settings"))
        {
            ApplyCastleSettings();
        }
    }

    private void DrawProgressionSection()
    {
        DrawTextFieldRow("Total gold", ref totalCurrencyText);
        DrawTextFieldRow("Run gold", ref currentRunGoldText);
        DrawTextFieldRow("Pending gold", ref pendingWaveGoldText);

        GameCheatSettings.HasInfiniteCurrency = GUILayout.Toggle(GameCheatSettings.HasInfiniteCurrency, "Infinite money");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Apply Money"))
        {
            ApplyProgressionSettings();
        }

        if (GUILayout.Button("+1000 Gold"))
        {
            RunProgressionManager.AddCurrency(1000);
            SyncFieldsFromGame();
        }
        GUILayout.EndHorizontal();
    }

    private void DrawShopDefenderSection()
    {
        GUILayout.Label("Shop & Defender Unlocks");
        GUILayout.Label("Reveal a defender to make its Shop node available. Own it to add it permanently to the party.");

        bool shopUnlocked = PermanentUpgradeManager.IsOwned(PermanentUpgradeId.ShopUnlock);
        bool requestedShopUnlocked = GUILayout.Toggle(shopUnlocked, "Shop upgrade tree unlocked");
        if (requestedShopUnlocked != shopUnlocked)
        {
            PermanentUpgradeManager.SetOwnedForCheat(PermanentUpgradeId.ShopUnlock, requestedShopUnlocked);
            RefreshShopUi();
        }

        if (GUILayout.Button("Reveal All Defender Cards in Shop"))
        {
            DefenderRosterManager.SetCardDiscoveredForCheat(DefenderType.Soldier, true);
            DefenderRosterManager.SetCardDiscoveredForCheat(DefenderType.Warrior, true);
            DefenderRosterManager.SetCardDiscoveredForCheat(DefenderType.Wizard, true);
            DefenderRosterManager.SetCardDiscoveredForCheat(DefenderType.Bomber, true);
            RefreshShopUi();
        }

        GUILayout.Space(8f);
        DrawDefenderUnlockRow(DefenderType.Soldier, PermanentUpgradeId.SoldierDefender);
        DrawDefenderUnlockRow(DefenderType.Warrior, PermanentUpgradeId.WarriorDefender);
        DrawDefenderUnlockRow(DefenderType.Wizard, PermanentUpgradeId.WizardDefender);
        DrawDefenderUnlockRow(DefenderType.Bomber, PermanentUpgradeId.BomberDefender);
    }

    private void DrawDefenderUnlockRow(DefenderType defenderType, PermanentUpgradeId upgradeId)
    {
        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label(defenderType.ToString());

        bool discovered = DefenderRosterManager.HasDiscoveredCard(defenderType);
        bool requestedDiscovery = GUILayout.Toggle(discovered, "Visible in Shop");
        if (requestedDiscovery != discovered)
        {
            DefenderRosterManager.SetCardDiscoveredForCheat(defenderType, requestedDiscovery);
            RefreshShopUi();
        }

        bool owned = PermanentUpgradeManager.IsOwned(upgradeId);
        bool requestedOwnership = GUILayout.Toggle(owned, "Permanently owned / party enabled");
        if (requestedOwnership != owned)
        {
            if (requestedOwnership)
            {
                DefenderRosterManager.SetCardDiscoveredForCheat(defenderType, true);
                PermanentUpgradeManager.SetOwnedForCheat(PermanentUpgradeId.ShopUnlock, true);
                if (!DefenderRosterManager.IsChoosingStarter)
                {
                    DefenderRosterManager.RecruitForRun(defenderType);
                }
            }

            PermanentUpgradeManager.SetOwnedForCheat(upgradeId, requestedOwnership);
            RefreshShopUi();
        }

        GUILayout.EndVertical();
    }

    private void DrawAbilitySection()
    {
        GUILayout.Label("Q - Freeze unlocked: " + (FreezeAbilityController.IsUnlockedForRun ? "Yes" : "No"));
        DrawTextFieldRow("Freeze cooldown", ref freezeCooldownText);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Unlock Freeze"))
        {
            FreezeAbilityController.UnlockForRun();
            SyncFieldsFromGame();
        }

        if (GUILayout.Button("Remove Freeze"))
        {
            FreezeAbilityController.LockForRun();
            SyncFieldsFromGame();
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Freeze Ready"))
        {
            FreezeAbilityController.SetCooldownRemaining(0f);
            SyncFieldsFromGame();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        GUILayout.Label("W - Candy Shower unlocked: " + (CandyShowerAbilityController.IsUnlockedForRun ? "Yes" : "No"));
        DrawTextFieldRow("Candy cooldown", ref candyShowerCooldownText);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Unlock Candy"))
        {
            CandyShowerAbilityController.UnlockForRun();
            SyncFieldsFromGame();
        }

        if (GUILayout.Button("Remove Candy"))
        {
            CandyShowerAbilityController.LockForRun();
            SyncFieldsFromGame();
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Candy Ready"))
        {
            CandyShowerAbilityController.SetCooldownRemaining(0f);
            SyncFieldsFromGame();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        GUILayout.Label("E - Emotional Damage unlocked: " + (EmotionalDamageAbilityController.IsUnlockedForRun ? "Yes" : "No"));
        DrawTextFieldRow("Emotional cooldown", ref emotionalDamageCooldownText);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Unlock Emotional"))
        {
            EmotionalDamageAbilityController.UnlockForRun();
            SyncFieldsFromGame();
        }

        if (GUILayout.Button("Remove Emotional"))
        {
            EmotionalDamageAbilityController.LockForRun();
            SyncFieldsFromGame();
        }
        GUILayout.EndHorizontal();

        if (GUILayout.Button("Emotional Ready"))
        {
            EmotionalDamageAbilityController.SetCooldownRemaining(0f);
            SyncFieldsFromGame();
        }

        if (GUILayout.Button("Apply Ability Cooldowns"))
        {
            ApplyAbilitySettings();
        }
    }

    private void DrawEnemySection()
    {
        DrawTextFieldRow("Attack damage", ref enemyAttackDamageText);
        DrawTextFieldRow("Max health", ref enemyMaxHealthText);
        DrawTextFieldRow("Move speed", ref enemyMoveSpeedText);

        if (GUILayout.Button("Apply Enemy Settings"))
        {
            ApplyEnemySettings();
        }
    }

    private void ApplyWaveSettings()
    {
        if (waveManager == null || upgradeManager == null)
        {
            return;
        }

        if (TryParseInt(enemyCountText, out int enemyCount))
        {
            waveManager.EnemyCount = enemyCount;
        }

        if (TryParseFloat(spawnDelayText, out float spawnDelay))
        {
            waveManager.SpawnDelay = spawnDelay;
        }

        if (TryParseFloat(timeBetweenWavesText, out float timeBetweenWaves))
        {
            waveManager.TimeBetweenWaves = timeBetweenWaves;
        }

        if (TryParseInt(enemyIncreasePerWaveText, out int enemyIncreasePerWave))
        {
            waveManager.EnemyIncreasePerWave = enemyIncreasePerWave;
        }

        if (TryParseInt(cardsToShowText, out int cardsToShow))
        {
            upgradeManager.CardsToShow = cardsToShow;
        }

        SyncFieldsFromGame();
    }

    private void ApplyDefenderSettings()
    {
        if (defenderAttack == null)
        {
            return;
        }

        if (TryParseInt(defenderDamageText, out int defenderDamage))
        {
            defenderAttack.Damage = defenderDamage;
        }

        if (TryParseFloat(defenderAttackDelayText, out float defenderAttackDelay))
        {
            defenderAttack.AttackDelay = defenderAttackDelay;
        }

        if (TryParseFloat(defenderRangeText, out float defenderRange))
        {
            defenderAttack.AttackRange = defenderRange;
        }

        SyncFieldsFromGame();
    }

    private void ApplyCastleSettings()
    {
        if (castleHealth == null)
        {
            return;
        }

        if (TryParseInt(castleMaxHealthText, out int castleMaxHealth))
        {
            castleHealth.MaxHealth = castleMaxHealth;
        }

        if (TryParseInt(castleCurrentHealthText, out int castleCurrentHealth))
        {
            castleHealth.CurrentHealth = castleCurrentHealth;
        }

        SyncFieldsFromGame();
    }

    private void ApplyProgressionSettings()
    {
        if (TryParseInt(totalCurrencyText, out int totalCurrency))
        {
            RunProgressionManager.SetTotalCurrency(totalCurrency);
        }

        if (TryParseInt(currentRunGoldText, out int currentRunGold))
        {
            RunProgressionManager.SetCurrentRunGold(currentRunGold);
        }

        if (TryParseInt(pendingWaveGoldText, out int pendingWaveGold))
        {
            RunProgressionManager.SetPendingWaveGold(pendingWaveGold);
        }

        SyncFieldsFromGame();
    }

    private void ApplyAbilitySettings()
    {
        if (TryParseFloat(freezeCooldownText, out float freezeCooldown))
        {
            FreezeAbilityController.SetCooldownRemaining(freezeCooldown);
        }

        if (TryParseFloat(candyShowerCooldownText, out float candyShowerCooldown))
        {
            CandyShowerAbilityController.SetCooldownRemaining(candyShowerCooldown);
        }

        if (TryParseFloat(emotionalDamageCooldownText, out float emotionalDamageCooldown))
        {
            EmotionalDamageAbilityController.SetCooldownRemaining(emotionalDamageCooldown);
        }

        SyncFieldsFromGame();
    }

    private void ApplyEnemySettings()
    {
        if (TryParseInt(enemyAttackDamageText, out int enemyAttackDamage))
        {
            GameCheatSettings.HasEnemyAttackDamageOverride = true;
            GameCheatSettings.EnemyAttackDamageOverride = enemyAttackDamage;

            EnemyAttack[] enemyAttacks = FindObjectsByType<EnemyAttack>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < enemyAttacks.Length; i++)
            {
                enemyAttacks[i].Damage = enemyAttackDamage;
            }
        }

        if (TryParseInt(enemyMaxHealthText, out int enemyMaxHealth))
        {
            GameCheatSettings.HasEnemyMaxHealthOverride = true;
            GameCheatSettings.EnemyMaxHealthOverride = enemyMaxHealth;

            EnemyHealth[] enemyHealthComponents = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < enemyHealthComponents.Length; i++)
            {
                enemyHealthComponents[i].SetMaxHealth(enemyMaxHealth);
                enemyHealthComponents[i].SetCurrentHealth(enemyMaxHealth);
            }
        }

        if (TryParseFloat(enemyMoveSpeedText, out float enemyMoveSpeed))
        {
            GameCheatSettings.HasEnemyMoveSpeedOverride = true;
            GameCheatSettings.EnemyMoveSpeedOverride = enemyMoveSpeed;

            PlayerMovement[] playerMovements = FindObjectsByType<PlayerMovement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < playerMovements.Length; i++)
            {
                playerMovements[i].MoveSpeed = enemyMoveSpeed;
            }
        }

        SyncFieldsFromGame();
    }

    private void RefreshReferences()
    {
        waveManager = FindAnyObjectByType<WaveManager>();
        defenderAttack = FindAnyObjectByType<DefenderAttack>(FindObjectsInactive.Include);
        castleHealth = FindAnyObjectByType<CastleHealth>();
        upgradeManager = FindAnyObjectByType<UpgradeManager>();
    }

    private void SyncFieldsFromGame()
    {
        RefreshReferences();

        if (!fieldsInitialized || waveManager != null)
        {
            enemyCountText = waveManager != null ? waveManager.EnemyCount.ToString(CultureInfo.InvariantCulture) : enemyCountText;
            spawnDelayText = waveManager != null ? waveManager.SpawnDelay.ToString("0.##", CultureInfo.InvariantCulture) : spawnDelayText;
            timeBetweenWavesText = waveManager != null ? waveManager.TimeBetweenWaves.ToString("0.##", CultureInfo.InvariantCulture) : timeBetweenWavesText;
            enemyIncreasePerWaveText = waveManager != null ? waveManager.EnemyIncreasePerWave.ToString(CultureInfo.InvariantCulture) : enemyIncreasePerWaveText;
        }

        if (!fieldsInitialized || upgradeManager != null)
        {
            cardsToShowText = upgradeManager != null ? upgradeManager.CardsToShow.ToString(CultureInfo.InvariantCulture) : cardsToShowText;
        }

        if (!fieldsInitialized || defenderAttack != null)
        {
            defenderDamageText = defenderAttack != null ? defenderAttack.Damage.ToString(CultureInfo.InvariantCulture) : defenderDamageText;
            defenderAttackDelayText = defenderAttack != null ? defenderAttack.AttackDelay.ToString("0.##", CultureInfo.InvariantCulture) : defenderAttackDelayText;
            defenderRangeText = defenderAttack != null ? defenderAttack.AttackRange.ToString("0.##", CultureInfo.InvariantCulture) : defenderRangeText;
        }

        if (!fieldsInitialized || castleHealth != null)
        {
            castleMaxHealthText = castleHealth != null ? castleHealth.MaxHealth.ToString(CultureInfo.InvariantCulture) : castleMaxHealthText;
            castleCurrentHealthText = castleHealth != null ? castleHealth.CurrentHealth.ToString(CultureInfo.InvariantCulture) : castleCurrentHealthText;
        }

        totalCurrencyText = RunProgressionManager.TotalCurrency.ToString(CultureInfo.InvariantCulture);
        currentRunGoldText = RunProgressionManager.CurrentRunGold.ToString(CultureInfo.InvariantCulture);
        pendingWaveGoldText = RunProgressionManager.PendingWaveGold.ToString(CultureInfo.InvariantCulture);
        freezeCooldownText = FreezeAbilityController.GetCooldownRemaining().ToString("0.##", CultureInfo.InvariantCulture);
        candyShowerCooldownText = CandyShowerAbilityController.GetCooldownRemaining().ToString("0.##", CultureInfo.InvariantCulture);
        emotionalDamageCooldownText = EmotionalDamageAbilityController.GetCooldownRemaining().ToString("0.##", CultureInfo.InvariantCulture);

        EnemyAttack firstEnemyAttack = FindAnyObjectByType<EnemyAttack>();
        EnemyHealth firstEnemyHealth = FindAnyObjectByType<EnemyHealth>();
        PlayerMovement firstPlayerMovement = FindAnyObjectByType<PlayerMovement>();

        enemyAttackDamageText = firstEnemyAttack != null
            ? firstEnemyAttack.Damage.ToString(CultureInfo.InvariantCulture)
            : (GameCheatSettings.HasEnemyAttackDamageOverride ? GameCheatSettings.EnemyAttackDamageOverride.ToString(CultureInfo.InvariantCulture) : enemyAttackDamageText);

        enemyMaxHealthText = firstEnemyHealth != null
            ? firstEnemyHealth.MaxHealth.ToString(CultureInfo.InvariantCulture)
            : (GameCheatSettings.HasEnemyMaxHealthOverride ? GameCheatSettings.EnemyMaxHealthOverride.ToString(CultureInfo.InvariantCulture) : enemyMaxHealthText);

        enemyMoveSpeedText = firstPlayerMovement != null
            ? firstPlayerMovement.MoveSpeed.ToString("0.##", CultureInfo.InvariantCulture)
            : (GameCheatSettings.HasEnemyMoveSpeedOverride ? GameCheatSettings.EnemyMoveSpeedOverride.ToString("0.##", CultureInfo.InvariantCulture) : enemyMoveSpeedText);

        if (!fieldsInitialized)
        {
            if (string.IsNullOrWhiteSpace(enemyAttackDamageText))
            {
                enemyAttackDamageText = "10";
            }

            if (string.IsNullOrWhiteSpace(enemyMaxHealthText))
            {
                enemyMaxHealthText = "3";
            }

            if (string.IsNullOrWhiteSpace(enemyMoveSpeedText))
            {
                enemyMoveSpeedText = "1";
            }
        }

        fieldsInitialized = true;
    }

    private void DrawSpeedButton(string label, float timeScale)
    {
        if (GUILayout.Button(label))
        {
            Time.timeScale = timeScale;
        }
    }

    private void DrawTextFieldRow(string label, ref string value)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(LabelWidth));
        value = GUILayout.TextField(value, GUILayout.Width(160f));
        GUILayout.EndHorizontal();
    }

    private static void RefreshShopUi()
    {
        MainMenuController mainMenuController = FindAnyObjectByType<MainMenuController>();
        if (mainMenuController != null)
        {
            mainMenuController.RefreshShopForCheats();
        }
    }

    private static bool TryParseInt(string value, out int parsedValue)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedValue);
    }

    private static bool TryParseFloat(string value, out float parsedValue)
    {
        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsedValue))
        {
            return true;
        }

        return float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out parsedValue);
    }
}
#endif
