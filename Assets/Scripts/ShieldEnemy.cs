using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Slow tank with a separate shield bar.
/// Tower shots: 20% reduced damage, absorbed by shield first.
/// Spells: bypass shield and hit HP directly (can kill while shield remains).
/// When shield breaks: speed boost + optional visual swap.
/// </summary>
[RequireComponent(typeof(EnemyHealth))]
public class ShieldEnemy : MonoBehaviour
{
    [Header("Shield Settings")]
    [SerializeField] private int maxShield = 8;
    [SerializeField] [Range(0f, 1f)] private float towerDamageTakenWhileShielded = 0.8f; // 20% less
    [SerializeField] private bool regenerateShield = false;
    [SerializeField] private float shieldRegenDelay = 6f;
    [SerializeField] private float shieldRegenInterval = 1.5f;
    [SerializeField] private int shieldRegenAmount = 1;

    [Header("Speed After Shield Break")]
    [SerializeField] private float unshieldedSpeedMultiplier = 1.75f;

    [Header("Visuals")]
    [Tooltip("Active while shield is up (armored look).")]
    [SerializeField] private GameObject shieldedVisual;
    [Tooltip("Active after shield breaks (unarmored look).")]
    [SerializeField] private GameObject unshieldedVisual;
    [SerializeField] private GameObject shieldBarRoot;
    [SerializeField] private Image shieldFill;
    [SerializeField] private GameObject healthBarRoot;

    private int currentShield;
    private float nextRegenAllowedTime;
    private float nextRegenTickTime;
    private bool shieldBroken;
    private EnemyHealth enemyHealth;
    private PlayerMovement movement;
    private float baseMoveSpeed = 1f;

    public int CurrentShield => currentShield;
    public int MaxShield => maxShield;
    public bool HasShield => currentShield > 0 && !shieldBroken;
    public float TowerDamageTakenWhileShielded => towerDamageTakenWhileShielded;

    private void Awake()
    {
        enemyHealth = GetComponent<EnemyHealth>();
        movement = GetComponent<PlayerMovement>();
        if (movement == null)
        {
            movement = GetComponentInParent<PlayerMovement>();
        }

        if (movement != null)
        {
            baseMoveSpeed = movement.MoveSpeed;
        }

        currentShield = maxShield;
        shieldBroken = false;
        ApplyVisualState(true);
        UpdateShieldBar();
    }

    private void Update()
    {
        if (enemyHealth != null && enemyHealth.IsDead)
        {
            return;
        }

        if (!regenerateShield || shieldBroken || currentShield >= maxShield)
        {
            return;
        }

        if (Time.time < nextRegenAllowedTime)
        {
            return;
        }

        if (Time.time >= nextRegenTickTime)
        {
            currentShield = Mathf.Min(maxShield, currentShield + shieldRegenAmount);
            nextRegenTickTime = Time.time + shieldRegenInterval;
            UpdateShieldBar();
            ApplyVisualState(true);
        }
    }

    /// <summary>
    /// Applies tower damage reduction and absorbs into shield.
    /// Returns leftover damage that should hit HP (usually 0 while shield holds).
    /// </summary>
    public int ProcessTowerDamage(int damageAmount)
    {
        if (damageAmount <= 0)
        {
            return 0;
        }

        if (!HasShield)
        {
            return damageAmount;
        }

        int reducedDamage = Mathf.Max(1, Mathf.RoundToInt(damageAmount * towerDamageTakenWhileShielded));
        int absorbed = Mathf.Min(currentShield, reducedDamage);
        currentShield -= absorbed;
        nextRegenAllowedTime = Time.time + shieldRegenDelay;
        nextRegenTickTime = nextRegenAllowedTime;
        UpdateShieldBar();

        if (currentShield <= 0)
        {
            BreakShield();
        }

        // The shield fully absorbs any tower hit that lands while it is up.
        // Overkill damage that breaks the shield is discarded rather than
        // spilling onto the red HP bar — the HP bar only starts taking tower
        // damage from the next hit, once the shield is already gone.
        return 0;
    }

    private void BreakShield()
    {
        if (shieldBroken)
        {
            return;
        }

        shieldBroken = true;
        currentShield = 0;
        UpdateShieldBar();
        ApplyVisualState(false);

        if (movement != null)
        {
            baseMoveSpeed = movement.MoveSpeed > 0f ? movement.MoveSpeed : baseMoveSpeed;
            movement.MoveSpeed = baseMoveSpeed * unshieldedSpeedMultiplier;
        }

        Debug.Log(gameObject.name + " shield broken — speed increased.");
    }

    private void ApplyVisualState(bool hasShield)
    {
        if (shieldedVisual != null)
        {
            shieldedVisual.SetActive(hasShield);
        }

        if (unshieldedVisual != null)
        {
            unshieldedVisual.SetActive(!hasShield);
        }

        // The shielded and unshielded visuals each carry their own Animator, so
        // after swapping which one is active PlayerMovement must re-pick the live
        // Animator — otherwise it keeps driving the now-inactive visual and the
        // newly shown one never animates. Mirrors MagicianBoss's form swap.
        if (movement != null)
        {
            movement.RefreshAnimator();
        }

        if (shieldBarRoot != null)
        {
            shieldBarRoot.SetActive(hasShield && maxShield > 0);
        }

        // Health bar can stay visible always; optional hook if you want to swap styles.
        if (healthBarRoot != null)
        {
            healthBarRoot.SetActive(true);
        }
    }

    public void SetMaxShield(int newMaxShield)
    {
        maxShield = Mathf.Max(0, newMaxShield);
        currentShield = Mathf.Min(currentShield, maxShield);
        if (currentShield <= 0 && maxShield > 0 && !shieldBroken)
        {
            // keep broken state if already broken
        }

        UpdateShieldBar();
    }

    private void UpdateShieldBar()
    {
        if (shieldFill == null)
        {
            return;
        }

        shieldFill.fillAmount = maxShield > 0 ? (float)currentShield / maxShield : 0f;
    }
}
