using System.Collections.Generic;
using UnityEngine;

public enum DefenderType
{
    Archer,
    Soldier,
    Warrior,
    Wizard,
    Bomber
}

public class DefenderRosterManager : MonoBehaviour
{
    private const string DiscoveryPrefix = "DefenderCardDiscovered_";

    [Header("Player Defender")]
    [SerializeField] private GameObject playerDefender;
    [SerializeField] private Transform worldParent;

    [Header("Jovial Games Character Prefabs")]
    [SerializeField] private GameObject archerPrefab;
    [SerializeField] private GameObject soldierPrefab;
    [SerializeField] private GameObject warriorPrefab;
    [SerializeField] private GameObject wizardPrefab;
    [SerializeField] private Material defenderMaterial;

    [Header("Generated Bomber Sprite Parts")]
    [SerializeField] private Sprite bomberHead;
    [SerializeField] private Sprite bomberBody;
    [SerializeField] private Sprite bomberLeftFoot;
    [SerializeField] private Sprite bomberRightFoot;
    [SerializeField] private Sprite bomberBomb;

    [Header("Shared Projectile")]
    [SerializeField] private GameObject arrowPrefab;

    [Header("Unique Defender Attack Sprites")]
    [SerializeField] private Sprite soldierEgg;
    [SerializeField] private Sprite warriorSword;
    [SerializeField] private Sprite warriorShield;
    [SerializeField] private Sprite wizardOrb;
    [SerializeField] private Sprite wizardFish;

    [Header("Fixed Castle Tower Slots")]
    [Tooltip("Adjust these positions later to match the final castle tower artwork.")]
    [SerializeField] private Vector3 archerSlot = new Vector3(0f, 0f, 0f);
    [SerializeField] private Vector3 soldierSlot = new Vector3(0.6f, -0.6f, 0f);
    [SerializeField] private Vector3 warriorSlot = new Vector3(2.75f, -2.59f, 0f);
    [SerializeField] private Vector3 wizardSlot = new Vector3(-0.75f, 3.68f, 0f);
    [SerializeField] private Vector3 bomberSlot = new Vector3(2.35f, 6.6f, 0f);

    private static DefenderRosterManager instance;
    private readonly HashSet<DefenderType> activeDefenders = new HashSet<DefenderType>();
    private bool isChoosingStarter;
    private float timeScaleBeforeSelection = 1f;

    // Short fade-in for the starter panel. It is IMGUI (like the defeat banner),
    // so a CanvasGroup transition cannot apply; advance a timer and tint via
    // GUI.color instead, matching the rest of the game's 0.3s panel transitions.
    private const float StarterFadeDuration = 0.3f;
    private float starterFadeTimer;

    public static bool IsChoosingStarter => instance != null && instance.isChoosingStarter;

    private void Awake()
    {
        instance = this;

        ResolveDefenderMaterialFromSceneVisual();

        if (worldParent == null && playerDefender != null)
        {
            worldParent = playerDefender.transform.parent;
        }

        if (AreAllAdditionalDefendersOwned())
        {
            ConfigureRun(DefenderType.Archer);
            return;
        }

        timeScaleBeforeSelection = Time.timeScale;
        Time.timeScale = 0f;
        isChoosingStarter = true;
        starterFadeTimer = 0f;

        // Keep the defender root and its current visual alive while the starter
        // menu is open. Time is paused, so it cannot attack during selection.
        // This also guarantees a failed visual load cannot leave an inactive
        // shooting root with no visible character.
        if (playerDefender != null)
        {
            playerDefender.SetActive(true);
        }
    }

    private void Start()
    {
        UpgradeManager upgradeManager = FindAnyObjectByType<UpgradeManager>();
        if (upgradeManager != null)
        {
            upgradeManager.RegisterRuntimeUpgrades(CreateRecruitmentCards());
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        if (isChoosingStarter && Time.timeScale == 0f)
        {
            Time.timeScale = timeScaleBeforeSelection;
        }
    }

    private void Update()
    {
        // Ease the starter panel in. Unscaled time, since selection pauses the
        // game (Time.timeScale = 0). Frozen while Pause/Settings owns the screen
        // so the reveal plays once the player is actually looking at the choice.
        if (isChoosingStarter && !PauseMenu.IsPaused && starterFadeTimer < StarterFadeDuration)
        {
            starterFadeTimer += Time.unscaledDeltaTime;
        }
    }

    private void OnGUI()
    {
        // Pause/Settings owns the screen while open. Keep the starter choice
        // pending and reveal the same options again when the player resumes.
        if (!isChoosingStarter || PauseMenu.IsPaused)
        {
            return;
        }

        // Tint the whole panel by the fade progress so it eases in instead of
        // popping, matching the defeat banner and CanvasGroup panel fades.
        float fadeAlpha = Mathf.Clamp01(starterFadeTimer / StarterFadeDuration);
        Color previousGuiColor = GUI.color;
        GUI.color = new Color(previousGuiColor.r, previousGuiColor.g, previousGuiColor.b, previousGuiColor.a * fadeAlpha);

        const float panelWidth = 960f;
        const float panelHeight = 210f;
        Rect panel = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);

        GUI.Box(panel, string.Empty);
        GUI.Label(new Rect(panel.x + 30f, panel.y + 24f, panel.width - 60f, 35f), "Choose your starting defender");
        GUI.Label(new Rect(panel.x + 30f, panel.y + 58f, panel.width - 60f, 28f), "Purchased defenders join the castle party automatically.");

        DefenderType[] choices =
        {
            DefenderType.Archer,
            DefenderType.Soldier,
            DefenderType.Warrior,
            DefenderType.Wizard,
            DefenderType.Bomber
        };

        float buttonWidth = 160f;
        float gap = 20f;
        float startX = panel.x + (panel.width - ((buttonWidth * choices.Length) + (gap * (choices.Length - 1)))) * 0.5f;

        for (int i = 0; i < choices.Length; i++)
        {
            DefenderType choice = choices[i];
            Rect buttonRect = new Rect(startX + (i * (buttonWidth + gap)), panel.y + 112f, buttonWidth, 58f);
            if (GUI.Button(buttonRect, choice.ToString()))
            {
                ConfigureRun(choice);
            }
        }

        // Restore so the fade tint does not leak into other IMGUI drawing.
        GUI.color = previousGuiColor;
    }

    public static bool CanRecruitForRun(DefenderType defenderType)
    {
        return defenderType != DefenderType.Archer &&
               instance != null &&
               !instance.activeDefenders.Contains(defenderType);
    }

    public static void RecruitForRun(DefenderType defenderType)
    {
        if (defenderType == DefenderType.Archer || instance == null)
        {
            return;
        }

        MarkCardDiscovered(defenderType);
        instance.SpawnAiDefender(defenderType);
    }

    public static bool HasDiscoveredCard(DefenderType defenderType)
    {
        return defenderType == DefenderType.Archer || PlayerPrefs.GetInt(DiscoveryPrefix + defenderType, 0) > 0;
    }

    public static void MarkCardDiscovered(DefenderType defenderType)
    {
        SetCardDiscoveredForCheat(defenderType, true);
    }

    public static void SetCardDiscoveredForCheat(DefenderType defenderType, bool discovered)
    {
        if (defenderType == DefenderType.Archer)
        {
            return;
        }

        string key = DiscoveryPrefix + defenderType;
        if (discovered)
        {
            PlayerPrefs.SetInt(key, 1);
        }
        else
        {
            PlayerPrefs.DeleteKey(key);
        }

        PlayerPrefs.Save();
    }

    private void ConfigureRun(DefenderType starter)
    {
        isChoosingStarter = false;
        activeDefenders.Clear();
        ConfigurePlayerDefender(starter);
        activeDefenders.Add(starter);

        // Archer is the castle's permanent default defender. When another
        // starter is selected, that starter remains player-controlled while
        // Archer automatically covers the default tower as a party defender.
        if (starter != DefenderType.Archer)
        {
            SpawnAiDefender(DefenderType.Archer);
        }

        SpawnOwnedDefender(DefenderType.Soldier, PermanentUpgradeId.SoldierDefender);
        SpawnOwnedDefender(DefenderType.Warrior, PermanentUpgradeId.WarriorDefender);
        SpawnOwnedDefender(DefenderType.Wizard, PermanentUpgradeId.WizardDefender);
        SpawnOwnedDefender(DefenderType.Bomber, PermanentUpgradeId.BomberDefender);

        Time.timeScale = timeScaleBeforeSelection;
    }

    private void ConfigurePlayerDefender(DefenderType defenderType)
    {
        if (playerDefender == null)
        {
            Debug.LogWarning("DefenderRosterManager is missing the player defender root.");
            return;
        }

        playerDefender.SetActive(true);
        playerDefender.name = "Player Defender - " + defenderType;
        playerDefender.transform.position = GetSlot(defenderType);

        GameObject newVisual = CreateCharacterVisual(defenderType, playerDefender.transform);
        if (newVisual == null)
        {
            Debug.LogError("Could not load the visual asset for " + defenderType +
                           ". Keeping the current defender visual active.");
            return;
        }

        for (int i = playerDefender.transform.childCount - 1; i >= 0; i--)
        {
            GameObject oldVisual = playerDefender.transform.GetChild(i).gameObject;
            if (oldVisual == newVisual)
            {
                continue;
            }

            oldVisual.SetActive(false);
            Destroy(oldVisual);
        }

        DefenderAttack stats = playerDefender.GetComponent<DefenderAttack>();
        if (stats != null)
        {
            DefenderStats defenderStats = GetStats(defenderType);
            int permanentDamageBonus = defenderType == DefenderType.Archer
                ? PermanentUpgradeManager.GetArcherDamageBonus()
                : 0;
            float permanentRangeBonus = defenderType == DefenderType.Archer
                ? PermanentUpgradeManager.GetArcherRangeBonus()
                : 0f;
            int configuredDamage = defenderStats.Damage + permanentDamageBonus;
            float configuredAttackDelay = defenderStats.AttackDelay;
            if (GameCheatSettings.TryGetDefenderOverride(defenderType, out DefenderCheatStats cheatStats))
            {
                configuredDamage = cheatStats.Damage;
                configuredAttackDelay = cheatStats.AttackDelay;
                permanentRangeBonus = cheatStats.AttackRange - defenderStats.Range;
            }

            stats.Damage = configuredDamage;
            stats.AttackDelay = configuredAttackDelay;
            stats.AttackRange = defenderStats.Range + permanentRangeBonus;
        }

        BowWeapon playerWeapon = playerDefender.GetComponent<BowWeapon>();
        if (playerWeapon != null)
        {
            playerWeapon.ConfigureDefenderMode(
                defenderType,
                bomberBomb,
                GetPrimaryAttackSprite(defenderType),
                GetAlternateAttackSprite(defenderType));
        }
    }

    private void SpawnOwnedDefender(DefenderType defenderType, PermanentUpgradeId upgradeId)
    {
        if (!PermanentUpgradeManager.IsOwned(upgradeId) || activeDefenders.Contains(defenderType))
        {
            return;
        }

        SpawnAiDefender(defenderType);
    }

    private void SpawnAiDefender(DefenderType defenderType)
    {
        if (activeDefenders.Contains(defenderType))
        {
            return;
        }

        GameObject prefab = GetPrefab(defenderType);
        if (prefab == null && defenderType != DefenderType.Bomber)
        {
            Debug.LogWarning("No prefab is assigned for " + defenderType + ".");
            return;
        }

        GameObject defender;
        if (defenderType == DefenderType.Bomber)
        {
            defender = new GameObject("Party Defender - Bomber");
            defender.transform.SetParent(worldParent, false);
            defender.transform.position = GetSlot(defenderType);
            CreateCharacterVisual(defenderType, defender.transform);
        }
        else
        {
            defender = Instantiate(prefab, GetSlot(defenderType), Quaternion.identity, worldParent);
        }

        defender.name = "Party Defender - " + defenderType;
        defender.layer = LayerMask.NameToLayer("Defender");
        SetDefenderRendering(
            defender,
            defenderType != DefenderType.Bomber,
            defenderType != DefenderType.Bomber);

        PartyDefenderAttack attack = defender.AddComponent<PartyDefenderAttack>();
        DefenderStats stats = GetStats(defenderType);
        int configuredDamage = stats.Damage;
        float configuredRange = stats.Range;
        if (defenderType == DefenderType.Archer)
        {
            configuredDamage += PermanentUpgradeManager.GetArcherDamageBonus();
            configuredRange += PermanentUpgradeManager.GetArcherRangeBonus();
        }

        float configuredAttackDelay = stats.AttackDelay;
        if (GameCheatSettings.TryGetDefenderOverride(defenderType, out DefenderCheatStats cheatStats))
        {
            configuredDamage = cheatStats.Damage;
            configuredAttackDelay = cheatStats.AttackDelay;
            configuredRange = cheatStats.AttackRange;
        }

        attack.Configure(
            defenderType,
            arrowPrefab,
            bomberBomb,
            GetPrimaryAttackSprite(defenderType),
            GetAlternateAttackSprite(defenderType),
            configuredDamage,
            configuredAttackDelay,
            configuredRange);
        activeDefenders.Add(defenderType);
    }

    private UpgradeData[] CreateRecruitmentCards()
    {
        return new[]
        {
            CreateRecruitmentCard(DefenderType.Soldier, UpgradeType.SoldierDefenderRecruit, "Call the Soldier", "Adds the Soldier to his castle tower for this run."),
            CreateRecruitmentCard(DefenderType.Warrior, UpgradeType.WarriorDefenderRecruit, "Call the Warrior", "Adds the Warrior to his castle tower for this run."),
            CreateRecruitmentCard(DefenderType.Wizard, UpgradeType.WizardDefenderRecruit, "Call the Wizard", "Adds the Wizard to his castle tower for this run."),
            CreateRecruitmentCard(DefenderType.Bomber, UpgradeType.BomberDefenderRecruit, "Call the Bomber", "Adds the Bomber to his castle tower for this run.")
        };
    }

    private UpgradeData CreateRecruitmentCard(DefenderType defenderType, UpgradeType upgradeType, string title, string description)
    {
        UpgradeData card = ScriptableObject.CreateInstance<UpgradeData>();
        card.name = defenderType + "MysticRecruitCard";
        card.hideFlags = HideFlags.DontSave;
        card.upgradeName = title;
        card.description = description + " Finding this card also unlocks the defender in the Shop.";
        card.rarity = UpgradeRarity.Mystic;
        card.upgradeType = upgradeType;

        if (defenderType == DefenderType.Bomber)
        {
            card.icon = bomberHead;
            return card;
        }

        GameObject prefab = GetPrefab(defenderType);
        if (prefab != null)
        {
            SpriteRenderer[] renderers = prefab.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].name == "Head")
                {
                    card.icon = renderers[i].sprite;
                    break;
                }
            }
        }

        return card;
    }

    private bool AreAllAdditionalDefendersOwned()
    {
        return PermanentUpgradeManager.IsOwned(PermanentUpgradeId.SoldierDefender) &&
               PermanentUpgradeManager.IsOwned(PermanentUpgradeId.WarriorDefender) &&
               PermanentUpgradeManager.IsOwned(PermanentUpgradeId.WizardDefender) &&
               PermanentUpgradeManager.IsOwned(PermanentUpgradeId.BomberDefender);
    }

    private GameObject GetPrefab(DefenderType defenderType)
    {
        switch (defenderType)
        {
            case DefenderType.Soldier: return soldierPrefab;
            case DefenderType.Warrior: return warriorPrefab;
            case DefenderType.Wizard: return wizardPrefab;
            case DefenderType.Bomber: return null;
            default: return archerPrefab;
        }
    }

    private Vector3 GetSlot(DefenderType defenderType)
    {
        switch (defenderType)
        {
            case DefenderType.Soldier: return soldierSlot;
            case DefenderType.Warrior: return warriorSlot;
            case DefenderType.Wizard: return wizardSlot;
            case DefenderType.Bomber: return bomberSlot;
            default: return archerSlot;
        }
    }

    private static DefenderStats GetStats(DefenderType defenderType)
    {
        switch (defenderType)
        {
            case DefenderType.Soldier: return new DefenderStats(2, 0.9f, 12f);
            case DefenderType.Warrior: return new DefenderStats(4, 1.2f, 12f);
            case DefenderType.Wizard: return new DefenderStats(3, 1.45f, 15f);
            case DefenderType.Bomber: return new DefenderStats(3, 1.8f, 18f);
            default: return new DefenderStats(1, 0.5f, 12f);
        }
    }

    private Sprite GetPrimaryAttackSprite(DefenderType defenderType)
    {
        switch (defenderType)
        {
            case DefenderType.Soldier: return soldierEgg;
            case DefenderType.Warrior: return warriorSword;
            case DefenderType.Wizard: return wizardOrb;
            default: return null;
        }
    }

    private Sprite GetAlternateAttackSprite(DefenderType defenderType)
    {
        switch (defenderType)
        {
            case DefenderType.Warrior: return warriorShield;
            case DefenderType.Wizard: return wizardFish;
            default: return null;
        }
    }

    private GameObject CreateCharacterVisual(DefenderType defenderType, Transform parent)
    {
        GameObject visual;
        if (defenderType == DefenderType.Bomber)
        {
            visual = CreateBomberVisual(parent);
        }
        else
        {
            GameObject prefab = GetPrefab(defenderType);
            if (prefab == null)
            {
                Debug.LogError("The " + defenderType + " defender prefab is not assigned on DefenderRosterManager.");
                return null;
            }

            visual = Instantiate(prefab, parent);
        }

        visual.name = defenderType + " Visual";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.SetActive(true);

        SpriteRenderer[] visualRenderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
        int assignedSpriteCount = 0;
        for (int i = 0; i < visualRenderers.Length; i++)
        {
            visualRenderers[i].enabled = true;
            if (visualRenderers[i].sprite != null)
            {
                assignedSpriteCount++;
            }
        }

        if (assignedSpriteCount == 0)
        {
            Debug.LogError(defenderType + " visual loaded, but none of its SpriteRenderers have a sprite asset.");
            visual.SetActive(false);
            Destroy(visual);
            return null;
        }

        SetDefenderRendering(
            visual,
            defenderType != DefenderType.Bomber,
            defenderType != DefenderType.Bomber);
        return visual;
    }

    private void ResolveDefenderMaterialFromSceneVisual()
    {
        if (defenderMaterial != null || playerDefender == null)
        {
            return;
        }

        SpriteRenderer[] sceneRenderers = playerDefender.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < sceneRenderers.Length; i++)
        {
            if (sceneRenderers[i].sprite == null || sceneRenderers[i].sharedMaterial == null)
            {
                continue;
            }

            defenderMaterial = sceneRenderers[i].sharedMaterial;
            return;
        }

        Debug.LogError("Could not resolve the defender material from the original Archer visual.");
    }

    private GameObject CreateBomberVisual(Transform parent)
    {
        GameObject visual = new GameObject("Bomber Visual");
        visual.transform.SetParent(parent, false);

        CreateSpritePart(visual.transform, "Body", bomberBody, new Vector3(0f, 0f, 0f), 0.12f, 1);
        CreateSpritePart(visual.transform, "Left_Foot", bomberLeftFoot, new Vector3(-0.24f, -0.62f, 0f), 0.06f, 0);
        CreateSpritePart(visual.transform, "Right_Foot", bomberRightFoot, new Vector3(0.24f, -0.62f, 0f), 0.06f, 0);
        CreateSpritePart(visual.transform, "Head", bomberHead, new Vector3(0f, 0.72f, 0f), 0.14f, 3);
        CreateSpritePart(visual.transform, "Weapon", bomberBomb, new Vector3(-0.68f, 0.08f, 0f), 0.075f, 4);

        return visual;
    }

    private static void CreateSpritePart(
        Transform parent,
        string objectName,
        Sprite sprite,
        Vector3 localPosition,
        float scale,
        int sortingOrder)
    {
        if (sprite == null)
        {
            Debug.LogWarning("Bomber sprite part is missing: " + objectName);
            return;
        }

        GameObject part = new GameObject(objectName, typeof(SpriteRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = Vector3.one * scale;

        SpriteRenderer renderer = part.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Defender";
        renderer.sortingOrder = sortingOrder;
    }

    private void SetDefenderRendering(
        GameObject defender,
        bool applyJovialMaterial,
        bool flipHorizontally)
    {
        int defenderLayer = LayerMask.NameToLayer("Defender");
        Vector3 scale = defender.transform.localScale;
        scale.x = flipHorizontally ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
        defender.transform.localScale = scale;

        Transform[] transforms = defender.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            transforms[i].gameObject.layer = defenderLayer;
        }

        SpriteRenderer[] renderers = defender.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sortingLayerName = "Defender";
            if (applyJovialMaterial && renderers[i].sprite != null && defenderMaterial != null)
            {
                renderers[i].sharedMaterial = defenderMaterial;
            }
        }
    }

    private readonly struct DefenderStats
    {
        public DefenderStats(int damage, float attackDelay, float range)
        {
            Damage = damage;
            AttackDelay = attackDelay;
            Range = range;
        }

        public int Damage { get; }
        public float AttackDelay { get; }
        public float Range { get; }
    }
}
