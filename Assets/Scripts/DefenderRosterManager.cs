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

    [Header("Generated Bomber Sprite Parts")]
    [SerializeField] private Sprite bomberHead;
    [SerializeField] private Sprite bomberBody;
    [SerializeField] private Sprite bomberLeftFoot;
    [SerializeField] private Sprite bomberRightFoot;
    [SerializeField] private Sprite bomberBomb;

    [Header("Shared Projectile")]
    [SerializeField] private GameObject arrowPrefab;

    [Header("Fixed Castle Tower Slots")]
    [Tooltip("Adjust these positions later to match the final castle tower artwork.")]
    [SerializeField] private Vector3 archerSlot = new Vector3(2.2f, 1.1f, 0f);
    [SerializeField] private Vector3 soldierSlot = new Vector3(4.9f, 2.4f, 0f);
    [SerializeField] private Vector3 warriorSlot = new Vector3(7.8f, 2.4f, 0f);
    [SerializeField] private Vector3 wizardSlot = new Vector3(10.6f, 1.1f, 0f);
    [SerializeField] private Vector3 bomberSlot = new Vector3(6.35f, 3.8f, 0f);

    private static DefenderRosterManager instance;
    private readonly HashSet<DefenderType> activeDefenders = new HashSet<DefenderType>();
    private bool isChoosingStarter;
    private float timeScaleBeforeSelection = 1f;

    public static bool IsChoosingStarter => instance != null && instance.isChoosingStarter;

    private void Awake()
    {
        instance = this;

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

        if (playerDefender != null)
        {
            playerDefender.SetActive(false);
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

    private void OnGUI()
    {
        if (!isChoosingStarter)
        {
            return;
        }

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
        if (defenderType == DefenderType.Archer)
        {
            return;
        }

        PlayerPrefs.SetInt(DiscoveryPrefix + defenderType, 1);
        PlayerPrefs.Save();
    }

    private void ConfigureRun(DefenderType starter)
    {
        isChoosingStarter = false;
        activeDefenders.Clear();
        ConfigurePlayerDefender(starter);
        activeDefenders.Add(starter);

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

        for (int i = playerDefender.transform.childCount - 1; i >= 0; i--)
        {
            GameObject oldVisual = playerDefender.transform.GetChild(i).gameObject;
            oldVisual.SetActive(false);
            Destroy(oldVisual);
        }

        CreateCharacterVisual(defenderType, playerDefender.transform);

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
            stats.Damage = defenderStats.Damage + permanentDamageBonus;
            stats.AttackDelay = defenderStats.AttackDelay;
            stats.AttackRange = defenderStats.Range + permanentRangeBonus;
        }

        BowWeapon playerWeapon = playerDefender.GetComponent<BowWeapon>();
        if (playerWeapon != null)
        {
            playerWeapon.ConfigureBomberMode(defenderType == DefenderType.Bomber, bomberBomb);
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
        SetDefenderRendering(defender);

        PartyDefenderAttack attack = defender.AddComponent<PartyDefenderAttack>();
        DefenderStats stats = GetStats(defenderType);
        attack.Configure(defenderType, arrowPrefab, bomberBomb, stats.Damage, stats.AttackDelay, stats.Range);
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
            case DefenderType.Soldier: return new DefenderStats(2, 0.9f, 10f);
            case DefenderType.Warrior: return new DefenderStats(4, 1.2f, 4f);
            case DefenderType.Wizard: return new DefenderStats(3, 1.45f, 12f);
            case DefenderType.Bomber: return new DefenderStats(3, 1.8f, 10f);
            default: return new DefenderStats(1, 0.5f, 12f);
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
                return null;
            }

            visual = Instantiate(prefab, parent);
        }

        visual.name = defenderType + " Visual";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        SetDefenderRendering(visual);
        return visual;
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

    private static void SetDefenderRendering(GameObject defender)
    {
        int defenderLayer = LayerMask.NameToLayer("Defender");
        Vector3 scale = defender.transform.localScale;
        scale.x = -Mathf.Abs(scale.x);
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
