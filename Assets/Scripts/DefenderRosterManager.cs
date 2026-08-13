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

    [Header("Static Defender Presentation")]
    [SerializeField] private Sprite staticSawsan;
    [SerializeField] private Sprite staticDaniel;
    [SerializeField] private Sprite staticYarden;
    [SerializeField] private Sprite staticYuval;
    [SerializeField] private Sprite staticNadav;
    [SerializeField] private Transform sawsanStation;
    [SerializeField] private Transform danielStation;
    [SerializeField] private Transform yardenStation;
    [SerializeField] private Transform yuvalStation;
    [SerializeField] private Transform nadavStation;

    [Header("Shared Projectile")]
    [SerializeField] private GameObject arrowPrefab;

    [Header("Unique Defender Attack Sprites")]
    [SerializeField] private Sprite soldierEgg;
    [SerializeField] private Sprite warriorSword;
    [SerializeField] private Sprite warriorShield;
    [SerializeField] private Sprite wizardOrb;
    [SerializeField] private Sprite wizardFish;

    [Header("Starting Defender Selection")]
    [SerializeField] private StartingDefenderSelectionView startingDefenderSelectionView;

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

    public static bool IsChoosingStarter => instance != null && instance.isChoosingStarter;

    private void Awake()
    {
        instance = this;

        ResolveDefenderMaterialFromSceneVisual();
        DisablePresentationPreviews();

        if (worldParent == null && playerDefender != null)
        {
            worldParent = playerDefender.transform.parent;
        }

        if (AreAllDefendersOwned())
        {
            ConfigureRun(DefenderType.Archer);
            return;
        }

        timeScaleBeforeSelection = Time.timeScale;
        Time.timeScale = 0f;
        isChoosingStarter = true;
        startingDefenderSelectionView?.Show();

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

    public void SelectStartingDefender(DefenderType defenderType)
    {
        if (isChoosingStarter)
        {
            ConfigureRun(defenderType);
        }
    }

    public static bool CanRecruitForRun(DefenderType defenderType)
    {
        return instance != null &&
               !instance.activeDefenders.Contains(defenderType);
    }

    public static void RecruitForRun(DefenderType defenderType)
    {
        if (instance == null)
        {
            return;
        }

        MarkCardDiscovered(defenderType);
        instance.SpawnAiDefender(defenderType);
    }

    public static bool HasDiscoveredCard(DefenderType defenderType)
    {
        return PlayerPrefs.GetInt(DiscoveryPrefix + defenderType, 0) > 0;
    }

    public static void MarkCardDiscovered(DefenderType defenderType)
    {
        SetCardDiscoveredForCheat(defenderType, true);
    }

    public static void SetCardDiscoveredForCheat(DefenderType defenderType, bool discovered)
    {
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
        startingDefenderSelectionView?.Hide();
        isChoosingStarter = false;
        activeDefenders.Clear();
        ConfigurePlayerDefender(starter);
        activeDefenders.Add(starter);

        SpawnOwnedDefender(DefenderType.Archer, PermanentUpgradeId.ArcherDefender);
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

        Transform presentationFirePoint = CreateStaticDefenderVisual(defenderType, playerDefender.transform);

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
                GetAlternateAttackSprite(defenderType),
                presentationFirePoint);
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
        Transform presentationFirePoint = CreateStaticDefenderVisual(defenderType, defender.transform);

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
            configuredRange,
            presentationFirePoint);
        activeDefenders.Add(defenderType);
    }

    private UpgradeData[] CreateRecruitmentCards()
    {
        return new[]
        {
            CreateRecruitmentCard(DefenderType.Archer, UpgradeType.ArcherDefenderRecruit, "Call Sharp-Eyed Sawsan", "Adds Sawsan to her castle tower for this run."),
            CreateRecruitmentCard(DefenderType.Soldier, UpgradeType.SoldierDefenderRecruit, "Call the Soldier", "Adds the Soldier to his castle tower for this run."),
            CreateRecruitmentCard(DefenderType.Warrior, UpgradeType.WarriorDefenderRecruit, "Call the Warrior", "Adds the Warrior to his castle tower for this run."),
            CreateRecruitmentCard(DefenderType.Wizard, UpgradeType.WizardDefenderRecruit, "Call the Wizard", "Adds the Wizard to his castle tower for this run."),
            CreateRecruitmentCard(DefenderType.Bomber, UpgradeType.BomberDefenderRecruit, "Call the Bomber", "Adds the Bomber to his castle tower for this run.")
        };
    }

    private UpgradeData CreateRecruitmentCard(DefenderType defenderType, UpgradeType upgradeType, string title, string description)
    {
        UpgradeData card = ScriptableObject.CreateInstance<UpgradeData>();
        card.name = defenderType == DefenderType.Archer
            ? "RangerMysticRecruitCard"
            : defenderType + "MysticRecruitCard";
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

    private bool AreAllDefendersOwned()
    {
        return PermanentUpgradeManager.IsOwned(PermanentUpgradeId.ArcherDefender) &&
               PermanentUpgradeManager.IsOwned(PermanentUpgradeId.SoldierDefender) &&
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

    private Transform CreateStaticDefenderVisual(DefenderType defenderType, Transform gameplayRoot)
    {
        Sprite sprite = GetStaticDefenderSprite(defenderType);
        if (sprite == null)
        {
            Debug.LogWarning("Static defender sprite is missing for " + defenderType +
                             ". Keeping the legacy visual visible.");
            return null;
        }

        Transform station = GetPresentationStation(defenderType);
        if (station == null)
        {
            Debug.LogWarning("Presentation station is missing for " + defenderType +
                             ". Keeping the legacy visual visible.");
            return null;
        }

        // Preserve the complete legacy hierarchy for systems such as recruitment-card
        // icon lookup, but remove it from presentation without touching gameplay objects.
        SpriteRenderer[] legacyRenderers = gameplayRoot.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < legacyRenderers.Length; i++)
        {
            legacyRenderers[i].enabled = false;
        }

        GameObject visualRootObject = new GameObject("StaticVisualRoot");
        Transform visualRoot = visualRootObject.transform;
        visualRoot.SetParent(gameplayRoot, false);
        visualRoot.position = station.position;
        visualRoot.rotation = station.rotation;

        Vector3 parentScale = gameplayRoot.lossyScale;
        Vector3 stationScale = station.lossyScale;
        visualRoot.localScale = new Vector3(
            SafeScaleRatio(stationScale.x, parentScale.x),
            SafeScaleRatio(stationScale.y, parentScale.y),
            SafeScaleRatio(stationScale.z, parentScale.z));

        GameObject spriteObject = new GameObject("StaticDefenderSprite", typeof(SpriteRenderer));
        spriteObject.layer = LayerMask.NameToLayer("Defender");
        spriteObject.transform.SetParent(visualRoot, false);
        spriteObject.transform.localPosition = Vector3.zero;
        spriteObject.transform.localRotation = Quaternion.identity;
        spriteObject.transform.localScale = Vector3.one;

        SpriteRenderer renderer = spriteObject.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.flipX = ShouldFlipStaticSprite(defenderType);
        renderer.sortingLayerName = "Defender";
        renderer.sortingOrder = -8;

        Transform stationFirePoint = station.Find("FirePoint");
        return stationFirePoint;
    }

    private Sprite GetStaticDefenderSprite(DefenderType defenderType)
    {
        switch (defenderType)
        {
            case DefenderType.Soldier: return staticDaniel;
            case DefenderType.Warrior: return staticYarden;
            case DefenderType.Wizard: return staticYuval;
            case DefenderType.Bomber: return staticNadav;
            default: return staticSawsan;
        }
    }

    private Transform GetPresentationStation(DefenderType defenderType)
    {
        switch (defenderType)
        {
            case DefenderType.Soldier: return danielStation;
            case DefenderType.Warrior: return yardenStation;
            case DefenderType.Wizard: return yuvalStation;
            case DefenderType.Bomber: return nadavStation;
            default: return sawsanStation;
        }
    }

    private void DisablePresentationPreviews()
    {
        Transform[] stations = { sawsanStation, danielStation, yardenStation, yuvalStation, nadavStation };
        for (int i = 0; i < stations.Length; i++)
        {
            if (stations[i] == null)
            {
                continue;
            }

            SpriteRenderer preview = stations[i].GetComponent<SpriteRenderer>();
            if (preview != null)
            {
                preview.enabled = false;
            }
        }
    }

    private static bool ShouldFlipStaticSprite(DefenderType defenderType)
    {
        // Sawsan's source artwork already faces left. The other supplied images face right.
        return defenderType != DefenderType.Archer;
    }

    private static float SafeScaleRatio(float desiredWorldScale, float parentScale)
    {
        return Mathf.Abs(parentScale) > 0.0001f
            ? desiredWorldScale / parentScale
            : desiredWorldScale;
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
