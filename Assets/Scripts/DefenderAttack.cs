using System.Collections.Generic;
using UnityEngine;

public class DefenderAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float attackDelay = 1f;

    [Header("Range Settings")]
    [SerializeField] private CircleCollider2D attackRangeCollider;

    [Header("Projectile Settings")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private Transform firePoint;

    [Header("Audio")]
    [Tooltip("Optional sound played through the AudioManager when an arrow is fired.")]
    [SerializeField] private AudioClip fireSound;

    // Stores all enemies currently inside the defender attack range.
    private readonly List<EnemyHealth> enemiesInRange = new List<EnemyHealth>();

    private float attackTimer;

    private void Awake()
    {
        // If no collider was assigned manually, try to use the CircleCollider2D on this object.
        if (attackRangeCollider == null)
        {
            attackRangeCollider = GetComponent<CircleCollider2D>();
        }

        if (firePoint == null)
        {
            firePoint = transform;
        }

        damage += PermanentUpgradeManager.GetArcherDamageBonus();

        if (attackRangeCollider != null)
        {
            attackRangeCollider.radius += PermanentUpgradeManager.GetArcherRangeBonus();
        }
    }

    private void Update()
    {
        // Remove destroyed enemies or missing references from the list.
        RemoveInvalidEnemies();

        // Stop if there are no enemies inside the attack range.
        if (enemiesInRange.Count == 0)
        {
            return;
        }

        // Count down the attack cooldown.
        attackTimer -= Time.deltaTime;

        // Attack only when the cooldown reaches zero.
        if (attackTimer <= 0f)
        {
            AttackFirstEnemyInRange();

            // Reset the attack cooldown.
            attackTimer = attackDelay;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryAddEnemy(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        TryAddEnemy(collision);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        // Ignore anything that is not tagged as Enemy.
        if (!collision.CompareTag("Enemy"))
        {
            return;
        }

        // Get the EnemyHealth component from the enemy or its parent.
        EnemyHealth enemyHealth = collision.GetComponentInParent<EnemyHealth>();

        // Remove the enemy from the list when it leaves the range.
        if (enemyHealth != null && enemiesInRange.Contains(enemyHealth))
        {
            enemiesInRange.Remove(enemyHealth);

            Debug.Log("Enemy removed from defender range: " + enemyHealth.name);
        }
    }

    private void AttackFirstEnemyInRange()
    {
        // Get the first enemy currently inside the range.
        EnemyHealth target = enemiesInRange[0];

        // Safety check in case the enemy was destroyed.
        if (target == null)
        {
            return;
        }

        if (!TryFireArrowAtTarget(target))
        {
            // Fall back to direct damage if the arrow setup is missing.
            target.TakeDamage(damage, DamageSourceType.Tower);
        }

        Debug.Log("Defender attacked enemy: " + target.name);
    }

    private void RemoveInvalidEnemies()
    {
        // Remove enemies that were destroyed or are already in their death state.
        enemiesInRange.RemoveAll(enemy => enemy == null || enemy.IsDead);
    }

    private void TryAddEnemy(Collider2D collision)
    {
        // Try to find EnemyHealth on the collider object or its parent.
        EnemyHealth enemyHealth = collision.GetComponentInParent<EnemyHealth>();

        // Stop if this collider does not belong to an enemy.
        if (enemyHealth == null)
        {
            return;
        }

        if (enemyHealth.IsDead)
        {
            return;
        }

        // Avoid adding the same enemy more than once.
        if (!enemiesInRange.Contains(enemyHealth))
        {
            enemiesInRange.Add(enemyHealth);

            // Debug.Log("Enemy added to defender range: " + enemyHealth.name);
        }
    }

    public void IncreaseDamage(float amount)
    {
        // Convert upgrade amount to a whole number because damage is currently an int.
        int damageIncrease = Mathf.RoundToInt(amount);

        // Increase defender damage.
        damage += damageIncrease;

        Debug.Log("Defender damage increased by " + damageIncrease + ". New damage: " + damage);
    }

    public void IncreaseRange(float amount)
    {
        // Stop safely if the attack range collider is missing.
        if (attackRangeCollider == null)
        {
            Debug.LogWarning("DefenderAttack is missing AttackRangeCollider reference.");
            return;
        }

        // Increase attack range by increasing the trigger radius.
        attackRangeCollider.radius += amount;

        Debug.Log("Defender range increased by " + amount + ". New range: " + attackRangeCollider.radius);
    }

    public void ReduceAttackDelay(float amount)
    {
        attackDelay = Mathf.Max(0.1f, attackDelay - amount);

        Debug.Log("Defender attack delay reduced by " + amount + ". New delay: " + attackDelay);
    }

    public int Damage
    {
        get => damage;
        set => damage = Mathf.Max(1, value);
    }

    public float AttackDelay
    {
        get => attackDelay;
        set => attackDelay = Mathf.Max(0.05f, value);
    }

    /// <summary>
    /// The trigger that defines this defender's firing range.
    /// Used by ChargeBoss to spawn its crystal somewhere the player can actually shoot it.
    /// </summary>
    public Collider2D AttackRangeCollider => attackRangeCollider;

    public float AttackRange
    {
        get => attackRangeCollider != null ? attackRangeCollider.radius : 0f;
        set
        {
            if (attackRangeCollider == null)
            {
                Debug.LogWarning("DefenderAttack is missing AttackRangeCollider reference.");
                return;
            }

            attackRangeCollider.radius = Mathf.Max(0.1f, value);
        }
    }

    private bool TryFireArrowAtTarget(EnemyHealth target)
    {
        if (arrowPrefab == null || firePoint == null || target == null)
        {
            return false;
        }

        GameObject arrowInstance = Instantiate(arrowPrefab, firePoint.position, Quaternion.identity);
        ArrowProjectile arrowProjectile = arrowInstance.GetComponent<ArrowProjectile>();

        if (arrowProjectile == null)
        {
            Debug.LogWarning("Arrow prefab is missing ArrowProjectile.");
            Destroy(arrowInstance);
            return false;
        }

        arrowProjectile.Initialize(target, damage);

        if (AudioManager.Instance != null && fireSound != null)
        {
            AudioManager.Instance.PlaySFX(fireSound);
        }

        return true;
    }
}
