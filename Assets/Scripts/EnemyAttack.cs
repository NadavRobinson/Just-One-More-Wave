using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private int damage = 10;

    private CastleHealth currentTargetHealth;
    private int configuredDamage;
    private int baseDamage;
    private bool isFrozen;
    private float freezeEndTime;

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

            Debug.Log("Wall left enemy attack range: " + collision.gameObject.name);
        }
    }

    public void AttackFromAnimationEvent()
    {
        // This method is called only when the attack animation reaches the hit frame.
        AttackTarget();
    }

    public void SetCastleTarget(CastleHealth castleHealth)
    {
        if (castleHealth != null)
        {
            currentTargetHealth = castleHealth;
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
            Debug.Log("Attack animation hit frame reached, but no castle target is in range.");
            return;
        }

        // Deal damage to the castle/wall.
        currentTargetHealth.TakeDamage(damage);

        Debug.Log("Enemy attacked castle from animation event.");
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
