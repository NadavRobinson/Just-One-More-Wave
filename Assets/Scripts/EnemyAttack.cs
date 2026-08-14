using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private int damage = 10;

    [Header("Auto Attack (no animation event needed)")]
    [Tooltip("If true, damages the tower on a timer while in range. Use this for enemies whose attack anim has no Animation Event.")]
    [SerializeField] private bool useTimedAttack = true;
    [SerializeField] private float attackInterval = 1.2f;
    [SerializeField] private float firstAttackDelay = 0.35f;

    private CastleHealth currentTargetHealth;
    private int configuredDamage;
    private int baseDamage;
    private bool isFrozen;
    private float freezeEndTime;
    private float nextTimedAttackTime;

    // The castle's trigger collider is far wider than the castle itself, so simply
    // overlapping it is not proof the enemy arrived. Timed attacks wait until the
    // movement script confirms arrival, otherwise enemies damage the castle from
    // across the map while still running.
    private bool hasReachedCastle;

    private void Awake()
    {
        configuredDamage = damage;
        EnemyCheatType enemyType = GameCheatSettings.GetEnemyType(this);
        if (GameCheatSettings.TryGetEnemyOverride(enemyType, out EnemyCheatStats cheatStats))
        {
            damage = cheatStats.Damage;
        }

        baseDamage = damage;
    }

    private void Update()
    {
        if (!useTimedAttack)
        {
            return;
        }

        if (isFrozen && Time.time < freezeEndTime)
        {
            return;
        }

        if (isFrozen && Time.time >= freezeEndTime)
        {
            isFrozen = false;
        }

        if (!hasReachedCastle || currentTargetHealth == null)
        {
            return;
        }

        if (Time.time >= nextTimedAttackTime)
        {
            AttackTarget();
            nextTimedAttackTime = Time.time + Mathf.Max(0.1f, attackInterval);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isFrozen && Time.time >= freezeEndTime)
        {
            isFrozen = false;
        }

        // Ignore objects that are not the castle/wall.
        if (!collision.CompareTag("Wall"))
        {
            return;
        }

        // Find CastleHealth on the wall object or one of its parents.
        currentTargetHealth = collision.GetComponentInParent<CastleHealth>();

        if (currentTargetHealth == null)
        {
            Debug.LogWarning("Wall entered enemy range, but no CastleHealth script was found.");
            return;
        }

        // Small delay so the first hit feels like a wind-up after reaching the wall.
        nextTimedAttackTime = Time.time + Mathf.Max(0f, firstAttackDelay);
        Debug.Log("Wall entered enemy attack range: " + collision.gameObject.name);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        // Ignore objects that are not the castle/wall.
        if (!collision.CompareTag("Wall"))
        {
            return;
        }

        // Check if the object leaving is the same wall/castle target.
        CastleHealth leavingCastleHealth = collision.GetComponentInParent<CastleHealth>();

        if (leavingCastleHealth == currentTargetHealth)
        {
            currentTargetHealth = null;
            hasReachedCastle = false;

            Debug.Log("Wall left enemy attack range: " + collision.gameObject.name);
        }
    }

    public void AttackFromAnimationEvent()
    {
        // Called from skeleton (and similar) animation events at the hit frame.
        // If timed attack is also on, this can double-hit — prefer one or the other per prefab.
        AttackTarget();
    }

    /// <summary>
    /// Called by the movement script once the enemy has actually stopped at the
    /// castle. This is what unlocks timed attacks.
    /// </summary>
    public void SetCastleTarget(CastleHealth castleHealth)
    {
        if (castleHealth != null)
        {
            currentTargetHealth = castleHealth;
        }

        if (!hasReachedCastle)
        {
            hasReachedCastle = true;

            // Wind up rather than hitting on the very frame of arrival.
            nextTimedAttackTime = Time.time + Mathf.Max(0f, firstAttackDelay);
        }
    }

    private void AttackTarget()
    {
        if (isFrozen)
        {
            if (Time.time >= freezeEndTime)
            {
                isFrozen = false;
            }
            else
            {
                return;
            }
        }

        // Stop safely if there is no wall/castle currently inside attack range.
        if (currentTargetHealth == null)
        {
            Debug.Log("Attack hit frame reached, but no castle target is in range.");
            return;
        }

        // Deal damage to the castle/wall.
        currentTargetHealth.TakeDamage(damage);

        Debug.Log("Enemy attacked castle. Damage: " + damage);
    }

    public int Damage
    {
        get => damage;
        set => damage = Mathf.Max(0, value);
    }

    public void ScaleForWave(int waveNumber, float damageScalePerWave)
    {
        EnemyCheatType enemyType = GameCheatSettings.GetEnemyType(this);
        if (GameCheatSettings.TryGetEnemyOverride(enemyType, out EnemyCheatStats cheatStats))
        {
            damage = cheatStats.Damage;
            return;
        }

        float damageMultiplier = 1f + (waveNumber * damageScalePerWave);
        damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * damageMultiplier));
    }

    public void ResetCheatOverrideForWave(int waveNumber, float damageScalePerWave)
    {
        baseDamage = configuredDamage;
        ScaleForWave(waveNumber, damageScalePerWave);
    }

    public void ApplyFreeze(float duration)
    {
        if (duration <= 0f)
        {
            return;
        }

        isFrozen = true;
        freezeEndTime = Mathf.Max(freezeEndTime, Time.time + duration);
    }
}
