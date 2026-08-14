using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

/// <summary>
/// Editor utility that creates all boss prefabs, a crystal weak-point prefab,
/// and a slime-clone prefab, then wires them into the WaveManager.
///
/// Usage: Unity menu → Tools → Generate Boss Prefabs
/// </summary>
public class BossPrefabGenerator : EditorWindow
{
    private const string PrefabFolder = "Assets/Prefab";
    private const int BossLayer = 8; // Same layer as existing enemies

    [MenuItem("Tools/Generate Boss Prefabs")]
    public static void GenerateBossPrefabs()
    {
        // Ensure the prefab folder exists.
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Prefab");
        }

        // Find a sprite to use for each boss. We search the project for known sprite assets.
        Sprite wizardSprite = FindFirstSprite("Assets/NewEnemies/EVil Wizard/Sprites", "Idle");
        Sprite wizard2Sprite = FindFirstSprite("Assets/NewEnemies/Evil Wizard 2/Sprites", "Idle");
        Sprite slimeSprite = FindFirstSprite("Assets/NewEnemies/BossDemonSlime/individual sprites/01_demon_idle", "demon_idle_1");

        // Find an existing enemy prefab to copy the BloodEffect reference from.
        BloodEffect bloodEffectPrefab = FindBloodEffectPrefab();

        // Find skeleton prefab for MagicianBoss summons.
        GameObject skeletonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/SkeletonEnemy.prefab");
        if (skeletonPrefab == null)
        {
            skeletonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/EnemyBase.prefab");
        }

        // ── Crystal weak-point prefab (for ChargeBoss) ──
        GameObject crystalPrefab = CreateCrystalPrefab();

        // ── Slime clone prefab (for DemonSlimeBoss) ──
        GameObject slimeClonePrefab = CreateSlimeClonePrefab(slimeSprite, bloodEffectPrefab);

        // ── Boss 1: Charge Boss (Evil Wizard 2 visuals) ──
        GameObject chargeBossPrefab = CreateBossPrefab<ChargeBoss>(
            "ChargeBoss",
            wizard2Sprite,
            "Dark Sorcerer",
            maxHealth: 80,
            damage: 15,
            moveSpeed: 0.6f,
            bloodEffectPrefab,
            scaleMultiplier: 2.5f
        );

        // Wire the crystal prefab into the ChargeBoss component.
        ChargeBoss chargeBossComponent = chargeBossPrefab.GetComponent<ChargeBoss>();
        if (chargeBossComponent != null)
        {
            SerializedObject chargeSO = new SerializedObject(chargeBossComponent);
            SerializedProperty crystalProp = chargeSO.FindProperty("crystalPrefab");
            if (crystalProp != null)
            {
                crystalProp.objectReferenceValue = crystalPrefab;
                chargeSO.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        SavePrefab(chargeBossPrefab, "ChargeBoss");

        // ── Boss 2: Magician Boss (Evil Wizard 1 visuals) ──
        GameObject magicianBossPrefab = CreateBossPrefab<MagicianBoss>(
            "MagicianBoss",
            wizardSprite,
            "The Necromancer",
            maxHealth: 60,
            damage: 12,
            moveSpeed: 0.8f,
            bloodEffectPrefab,
            scaleMultiplier: 2.5f
        );

        // Wire the skeleton prefab into the MagicianBoss component.
        MagicianBoss magBossComponent = magicianBossPrefab.GetComponent<MagicianBoss>();
        if (magBossComponent != null && skeletonPrefab != null)
        {
            SerializedObject magSO = new SerializedObject(magBossComponent);
            SerializedProperty skelProp = magSO.FindProperty("skeletonPrefab");
            if (skelProp != null)
            {
                skelProp.objectReferenceValue = skeletonPrefab;
                magSO.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        SavePrefab(magicianBossPrefab, "MagicianBoss");

        // ── Boss 3: Demon Slime Boss ──
        GameObject demonSlimeBossPrefab = CreateBossPrefab<DemonSlimeBoss>(
            "DemonSlimeBoss",
            slimeSprite,
            "Demon Slime",
            maxHealth: 100,
            damage: 8,
            moveSpeed: 0.5f,
            bloodEffectPrefab,
            scaleMultiplier: 3f
        );

        // Wire the slime clone prefab.
        DemonSlimeBoss demonComponent = demonSlimeBossPrefab.GetComponent<DemonSlimeBoss>();
        if (demonComponent != null && slimeClonePrefab != null)
        {
            SerializedObject demonSO = new SerializedObject(demonComponent);
            SerializedProperty cloneProp = demonSO.FindProperty("clonePrefab");
            if (cloneProp != null)
            {
                cloneProp.objectReferenceValue = slimeClonePrefab;
                demonSO.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        SavePrefab(demonSlimeBossPrefab, "DemonSlimeBoss");

        // ── Auto-wire bosses into WaveManager in the current scene ──
        WireToWaveManager();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "Boss Prefabs Generated",
            "Created:\n" +
            "• ChargeBoss (Dark Sorcerer)\n" +
            "• MagicianBoss (The Necromancer)\n" +
            "• DemonSlimeBoss (Demon Slime)\n" +
            "• ChargeCrystal (weak point)\n" +
            "• SlimeClone (minion)\n\n" +
            "All bosses have been wired into the WaveManager.\n" +
            "Bosses spawn every 10th wave.",
            "OK");
    }

    /// <summary>
    /// Creates a boss prefab with all required components.
    /// </summary>
    private static GameObject CreateBossPrefab<T>(
        string name,
        Sprite sprite,
        string displayName,
        int maxHealth,
        int damage,
        float moveSpeed,
        BloodEffect bloodEffectPrefab,
        float scaleMultiplier = 2f) where T : BossBase
    {
        // ── Root GameObject ──
        GameObject root = new GameObject(name);
        root.tag = "Enemy";
        root.layer = BossLayer;

        // Rigidbody2D: kinematic-style movement (gravity off, freeze rotation).
        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionY;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Animator (required by PlayerMovement, even if no controller assigned).
        root.AddComponent<Animator>();

        // Main collider on the root — used for physics/movement collision.
        BoxCollider2D rootCollider = root.AddComponent<BoxCollider2D>();
        rootCollider.size = new Vector2(1.5f, 2f);
        rootCollider.offset = new Vector2(0f, 1f);

        // PlayerMovement drives the enemy toward the wall.
        PlayerMovement movement = root.AddComponent<PlayerMovement>();
        movement.moveSpeed = moveSpeed;

        // The boss-specific script (ChargeBoss, MagicianBoss, or DemonSlimeBoss).
        T bossScript = root.AddComponent<T>();
        SetSerializedField(bossScript, "bossDisplayName", displayName);

        // ── Body child (sprite visual) ──
        GameObject body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        body.layer = BossLayer;

        SpriteRenderer sr = body.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 5;
        // Scale the sprite up so bosses look bigger than normal enemies.
        body.transform.localScale = Vector3.one * scaleMultiplier;

        // EnemyEffects for hit flash and blood.
        EnemyEffects effects = body.AddComponent<EnemyEffects>();
        if (bloodEffectPrefab != null)
        {
            SetSerializedField(effects, "bloodEffectPrefab", bloodEffectPrefab);
        }
        // Use fade death since bosses won't have authored death animations initially.
        SetSerializedField(effects, "useFadeDeath", true);
        SetSerializedField(effects, "useAnimatorDeath", false);

        // EnemyHealth on the body child — discovered by GetComponentInChildren.
        EnemyHealth health = body.AddComponent<EnemyHealth>();
        SetSerializedField(health, "maxHealth", maxHealth);
        SetSerializedField(health, "reportDeathToWaveManager", true);

        // ── AttackRange child (trigger collider + attack logic) ──
        GameObject attackRange = new GameObject("AttackRange");
        attackRange.transform.SetParent(root.transform, false);
        attackRange.transform.localPosition = new Vector3(0.85f, 2.38f, 0f);
        attackRange.layer = BossLayer;

        CircleCollider2D attackTrigger = attackRange.AddComponent<CircleCollider2D>();
        attackTrigger.isTrigger = true;
        attackTrigger.radius = 1f;

        EnemyAttack attack = attackRange.AddComponent<EnemyAttack>();
        SetSerializedField(attack, "damage", damage);

        // ── Health bar (world-space Canvas on the enemy) ──
        CreateEnemyHealthBar(root, health);

        return root;
    }

    /// <summary>
    /// Creates a small crystal weak-point prefab for the ChargeBoss.
    /// </summary>
    private static GameObject CreateCrystalPrefab()
    {
        GameObject crystal = new GameObject("ChargeCrystal");
        crystal.tag = "Enemy";
        crystal.layer = BossLayer;

        // Simple collider so arrows can hit it.
        BoxCollider2D col = crystal.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1f, 1f);

        // Visual — a tinted white square (placeholder).
        SpriteRenderer sr = crystal.AddComponent<SpriteRenderer>();
        sr.color = new Color(0.3f, 0.8f, 1f, 1f);
        sr.sortingOrder = 10;
        crystal.transform.localScale = Vector3.one * 0.8f;

        // Give the crystal its own sprite (a simple built-in).
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // Health — low HP so the player can destroy it quickly.
        EnemyHealth health = crystal.AddComponent<EnemyHealth>();
        SetSerializedField(health, "maxHealth", 8);
        // Crystal death should NOT count toward wave completion.
        SetSerializedField(health, "reportDeathToWaveManager", false);

        // Effects for hit feedback.
        EnemyEffects effects = crystal.AddComponent<EnemyEffects>();
        SetSerializedField(effects, "useFadeDeath", true);
        SetSerializedField(effects, "useAnimatorDeath", false);
        SetSerializedField(effects, "bloodColor", new Color(0.3f, 0.7f, 1f, 1f));

        CreateEnemyHealthBar(crystal, health);

        string path = PrefabFolder + "/ChargeCrystal.prefab";
        path = AssetDatabase.GenerateUniqueAssetPath(path);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(crystal, path);
        Object.DestroyImmediate(crystal);
        return prefab;
    }

    /// <summary>
    /// Creates a small slime clone prefab for the DemonSlimeBoss.
    /// </summary>
    private static GameObject CreateSlimeClonePrefab(Sprite slimeSprite, BloodEffect bloodEffectPrefab)
    {
        GameObject clone = new GameObject("SlimeClone");
        clone.tag = "Enemy";
        clone.layer = BossLayer;

        Rigidbody2D rb = clone.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionY;

        clone.AddComponent<Animator>();

        BoxCollider2D col = clone.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.8f, 0.8f);
        col.offset = new Vector2(0f, 0.4f);

        PlayerMovement movement = clone.AddComponent<PlayerMovement>();
        movement.moveSpeed = 1.5f;

        // Body child with sprite.
        GameObject body = new GameObject("Body");
        body.transform.SetParent(clone.transform, false);
        body.layer = BossLayer;

        SpriteRenderer sr = body.AddComponent<SpriteRenderer>();
        sr.sprite = slimeSprite;
        sr.sortingOrder = 5;
        // Smaller than the boss.
        body.transform.localScale = Vector3.one * 1f;

        EnemyEffects effects = body.AddComponent<EnemyEffects>();
        if (bloodEffectPrefab != null)
        {
            SetSerializedField(effects, "bloodEffectPrefab", bloodEffectPrefab);
        }
        SetSerializedField(effects, "useFadeDeath", true);
        SetSerializedField(effects, "useAnimatorDeath", false);
        SetSerializedField(effects, "bloodColor", new Color(0.2f, 0.8f, 0.2f, 1f));

        EnemyHealth health = body.AddComponent<EnemyHealth>();
        SetSerializedField(health, "maxHealth", 3);
        SetSerializedField(health, "reportDeathToWaveManager", true);

        // Attack range.
        GameObject attackRange = new GameObject("AttackRange");
        attackRange.transform.SetParent(clone.transform, false);
        attackRange.transform.localPosition = new Vector3(0.5f, 0.4f, 0f);
        attackRange.layer = BossLayer;

        CircleCollider2D attackTrigger = attackRange.AddComponent<CircleCollider2D>();
        attackTrigger.isTrigger = true;
        attackTrigger.radius = 0.5f;

        EnemyAttack attack = attackRange.AddComponent<EnemyAttack>();
        SetSerializedField(attack, "damage", 3);

        CreateEnemyHealthBar(clone, health);

        string path = PrefabFolder + "/SlimeClone.prefab";
        path = AssetDatabase.GenerateUniqueAssetPath(path);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(clone, path);
        Object.DestroyImmediate(clone);
        return prefab;
    }

    /// <summary>
    /// Creates a simple world-space health bar canvas on an enemy.
    /// </summary>
    private static void CreateEnemyHealthBar(GameObject enemy, EnemyHealth healthComponent)
    {
        // Canvas container.
        GameObject canvasObj = new GameObject("Canvas");
        canvasObj.layer = 5; // UI layer
        canvasObj.transform.SetParent(enemy.transform, false);

        RectTransform canvasRect = canvasObj.AddComponent<RectTransform>();
        canvasRect.localPosition = new Vector3(-1f, 5.5f, 0f);
        canvasRect.localScale = new Vector3(15f, 15f, 1f);
        canvasRect.sizeDelta = new Vector2(10f, 10f);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        canvasObj.AddComponent<CanvasScaler>();

        // Health bar root.
        GameObject barRoot = new GameObject("EnemyHealthBar");
        barRoot.layer = 5;
        barRoot.transform.SetParent(canvasObj.transform, false);

        RectTransform barRect = barRoot.AddComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.5f, 0.5f);
        barRect.anchorMax = new Vector2(0.5f, 0.5f);
        barRect.sizeDelta = new Vector2(0f, 0f);
        barRect.pivot = new Vector2(0f, 1f);
        barRect.localScale = new Vector3(0.001f, 0.001f, 0.001f);

        // Background bar.
        GameObject bgBar = new GameObject("Background");
        bgBar.layer = 5;
        bgBar.transform.SetParent(barRoot.transform, false);

        RectTransform bgRect = bgBar.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = new Vector2(140f, 16f);
        bgRect.anchoredPosition = Vector2.zero;

        Image bgImage = bgBar.AddComponent<Image>();
        bgImage.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);

        // Fill bar.
        GameObject fillBar = new GameObject("HealthFill");
        fillBar.layer = 5;
        fillBar.transform.SetParent(barRoot.transform, false);

        RectTransform fillRect = fillBar.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = new Vector2(136f, 12f);
        fillRect.anchoredPosition = Vector2.zero;

        Image fillImage = fillBar.AddComponent<Image>();
        fillImage.color = new Color(0.85f, 0.15f, 0.15f, 1f);
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 1f;

        // Wire the fill image into EnemyHealth.
        if (healthComponent != null)
        {
            SetSerializedField(healthComponent, "healthFill", fillImage);
        }
    }

    /// <summary>
    /// Saves a root GameObject as a prefab and destroys the scene instance.
    /// </summary>
    private static void SavePrefab(GameObject obj, string name)
    {
        string path = PrefabFolder + "/" + name + ".prefab";
        path = AssetDatabase.GenerateUniqueAssetPath(path);
        PrefabUtility.SaveAsPrefabAsset(obj, path);
        Object.DestroyImmediate(obj);
    }

    /// <summary>
    /// Finds all boss prefabs and assigns them to the WaveManager in the scene.
    /// </summary>
    private static void WireToWaveManager()
    {
        WaveManager waveManager = Object.FindAnyObjectByType<WaveManager>();
        if (waveManager == null)
        {
            Debug.LogWarning("BossPrefabGenerator: No WaveManager found in the current scene. " +
                "Open SampleScene and run this tool again, or drag the boss prefabs into the " +
                "WaveManager's Boss Prefab array manually.");
            return;
        }

        GameObject chargeBoss = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/ChargeBoss.prefab");
        GameObject magicianBoss = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/MagicianBoss.prefab");
        GameObject demonSlimeBoss = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/DemonSlimeBoss.prefab");

        SerializedObject waveSO = new SerializedObject(waveManager);
        SerializedProperty bossProp = waveSO.FindProperty("bossPrefabs");

        if (bossProp == null)
        {
            Debug.LogWarning("BossPrefabGenerator: Could not find bossPrefabs field on WaveManager.");
            return;
        }

        // Count how many valid boss prefabs we found.
        int count = 0;
        if (chargeBoss != null) count++;
        if (magicianBoss != null) count++;
        if (demonSlimeBoss != null) count++;

        bossProp.arraySize = count;
        int index = 0;

        if (chargeBoss != null)
        {
            bossProp.GetArrayElementAtIndex(index++).objectReferenceValue = chargeBoss;
        }

        if (magicianBoss != null)
        {
            bossProp.GetArrayElementAtIndex(index++).objectReferenceValue = magicianBoss;
        }

        if (demonSlimeBoss != null)
        {
            bossProp.GetArrayElementAtIndex(index++).objectReferenceValue = demonSlimeBoss;
        }

        waveSO.ApplyModifiedProperties();
        EditorUtility.SetDirty(waveManager);

        Debug.Log("BossPrefabGenerator: Assigned " + count + " boss prefabs to WaveManager.");
    }

    // ── Helpers ──

    /// <summary>
    /// Sets a private serialized field on a MonoBehaviour via SerializedObject.
    /// </summary>
    private static void SetSerializedField(Object target, string fieldName, object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(fieldName);

        if (prop == null)
        {
            Debug.LogWarning("Could not find serialized field '" + fieldName + "' on " + target.GetType().Name);
            return;
        }

        switch (value)
        {
            case int intVal:
                prop.intValue = intVal;
                break;
            case float floatVal:
                prop.floatValue = floatVal;
                break;
            case bool boolVal:
                prop.boolValue = boolVal;
                break;
            case string strVal:
                prop.stringValue = strVal;
                break;
            case Color colorVal:
                prop.colorValue = colorVal;
                break;
            case Object objVal:
                prop.objectReferenceValue = objVal;
                break;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Searches a folder for the first sprite whose name contains the given filter.
    /// </summary>
    private static Sprite FindFirstSprite(string folder, string nameFilter)
    {
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            // For sprite sheets, load all sub-assets.
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object asset in assets)
            {
                if (asset is Sprite sprite && sprite.name.Contains(nameFilter))
                {
                    return sprite;
                }
            }
        }

        // Fallback: try loading the texture and getting its first sprite.
        string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D " + nameFilter, new[] { folder });
        if (textureGuids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(textureGuids[0]);
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object asset in subAssets)
            {
                if (asset is Sprite sprite)
                {
                    return sprite;
                }
            }

            // Last resort: load as Texture2D and create a sprite.
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        Debug.LogWarning("BossPrefabGenerator: Could not find sprite with filter '" + nameFilter + "' in " + folder);
        return null;
    }

    /// <summary>
    /// Searches existing enemy prefabs for a BloodEffect reference to reuse.
    /// </summary>
    private static BloodEffect FindBloodEffectPrefab()
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab" });
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            EnemyEffects effects = prefab.GetComponentInChildren<EnemyEffects>(true);
            if (effects == null) continue;

            SerializedObject so = new SerializedObject(effects);
            SerializedProperty bloodProp = so.FindProperty("bloodEffectPrefab");
            if (bloodProp != null && bloodProp.objectReferenceValue != null)
            {
                return bloodProp.objectReferenceValue as BloodEffect;
            }
        }

        return null;
    }
}
