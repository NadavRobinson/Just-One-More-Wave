using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using System.Collections;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 3;

    [Header("UI Health Bar")]
    [SerializeField] private Image healthFill;

    [Header("Reward Settings")]
    [SerializeField] private int waveGoldReward = 2;

    [Header("Wave Tracking")]
    [Tooltip("When false, death will not notify WaveManager (use for boss weak points).")]
    [SerializeField] private bool reportDeathToWaveManager = true;

    [Header("Audio")]
    [Tooltip("Optional death sound played through the AudioManager (SFX channel).")]
    [SerializeField] private AudioClip deathSound;

    [Header("Freeze Visual Settings")]
    [SerializeField] private Color freezeOverlayColor = new Color(0.7f, 0.9f, 1f, 0.45f);
    [SerializeField] private Vector2 freezeOverlayPadding = new Vector2(0.2f, 0.2f);
    [SerializeField] private Vector2 freezeOverlayOffset = new Vector2(-0.24f, 0f);
    [SerializeField] private Vector2 freezeOverlayExtraSize = new Vector2(1.5f, 1.25f);

    private int currentHealth;
    private bool isDead;
    private System.Func<bool> fatalDamageHandler;
    private WaveManager waveManager;
    private int configuredMaxHealth;
    private int baseMaxHealth;
    private EnemyEffects effects;
    private PlayerMovement enemyMovement;
    private EnemyAttack enemyAttack;
    private ShieldEnemy shieldEnemy;
    private GameObject freezeOverlayObject;
    private float freezeVisualEndTime;
    private float freezeDamageEndTime;
    private Coroutine freezeDamageCoroutine;

    private static Sprite freezeOverlaySprite;

    private void Awake()
    {
        if (healthFill == null)
        {
            healthFill = FindHealthFill();
        }

        configuredMaxHealth = maxHealth;
        EnemyCheatType enemyType = GameCheatSettings.GetEnemyType(this);
        if (GameCheatSettings.TryGetEnemyOverride(enemyType, out EnemyCheatStats cheatStats))
        {
            maxHealth = cheatStats.MaxHealth;
        }

        baseMaxHealth = maxHealth;
        waveGoldReward = GetConfiguredWaveGoldReward();

        // Set the enemy health when it is created.
        currentHealth = maxHealth;
        Debug.Log("max health increased. New max health: " + maxHealth);

        // Find the active WaveManager in the scene.
        waveManager = FindAnyObjectByType<WaveManager>();

        // Cache the hit/death effects component if one is present.
        effects = GetComponentInChildren<EnemyEffects>();
        enemyMovement = GetComponentInParent<PlayerMovement>();
        enemyAttack = GetComponentInChildren<EnemyAttack>();
        shieldEnemy = GetComponentInParent<ShieldEnemy>();
        if (shieldEnemy == null)
        {
            shieldEnemy = GetComponentInChildren<ShieldEnemy>();
        }

        // Make sure the health bar starts full.
        UpdateHealthBar();
    }

    private void Update()
    {
        if (freezeOverlayObject != null && Time.time >= freezeVisualEndTime)
        {
            HideFreezeVisual();
        }
    }

    public void TakeDamage(int damageAmount)
    {
        TakeDamage(damageAmount, DamageSourceType.Tower);
    }

    public void TakeDamage(int damageAmount, DamageSourceType source)
    {
        // Ignore damage if this enemy already died.
        if (isDead)
        {
            return;
        }

        if (damageAmount <= 0)
        {
            return;
        }

        int remainingDamage = damageAmount;

        // Spells and true damage ignore the shield and hit HP directly.
        // That means freeze DoT (or future spells) can kill a shielded enemy
        // even if shield HP is still full.
        if (source == DamageSourceType.Tower && shieldEnemy != null && shieldEnemy.HasShield)
        {
            remainingDamage = shieldEnemy.ProcessTowerDamage(damageAmount);
            if (remainingDamage <= 0)
            {
                Debug.Log(gameObject.name + " shield absorbed tower damage.");
                if (effects != null)
                {
                    effects.PlayHit();
                }
                return;
            }
        }

        // Reduce health and prevent it from going below zero.
        currentHealth -= remainingDamage;
        currentHealth = Mathf.Max(currentHealth, 0);

        Debug.Log(gameObject.name + " took " + source + " damage. Health: " + currentHealth);

        // Update the enemy health bar.
        UpdateHealthBar();

        // Destroy enemy when health reaches zero.
        if (currentHealth <= 0)
        {
            // Multi-phase bosses get one chance to survive a killing blow, e.g.
            // the Magician turning into its demon form with a brand new bar.
            // The handler is responsible for refilling health if it returns true.
            if (fatalDamageHandler != null && fatalDamageHandler.Invoke())
            {
                UpdateHealthBar();
                return;
            }

            Die();
        }
        else if (effects != null)
        {
            // Play the hit reaction only when the enemy survives the hit.
            effects.PlayHit();
        }
    }

    private void UpdateHealthBar()
    {
        // Stop safely if no health fill image was assigned.
        if (healthFill == null)
        {
            return;
        }

        // Convert health to a fill value between 0 and 1.
        healthFill.fillAmount = (float)currentHealth / maxHealth;
    }

    private Image FindHealthFill()
    {
        Image[] images = GetComponentsInChildren<Image>(true);
        Image fallbackFilledImage = null;

        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image == null || image.type != Image.Type.Filled)
            {
                continue;
            }

            if (image.gameObject.name.ToLowerInvariant().Contains("fill"))
            {
                return image;
            }

            if (fallbackFilledImage == null)
            {
                fallbackFilledImage = image;
            }
        }

        return fallbackFilledImage;
    }

    private void Die()
    {
        // Prevent this enemy from reporting death more than once.
        if (isDead)
        {
            return;
        }

        isDead = true;

        if (AudioManager.Instance != null && deathSound != null)
        {
            AudioManager.Instance.PlaySFX(deathSound);
        }

        RunProgressionManager.RegisterEnemyDefeated(waveGoldReward, GetRewardPopupPosition());

        // Play the death effects/animation. Returns how long the death
        // animation needs before the body should be removed.
        float destroyDelay = 0f;
        if (effects != null)
        {
            destroyDelay = effects.PlayDeath();
        }

        // Notify WaveManager immediately so wave progression is never delayed
        // by the death animation. Skip for non-wave objects like boss weak points.
        if (reportDeathToWaveManager && waveManager != null)
        {
            waveManager.OnEnemyDied();
        }

        Debug.Log(gameObject.name + " defeated.");

        if (freezeOverlayObject != null)
        {
            Destroy(freezeOverlayObject);
        }

        // Make the dying enemy inert so its corpse cannot move or deal damage
        // while the death animation plays out.
        DisableWhileDying();

        // Remove the enemy after the death animation finishes.
        Destroy(gameObject, destroyDelay);
    }

    private void DisableWhileDying()
    {
        // Stop the enemy from colliding, attacking, or moving as it dies.
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }

        if (enemyMovement != null)
        {
            enemyMovement.enabled = false;
        }

        if (enemyAttack != null)
        {
            enemyAttack.enabled = false;
        }

        // Drop any buff visuals immediately; otherwise the rising arrows would
        // keep floating over the corpse for the rest of the buff duration.
        BuffArrowsEffect buffArrows = GetComponentInChildren<BuffArrowsEffect>();
        if (buffArrows != null)
        {
            buffArrows.Hide();
        }
    }
    /// <summary>
    /// Lets a multi-phase boss intercept the killing blow. Return true from the
    /// handler to stay alive (and refill health yourself), false to die normally.
    /// Pass null to clear it.
    /// </summary>
    public void SetFatalDamageHandler(System.Func<bool> handler)
    {
        fatalDamageHandler = handler;
    }

    public void SetMaxHealth(int newMaxHealth)
    {
        maxHealth = Mathf.Max(1, newMaxHealth);
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        UpdateHealthBar();
    }

    public void SetCurrentHealth(int newCurrentHealth)
    {
        currentHealth = Mathf.Clamp(newCurrentHealth, 0, maxHealth);
        UpdateHealthBar();
    }

    public int MaxHealth => maxHealth;

    public int CurrentHealth => currentHealth;

    public bool IsDead => isDead;

    public bool CountsTowardWave => reportDeathToWaveManager;

    public void ScaleForWave(int waveNumber, float healthScalePerWave)
    {
        EnemyCheatType enemyType = GameCheatSettings.GetEnemyType(this);
        if (GameCheatSettings.TryGetEnemyOverride(enemyType, out EnemyCheatStats cheatStats))
        {
            maxHealth = cheatStats.MaxHealth;
            currentHealth = maxHealth;
            UpdateHealthBar();
            return;
        }

        float healthMultiplier = 1f + (waveNumber * healthScalePerWave);
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(baseMaxHealth * healthMultiplier));
        currentHealth = maxHealth;
        UpdateHealthBar();
    }

    public void ResetCheatOverrideForWave(int waveNumber, float healthScalePerWave)
    {
        baseMaxHealth = configuredMaxHealth;
        ScaleForWave(waveNumber, healthScalePerWave);
    }

    public void ApplyFreeze(float duration)
    {
        if (duration <= 0f || isDead)
        {
            return;
        }

        if (enemyMovement != null)
        {
            enemyMovement.ApplyFreeze(duration);
        }

        if (enemyAttack != null)
        {
            enemyAttack.ApplyFreeze(duration);
        }

        ApplyFreezeDamageOverTime(duration);
        ShowFreezeVisual(duration);
    }

    public void ApplyStun(float duration)
    {
        if (duration <= 0f || isDead)
        {
            return;
        }

        if (enemyMovement != null)
        {
            enemyMovement.ApplyFreeze(duration);
        }

        if (enemyAttack != null)
        {
            enemyAttack.ApplyFreeze(duration);
        }
    }

    private void ApplyFreezeDamageOverTime(float duration)
    {
        int damagePerSecond = PermanentUpgradeManager.GetFreezeDamagePerSecond();
        if (damagePerSecond <= 0)
        {
            return;
        }

        freezeDamageEndTime = Mathf.Max(freezeDamageEndTime, Time.time + duration);

        if (freezeDamageCoroutine == null)
        {
            freezeDamageCoroutine = StartCoroutine(FreezeDamageRoutine(damagePerSecond));
        }
    }

    private IEnumerator FreezeDamageRoutine(int damagePerSecond)
    {
        while (!isDead && Time.time < freezeDamageEndTime)
        {
            yield return new WaitForSeconds(1f);

            if (isDead || Time.time > freezeDamageEndTime)
            {
                break;
            }

            // Freeze DoT is a spell — bypasses shield and hits HP directly.
            TakeDamage(damagePerSecond, DamageSourceType.Spell);
        }

        freezeDamageCoroutine = null;
    }

    private int GetConfiguredWaveGoldReward()
    {
        string objectName = transform.root.name.ToLowerInvariant();

        if (objectName.Contains("fast") || objectName.Contains("rush"))
        {
            return 1;
        }

        if (objectName.Contains("support") || objectName.Contains("healer"))
        {
            return 3;
        }

        if (objectName.Contains("shield") || objectName.Contains("slow") || objectName.Contains("tank"))
        {
            return 4;
        }

        if (objectName.Contains("boss"))
        {
            return 15;
        }

        return Mathf.Max(1, waveGoldReward);
    }

    private Vector3 GetRewardPopupPosition()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return transform.position + (Vector3.up * 0.8f);
        }

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].enabled)
            {
                combinedBounds.Encapsulate(renderers[i].bounds);
            }
        }

        return new Vector3(combinedBounds.center.x, combinedBounds.max.y, combinedBounds.center.z);
    }

    private void ShowFreezeVisual(float duration)
    {
        freezeVisualEndTime = Mathf.Max(freezeVisualEndTime, Time.time + duration);

        if (!TryGetVisualBounds(out Bounds visualBounds))
        {
            return;
        }

        if (freezeOverlayObject == null)
        {
            freezeOverlayObject = new GameObject("FreezeOverlay");
            Transform overlayParent = transform.root.parent != null ? transform.root.parent : null;
            freezeOverlayObject.transform.SetParent(overlayParent, true);

            SpriteRenderer overlayRenderer = freezeOverlayObject.AddComponent<SpriteRenderer>();
            overlayRenderer.sprite = GetFreezeOverlaySprite();
            overlayRenderer.color = freezeOverlayColor;
            overlayRenderer.sortingOrder = 100;
        }

        SpriteRenderer spriteRenderer = freezeOverlayObject.GetComponent<SpriteRenderer>();
        spriteRenderer.color = freezeOverlayColor;
        CopySortingFromEnemy(spriteRenderer);

        Vector3 overlayPosition = visualBounds.center + new Vector3(freezeOverlayOffset.x, freezeOverlayOffset.y, 0f);
        Vector3 overlayScale = GetFreezeOverlayScale(spriteRenderer, visualBounds);
        overlayScale += GetExtraOverlayScaleFromWorldSize(spriteRenderer, freezeOverlayExtraSize);

        freezeOverlayObject.transform.position = overlayPosition;
        freezeOverlayObject.transform.localScale = overlayScale;
        freezeOverlayObject.SetActive(true);
    }

    private void HideFreezeVisual()
    {
        if (freezeOverlayObject != null)
        {
            freezeOverlayObject.SetActive(false);
        }
    }

    private bool TryGetVisualBounds(out Bounds combinedBounds)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        combinedBounds = default;
        bool hasBounds = false;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer rendererComponent = renderers[i];
            if (rendererComponent == null || !rendererComponent.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                combinedBounds = rendererComponent.bounds;
                hasBounds = true;
                continue;
            }

            combinedBounds.Encapsulate(rendererComponent.bounds);
        }

        return hasBounds;
    }

    private static Sprite GetFreezeOverlaySprite()
    {
        if (freezeOverlaySprite != null)
        {
            return freezeOverlaySprite;
        }

        freezeOverlaySprite = Resources.Load<Sprite>("FreezeOverlay");
        if (freezeOverlaySprite != null)
        {
            return freezeOverlaySprite;
        }

        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        freezeOverlaySprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return freezeOverlaySprite;
    }

    private Vector3 GetFreezeOverlayScale(SpriteRenderer overlayRenderer, Bounds visualBounds)
    {
        if (overlayRenderer == null || overlayRenderer.sprite == null)
        {
            return new Vector3(
                visualBounds.size.x + freezeOverlayPadding.x,
                visualBounds.size.y + freezeOverlayPadding.y,
                1f);
        }

        Vector2 targetSize = new Vector2(
            visualBounds.size.x + freezeOverlayPadding.x,
            visualBounds.size.y + freezeOverlayPadding.y);

        Vector2 spriteSize = overlayRenderer.sprite.bounds.size;
        float safeWidth = Mathf.Max(0.01f, spriteSize.x);
        float safeHeight = Mathf.Max(0.01f, spriteSize.y);

        return new Vector3(
            targetSize.x / safeWidth,
            targetSize.y / safeHeight,
            1f);
    }

    private Vector3 GetExtraOverlayScaleFromWorldSize(SpriteRenderer overlayRenderer, Vector2 extraWorldSize)
    {
        if (overlayRenderer == null || overlayRenderer.sprite == null)
        {
            return new Vector3(extraWorldSize.x, extraWorldSize.y, 0f);
        }

        Vector2 spriteSize = overlayRenderer.sprite.bounds.size;
        float safeWidth = Mathf.Max(0.01f, spriteSize.x);
        float safeHeight = Mathf.Max(0.01f, spriteSize.y);

        return new Vector3(
            extraWorldSize.x / safeWidth,
            extraWorldSize.y / safeHeight,
            0f);
    }

    private void CopySortingFromEnemy(SpriteRenderer overlayRenderer)
    {
        if (overlayRenderer == null)
        {
            return;
        }

        SpriteRenderer[] sourceRenderers = GetComponentsInChildren<SpriteRenderer>();
        if (sourceRenderers == null || sourceRenderers.Length == 0)
        {
            return;
        }

        SortingGroup sourceSortingGroup = GetComponentInParent<SortingGroup>();
        SpriteRenderer highestRenderer = null;
        int highestSortingOrder = int.MinValue;

        for (int i = 0; i < sourceRenderers.Length; i++)
        {
            SpriteRenderer sourceRenderer = sourceRenderers[i];
            if (sourceRenderer == null)
            {
                continue;
            }

            if (highestRenderer == null || sourceRenderer.sortingOrder > highestSortingOrder)
            {
                highestRenderer = sourceRenderer;
                highestSortingOrder = sourceRenderer.sortingOrder;
            }
        }

        if (highestRenderer == null)
        {
            return;
        }

        overlayRenderer.sortingLayerID = highestRenderer.sortingLayerID;
        int overlaySortingOrder = highestSortingOrder + 20;

        if (sourceSortingGroup != null)
        {
            overlayRenderer.sortingLayerID = sourceSortingGroup.sortingLayerID;
            overlaySortingOrder = Mathf.Max(overlaySortingOrder, sourceSortingGroup.sortingOrder + 20);
        }

        overlayRenderer.sortingOrder = overlaySortingOrder;
    }
}
