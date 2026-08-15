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

    private static readonly DefenderType[] DefenderTypes =
    {
        DefenderType.Archer,
        DefenderType.Soldier,
        DefenderType.Warrior,
        DefenderType.Wizard,
        DefenderType.Bomber
    };

    private static readonly EnemyCheatType[] EnemyTypes =
    {
        EnemyCheatType.Fast,
        EnemyCheatType.Skeleton
    };

    private static readonly string[] CardRarityLabels =
    {
        "Random",
        "Common",
        "Rare",
        "Epic",
        "Legendary",
        "Mystic"
    };

    private Rect windowRect = new Rect(20f, 20f, WindowWidth, MaxWindowHeight);
    private Vector2 scrollPosition;
    private CheatTab selectedTab;
    private bool isVisible;
    private bool fieldsInitialized;
    private int selectedCardRarityIndex;
    private string statusMessage = "Ready.";
    private GameObject cheatPrompt;

    private WaveManager waveManager;
    private CastleHealth castleHealth;
    private UpgradeManager upgradeManager;

    private string waveNumberText = string.Empty;
    private string enemyCountText = string.Empty;
    private string spawnDelayText = string.Empty;
    private string timeBetweenWavesText = string.Empty;
    private string enemyIncreasePerWaveText = string.Empty;
    private string cardsToShowText = string.Empty;

    private readonly string[] defenderDamageTexts = new string[DefenderTypes.Length];
    private readonly string[] defenderAttackSpeedTexts = new string[DefenderTypes.Length];
    private readonly string[] defenderRangeTexts = new string[DefenderTypes.Length];

    private string castleMaxHealthText = string.Empty;
    private string castleCurrentHealthText = string.Empty;

    private string totalCurrencyText = string.Empty;
    private string currentRunGoldText = string.Empty;
    private string pendingWaveGoldText = string.Empty;
    private string freezeCooldownText = string.Empty;
    private string candyShowerCooldownText = string.Empty;
    private string emotionalDamageCooldownText = string.Empty;

    private readonly string[] enemyAttackDamageTexts = new string[EnemyTypes.Length];
    private readonly string[] enemyMaxHealthTexts = new string[EnemyTypes.Length];
    private readonly string[] enemyAttackSpeedTexts = new string[EnemyTypes.Length];
    private readonly string[] enemyMoveSpeedTexts = new string[EnemyTypes.Length];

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

        UpdateCheatPromptVisibility();
    }

    private void OnGUI()
    {
        if (!isVisible)
        {
            return;
        }

        FitWindowToScreen();
        windowRect = GUI.Window(79131, windowRect, DrawWindow, "Cheat Menu");
        FitWindowToScreen();
    }

    private void UpdateCheatPromptVisibility()
    {
        if (cheatPrompt == null)
        {
            cheatPrompt = GameObject.Find("CheatPrompt");
        }

        bool shouldShowPrompt = !isVisible && !DefenderRosterManager.IsChoosingStarter;
        if (cheatPrompt != null && cheatPrompt.activeSelf != shouldShowPrompt)
        {
            cheatPrompt.SetActive(shouldShowPrompt);
        }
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

        if (!string.IsNullOrWhiteSpace(statusMessage))
        {
            GUILayout.Label("Status: " + statusMessage);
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
        if (GUILayout.Button("Reset All Cheats"))
        {
            ResetAllCheats();
        }

        if (GUILayout.Button("Refresh"))
        {
            RefreshReferences();
            SyncFieldsFromGame();
            SetStatus("Values refreshed.");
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
                GUILayout.Space(12f);
                GUILayout.Label("Boss / Combat");
                DrawBossSection();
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
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("-", GUILayout.Width(45f)))
        {
            SetWaveNumber(waveManager.WaveNumber - 1);
        }

        waveNumberText = GUILayout.TextField(waveNumberText, GUILayout.Width(160f));

        if (GUILayout.Button("+", GUILayout.Width(45f)))
        {
            SetWaveNumber(waveManager.WaveNumber + 1);
        }

        if (GUILayout.Button("Set", GUILayout.Width(70f)))
        {
            ApplyWaveNumber();
        }
        GUILayout.EndHorizontal();

        DrawTextFieldRow("Enemy count", ref enemyCountText);
        DrawTextFieldRow("Spawn delay", ref spawnDelayText);
        DrawTextFieldRow("Time between waves", ref timeBetweenWavesText);
        DrawTextFieldRow("Enemy increase / wave", ref enemyIncreasePerWaveText);
        DrawTextFieldRow("Upgrade cards", ref cardsToShowText);

        if (GUILayout.Button("Apply Wave Settings"))
        {
            ApplyWaveSettings();
        }

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Kill All Enemies"))
        {
            KillAllEnemies();
        }

        if (GUILayout.Button("Start Next Wave"))
        {
            StartNextWaveNow();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.Label("Force Card Selection");
        selectedCardRarityIndex = GUILayout.SelectionGrid(
            selectedCardRarityIndex,
            CardRarityLabels,
            3);
        if (GUILayout.Button("Show Cards Now"))
        {
            ForceCardSelection();
        }
    }

    private void DrawDefenderSection()
    {
        GUILayout.Label("Attack speed is attacks per second. Changes affect current and later-spawned defenders.");

        for (int i = 0; i < DefenderTypes.Length; i++)
        {
            DefenderType defenderType = DefenderTypes[i];
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(defenderType.ToString());
            DrawTextFieldRow("Damage", ref defenderDamageTexts[i]);
            DrawTextFieldRow("Attacks / second", ref defenderAttackSpeedTexts[i]);
            DrawTextFieldRow("Range", ref defenderRangeTexts[i]);

            if (GUILayout.Button("Apply " + defenderType))
            {
                ApplyDefenderSettings(defenderType, i);
            }

            if (GUILayout.Button("Reset " + defenderType))
            {
                ResetDefenderSettings(defenderType);
            }
            GUILayout.EndVertical();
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

        bool requestedInvincibility =
            GUILayout.Toggle(GameCheatSettings.IsCastleInvincible, "Castle invincible");
        if (requestedInvincibility != GameCheatSettings.IsCastleInvincible)
        {
            GameCheatSettings.IsCastleInvincible = requestedInvincibility;
            SetStatus(requestedInvincibility
                ? "Castle invincibility enabled."
                : "Castle invincibility disabled.");
        }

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
            DefenderRosterManager.SetCardDiscoveredForCheat(DefenderType.Archer, true);
            DefenderRosterManager.SetCardDiscoveredForCheat(DefenderType.Soldier, true);
            DefenderRosterManager.SetCardDiscoveredForCheat(DefenderType.Warrior, true);
            DefenderRosterManager.SetCardDiscoveredForCheat(DefenderType.Wizard, true);
            DefenderRosterManager.SetCardDiscoveredForCheat(DefenderType.Bomber, true);
            RefreshShopUi();
        }

        GUILayout.Space(8f);
        DrawDefenderUnlockRow(DefenderType.Archer, PermanentUpgradeId.ArcherDefender);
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
        GUILayout.Label("Health and damage are final values. Cheat overrides bypass normal wave scaling.");

        for (int i = 0; i < EnemyTypes.Length; i++)
        {
            EnemyCheatType enemyType = EnemyTypes[i];
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(GetEnemyDisplayName(enemyType));
            DrawTextFieldRow("Max health (actual)", ref enemyMaxHealthTexts[i]);
            DrawTextFieldRow("Attack damage (actual)", ref enemyAttackDamageTexts[i]);
            DrawTextFieldRow("Attack speed (x)", ref enemyAttackSpeedTexts[i]);
            DrawTextFieldRow("Movement speed", ref enemyMoveSpeedTexts[i]);

            if (GUILayout.Button("Apply " + GetEnemyDisplayName(enemyType)))
            {
                ApplyEnemySettings(enemyType, i);
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawn One"))
            {
                SpawnEnemy(enemyType);
            }

            if (GUILayout.Button("Reset Type"))
            {
                ResetEnemySettings(enemyType);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        GUILayout.Space(12f);
        DrawSpawnAnyPrefabSection();
    }

    private void DrawSpawnAnyPrefabSection()
    {
        GUILayout.Label("Spawn Any Prefab (debug)");

        if (waveManager == null)
        {
            GUILayout.Label("Wave manager not found.");
            return;
        }

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label("Enemies");
        string[] enemyNames = waveManager.GetEnemyPrefabNamesForCheat();
        if (enemyNames.Length == 0)
        {
            GUILayout.Label("No enemy prefabs assigned on the Wave Manager.");
        }
        else
        {
            for (int i = 0; i < enemyNames.Length; i++)
            {
                if (GUILayout.Button("Spawn " + enemyNames[i]))
                {
                    SetStatus(waveManager.SpawnEnemyByIndexForCheat(i)
                        ? "Spawned " + enemyNames[i] + "."
                        : "Could not spawn " + enemyNames[i] + ".");
                }
            }
        }
        GUILayout.EndVertical();

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label("Bosses");
        string[] bossNames = waveManager.GetBossPrefabNamesForCheat();
        if (bossNames.Length == 0)
        {
            GUILayout.Label("No boss prefabs assigned on the Wave Manager.");
        }
        else
        {
            for (int i = 0; i < bossNames.Length; i++)
            {
                if (GUILayout.Button("Spawn " + bossNames[i]))
                {
                    SetStatus(waveManager.SpawnBossByIndexForCheat(i)
                        ? "Spawned " + bossNames[i] + "."
                        : "Could not spawn " + bossNames[i] + ".");
                }
            }
        }
        GUILayout.EndVertical();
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

        SetStatus("Wave settings applied.");
        SyncFieldsFromGame();
    }

    private void ApplyWaveNumber()
    {
        if (waveManager == null || !TryParseInt(waveNumberText, out int requestedWave))
        {
            return;
        }

        SetWaveNumber(requestedWave);
    }

    private void SetWaveNumber(int requestedWave)
    {
        if (waveManager == null)
        {
            return;
        }

        waveManager.SetWaveNumberForCheat(requestedWave);
        waveNumberText = waveManager.WaveNumber.ToString(CultureInfo.InvariantCulture);
        SetStatus("Wave number set to " + waveManager.WaveNumber + ".");
    }

    private void ApplyDefenderSettings(DefenderType defenderType, int fieldIndex)
    {
        if (!TryParseInt(defenderDamageTexts[fieldIndex], out int defenderDamage) ||
            !TryParseFloat(defenderAttackSpeedTexts[fieldIndex], out float attacksPerSecond) ||
            !TryParseFloat(defenderRangeTexts[fieldIndex], out float attackRange) ||
            attacksPerSecond <= 0f)
        {
            SetStatus("Invalid " + defenderType + " values.");
            return;
        }

        int clampedDamage = Mathf.Max(1, defenderDamage);
        float attackDelay = 1f / Mathf.Max(0.05f, attacksPerSecond);
        float clampedRange = Mathf.Max(0.1f, attackRange);
        GameCheatSettings.SetDefenderOverride(defenderType, clampedDamage, attackDelay, clampedRange);
        ApplyDefenderStatsToCurrent(defenderType, clampedDamage, attackDelay, clampedRange);
        SetStatus(defenderType + " settings applied.");
        SyncFieldsFromGame();
    }

    private static void ApplyDefenderStatsToCurrent(
        DefenderType defenderType,
        int damage,
        float attackDelay,
        float attackRange)
    {
        BowWeapon[] playerWeapons = FindObjectsByType<BowWeapon>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < playerWeapons.Length; i++)
        {
            if (playerWeapons[i].DefenderType != defenderType)
            {
                continue;
            }

            DefenderAttack playerAttack = playerWeapons[i].GetComponent<DefenderAttack>();
            if (playerAttack != null)
            {
                playerAttack.Damage = damage;
                playerAttack.AttackDelay = attackDelay;
                playerAttack.AttackRange = attackRange;
            }
        }

        PartyDefenderAttack[] partyAttacks =
            FindObjectsByType<PartyDefenderAttack>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < partyAttacks.Length; i++)
        {
            if (partyAttacks[i].DefenderType == defenderType)
            {
                partyAttacks[i].Damage = damage;
                partyAttacks[i].AttackDelay = attackDelay;
                partyAttacks[i].AttackRange = attackRange;
            }
        }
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

        SetStatus("Castle settings applied.");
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

        SetStatus("Gold settings applied.");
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

        SetStatus("Ability cooldowns applied.");
        SyncFieldsFromGame();
    }

    private void ApplyEnemySettings(EnemyCheatType enemyType, int fieldIndex)
    {
        if (!TryParseInt(enemyMaxHealthTexts[fieldIndex], out int enemyMaxHealth) ||
            !TryParseInt(enemyAttackDamageTexts[fieldIndex], out int enemyAttackDamage) ||
            !TryParseFloat(enemyAttackSpeedTexts[fieldIndex], out float enemyAttackSpeed) ||
            !TryParseFloat(enemyMoveSpeedTexts[fieldIndex], out float enemyMoveSpeed))
        {
            SetStatus("Invalid " + GetEnemyDisplayName(enemyType) + " values.");
            return;
        }

        int clampedHealth = Mathf.Max(1, enemyMaxHealth);
        int clampedDamage = Mathf.Max(0, enemyAttackDamage);
        float clampedAttackSpeed = Mathf.Max(0.05f, enemyAttackSpeed);
        float clampedMoveSpeed = Mathf.Max(0f, enemyMoveSpeed);

        GameCheatSettings.SetEnemyOverride(
            enemyType,
            clampedHealth,
            clampedDamage,
            clampedAttackSpeed,
            clampedMoveSpeed);
        ApplyEnemyStatsToCurrent(
            enemyType,
            clampedHealth,
            clampedDamage,
            clampedAttackSpeed,
            clampedMoveSpeed);
        SetStatus(GetEnemyDisplayName(enemyType) + " settings applied.");
        SyncFieldsFromGame();
    }

    private static void ApplyEnemyStatsToCurrent(
        EnemyCheatType enemyType,
        int maxHealth,
        int damage,
        float attackSpeed,
        float moveSpeed)
    {
        EnemyHealth[] enemyHealthComponents =
            FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < enemyHealthComponents.Length; i++)
        {
            if (GameCheatSettings.GetEnemyType(enemyHealthComponents[i]) == enemyType)
            {
                enemyHealthComponents[i].SetMaxHealth(maxHealth);
                enemyHealthComponents[i].SetCurrentHealth(maxHealth);
            }
        }

        EnemyAttack[] enemyAttacks =
            FindObjectsByType<EnemyAttack>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < enemyAttacks.Length; i++)
        {
            if (GameCheatSettings.GetEnemyType(enemyAttacks[i]) == enemyType)
            {
                enemyAttacks[i].Damage = damage;
            }
        }

        PlayerMovement[] playerMovements =
            FindObjectsByType<PlayerMovement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < playerMovements.Length; i++)
        {
            if (GameCheatSettings.GetEnemyType(playerMovements[i]) == enemyType)
            {
                playerMovements[i].MoveSpeed = moveSpeed;
                playerMovements[i].AttackSpeedMultiplier = attackSpeed;
            }
        }
    }

    private void ResetAllCheats()
    {
        GameCheatSettings.ResetAll();
        Time.timeScale = 1f;

        for (int i = 0; i < DefenderTypes.Length; i++)
        {
            GetDefaultDefenderStats(
                DefenderTypes[i],
                out int damage,
                out float attackDelay,
                out float attackRange);
            ApplyDefenderStatsToCurrent(DefenderTypes[i], damage, attackDelay, attackRange);
        }

        for (int i = 0; i < EnemyTypes.Length; i++)
        {
            if (waveManager != null)
            {
                waveManager.ResetEnemyTypeForCheat(EnemyTypes[i]);
            }
        }

        SetStatus("All temporary cheat overrides reset.");
        SyncFieldsFromGame();
    }

    private void ResetDefenderSettings(DefenderType defenderType)
    {
        GameCheatSettings.ClearDefenderOverride(defenderType);
        GetDefaultDefenderStats(defenderType, out int damage, out float attackDelay, out float attackRange);
        ApplyDefenderStatsToCurrent(defenderType, damage, attackDelay, attackRange);
        SetStatus(defenderType + " restored to normal values.");
        SyncFieldsFromGame();
    }

    private void ResetEnemySettings(EnemyCheatType enemyType)
    {
        GameCheatSettings.ClearEnemyOverride(enemyType);

        if (waveManager != null)
        {
            waveManager.ResetEnemyTypeForCheat(enemyType);
        }

        SetStatus(GetEnemyDisplayName(enemyType) + " restored to wave-scaled values.");
        SyncFieldsFromGame();
    }

    private void KillAllEnemies()
    {
        if (waveManager != null)
        {
            waveManager.StopSpawningForCheatClear();
        }

        EnemyHealth[] enemies =
            FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int killed = 0;

        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null || enemies[i].IsDead)
            {
                continue;
            }

            enemies[i].TakeDamage(int.MaxValue);
            killed++;
        }

        SetStatus(killed > 0 ? "Defeated " + killed + " active enemies." : "No active enemies found.");
    }

    private void StartNextWaveNow()
    {
        if (waveManager == null)
        {
            SetStatus("Wave Manager not found.");
            return;
        }

        if (UpgradeManager.IsUpgradeMenuOpen && upgradeManager != null)
        {
            upgradeManager.CloseUpgradeChoicesForCheat();
        }

        if (waveManager.StartNextWaveNowForCheat())
        {
            SetStatus("Started wave " + waveManager.WaveNumber + ".");
            SyncFieldsFromGame();
        }
        else
        {
            SetStatus("Finish or kill the active enemies before starting the next wave.");
        }
    }

    private void ForceCardSelection()
    {
        if (upgradeManager == null)
        {
            SetStatus("Upgrade Manager not found.");
            return;
        }

        if (UpgradeManager.IsUpgradeMenuOpen)
        {
            upgradeManager.CloseUpgradeChoicesForCheat();
        }

        UpgradeRarity? forcedRarity = selectedCardRarityIndex == 0
            ? (UpgradeRarity?)null
            : (UpgradeRarity)(selectedCardRarityIndex - 1);

        if (upgradeManager.ShowUpgradeChoicesForCheat(forcedRarity))
        {
            SetStatus(forcedRarity.HasValue
                ? forcedRarity.Value + " cards displayed."
                : "Random cards displayed.");
        }
        else
        {
            SetStatus(forcedRarity.HasValue
                ? "No available " + forcedRarity.Value + " cards remain this run."
                : "No available cards could be displayed.");
        }
    }

    private void SpawnEnemy(EnemyCheatType enemyType)
    {
        if (waveManager != null && waveManager.SpawnEnemyForCheat(enemyType))
        {
            SetStatus("Spawned one " + GetEnemyDisplayName(enemyType) + ".");
        }
        else
        {
            SetStatus("Could not spawn " + GetEnemyDisplayName(enemyType) + ".");
        }
    }

    private void SetStatus(string message)
    {
        statusMessage = message;
    }

    private void DrawBossSection()
    {
        if (GUILayout.Button("Kill All Enemies"))
        {
            EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && !enemies[i].IsDead)
                {
                    enemies[i].TakeDamage(enemies[i].MaxHealth + enemies[i].CurrentHealth, DamageSourceType.True);
                }
            }

            Debug.Log("Cheat: killed " + enemies.Length + " enemies.");
        }

        if (GUILayout.Button("Test Boss Announcement"))
        {
            BossWaveAnnouncement.ShowAnnouncement("Test Boss");
        }

        BossBase activeBoss = FindAnyObjectByType<BossBase>(FindObjectsInactive.Exclude);
        if (activeBoss != null)
        {
            EnemyHealth bossHp = activeBoss.GetComponentInChildren<EnemyHealth>();
            if (bossHp != null)
            {
                GUILayout.Label("Active boss: " + activeBoss.BossDisplayName +
                    " (" + bossHp.CurrentHealth + "/" + bossHp.MaxHealth + ")");
            }
        }
        else
        {
            GUILayout.Label("No boss alive.");
        }
    }

    private void RefreshReferences()
    {
        waveManager = FindAnyObjectByType<WaveManager>();
        castleHealth = FindAnyObjectByType<CastleHealth>();
        upgradeManager = FindAnyObjectByType<UpgradeManager>();
    }

    private void SyncFieldsFromGame()
    {
        RefreshReferences();

        if (!fieldsInitialized || waveManager != null)
        {
            waveNumberText = waveManager != null ? waveManager.WaveNumber.ToString(CultureInfo.InvariantCulture) : waveNumberText;
            enemyCountText = waveManager != null ? waveManager.EnemyCount.ToString(CultureInfo.InvariantCulture) : enemyCountText;
            spawnDelayText = waveManager != null ? waveManager.SpawnDelay.ToString("0.##", CultureInfo.InvariantCulture) : spawnDelayText;
            timeBetweenWavesText = waveManager != null ? waveManager.TimeBetweenWaves.ToString("0.##", CultureInfo.InvariantCulture) : timeBetweenWavesText;
            enemyIncreasePerWaveText = waveManager != null ? waveManager.EnemyIncreasePerWave.ToString(CultureInfo.InvariantCulture) : enemyIncreasePerWaveText;
        }

        if (!fieldsInitialized || upgradeManager != null)
        {
            cardsToShowText = upgradeManager != null ? upgradeManager.CardsToShow.ToString(CultureInfo.InvariantCulture) : cardsToShowText;
        }

        for (int i = 0; i < DefenderTypes.Length; i++)
        {
            DefenderType defenderType = DefenderTypes[i];
            GetDefenderStatsForDisplay(
                defenderType,
                out int defenderDamage,
                out float attackDelay,
                out float attackRange);
            defenderDamageTexts[i] = defenderDamage.ToString(CultureInfo.InvariantCulture);
            defenderAttackSpeedTexts[i] = (1f / Mathf.Max(0.05f, attackDelay))
                .ToString("0.##", CultureInfo.InvariantCulture);
            defenderRangeTexts[i] = attackRange.ToString("0.##", CultureInfo.InvariantCulture);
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

        for (int i = 0; i < EnemyTypes.Length; i++)
        {
            GetEnemyStatsForDisplay(EnemyTypes[i], out EnemyCheatStats enemyStats);
            enemyMaxHealthTexts[i] = enemyStats.MaxHealth.ToString(CultureInfo.InvariantCulture);
            enemyAttackDamageTexts[i] = enemyStats.Damage.ToString(CultureInfo.InvariantCulture);
            enemyAttackSpeedTexts[i] = enemyStats.AttackSpeedMultiplier.ToString("0.##", CultureInfo.InvariantCulture);
            enemyMoveSpeedTexts[i] = enemyStats.MoveSpeed.ToString("0.##", CultureInfo.InvariantCulture);
        }

        fieldsInitialized = true;
    }

    private static void GetDefenderStatsForDisplay(
        DefenderType defenderType,
        out int damage,
        out float attackDelay,
        out float attackRange)
    {
        if (GameCheatSettings.TryGetDefenderOverride(defenderType, out DefenderCheatStats cheatStats))
        {
            damage = cheatStats.Damage;
            attackDelay = cheatStats.AttackDelay;
            attackRange = cheatStats.AttackRange;
            return;
        }

        PartyDefenderAttack[] partyAttacks =
            FindObjectsByType<PartyDefenderAttack>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < partyAttacks.Length; i++)
        {
            if (partyAttacks[i].DefenderType == defenderType)
            {
                damage = partyAttacks[i].Damage;
                attackDelay = partyAttacks[i].AttackDelay;
                attackRange = partyAttacks[i].AttackRange;
                return;
            }
        }

        BowWeapon[] playerWeapons =
            FindObjectsByType<BowWeapon>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < playerWeapons.Length; i++)
        {
            if (playerWeapons[i].DefenderType != defenderType)
            {
                continue;
            }

            DefenderAttack playerAttack = playerWeapons[i].GetComponent<DefenderAttack>();
            if (playerAttack != null)
            {
                damage = playerAttack.Damage;
                attackDelay = playerAttack.AttackDelay;
                attackRange = playerAttack.AttackRange;
                return;
            }
        }

        GetDefaultDefenderStats(defenderType, out damage, out attackDelay, out attackRange);
    }

    private static void GetDefaultDefenderStats(
        DefenderType defenderType,
        out int damage,
        out float attackDelay,
        out float attackRange)
    {
        switch (defenderType)
        {
            case DefenderType.Soldier:
                damage = 2;
                attackDelay = 0.9f;
                attackRange = 12f;
                break;
            case DefenderType.Warrior:
                damage = 4;
                attackDelay = 1.2f;
                attackRange = 12f;
                break;
            case DefenderType.Wizard:
                damage = 3;
                attackDelay = 1.45f;
                attackRange = 15f;
                break;
            case DefenderType.Bomber:
                damage = 3;
                attackDelay = 1.8f;
                attackRange = 18f;
                break;
            default:
                damage = 1 + PermanentUpgradeManager.GetArcherDamageBonus();
                attackDelay = 0.5f;
                attackRange = 12f + PermanentUpgradeManager.GetArcherRangeBonus();
                break;
        }
    }

    private void GetEnemyStatsForDisplay(EnemyCheatType enemyType, out EnemyCheatStats stats)
    {
        if (GameCheatSettings.TryGetEnemyOverride(enemyType, out stats))
        {
            return;
        }

        GetBaseEnemyStats(enemyType, out stats);
        bool foundCurrentHealth = false;
        bool foundCurrentDamage = false;

        EnemyHealth[] healthComponents =
            FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < healthComponents.Length; i++)
        {
            if (GameCheatSettings.GetEnemyType(healthComponents[i]) == enemyType)
            {
                stats.MaxHealth = healthComponents[i].MaxHealth;
                foundCurrentHealth = true;
                break;
            }
        }

        EnemyAttack[] attackComponents =
            FindObjectsByType<EnemyAttack>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < attackComponents.Length; i++)
        {
            if (GameCheatSettings.GetEnemyType(attackComponents[i]) == enemyType)
            {
                stats.Damage = attackComponents[i].Damage;
                foundCurrentDamage = true;
                break;
            }
        }

        PlayerMovement[] movementComponents =
            FindObjectsByType<PlayerMovement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < movementComponents.Length; i++)
        {
            if (GameCheatSettings.GetEnemyType(movementComponents[i]) == enemyType)
            {
                stats.MoveSpeed = movementComponents[i].MoveSpeed;
                stats.AttackSpeedMultiplier = movementComponents[i].AttackSpeedMultiplier;
                break;
            }
        }

        if (waveManager != null)
        {
            if (!foundCurrentHealth)
            {
                stats.MaxHealth = waveManager.GetScaledHealthForCheat(stats.MaxHealth);
            }

            if (!foundCurrentDamage)
            {
                stats.Damage = waveManager.GetScaledDamageForCheat(stats.Damage);
            }
        }

    }

    private static void GetBaseEnemyStats(EnemyCheatType enemyType, out EnemyCheatStats stats)
    {
        stats = new EnemyCheatStats
        {
            Damage = 10,
            AttackSpeedMultiplier = 1f,
            MaxHealth = enemyType == EnemyCheatType.Fast ? 2 : 3,
            MoveSpeed = enemyType == EnemyCheatType.Fast ? 3f : 1f
        };
    }

    private static string GetEnemyDisplayName(EnemyCheatType enemyType)
    {
        switch (enemyType)
        {
            case EnemyCheatType.Fast:
                return "Fast Enemy";
            case EnemyCheatType.Skeleton:
                return "Skeleton Enemy";
            default:
                return "Base Enemy";
        }
    }

    private void DrawSpeedButton(string label, float timeScale)
    {
        if (GUILayout.Button(label))
        {
            Time.timeScale = timeScale;
            SetStatus("Game speed set to " + label + ".");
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
