using UnityEngine;

public class PartyDefenderAttack : MonoBehaviour
{
    private DefenderType defenderType;
    private GameObject projectilePrefab;
    private Sprite bomberProjectileSprite;
    private int damage;
    private float attackDelay;
    private float attackRange;
    private float nextAttackTime;

    public void Configure(DefenderType type, GameObject projectile, Sprite bombSprite, int configuredDamage, float configuredDelay, float configuredRange)
    {
        defenderType = type;
        projectilePrefab = projectile;
        bomberProjectileSprite = bombSprite;
        damage = Mathf.Max(1, configuredDamage);
        attackDelay = Mathf.Max(0.1f, configuredDelay);
        attackRange = Mathf.Max(0.5f, configuredRange);
        nextAttackTime = Time.time + Random.Range(0.05f, attackDelay);
    }

    private void Update()
    {
        if (Time.time < nextAttackTime || Time.timeScale == 0f)
        {
            return;
        }

        EnemyHealth target = FindNearestEnemy();
        if (target == null)
        {
            nextAttackTime = Time.time + 0.15f;
            return;
        }

        if (defenderType == DefenderType.Bomber)
        {
            ThrowBomb(target);
        }
        else if (projectilePrefab == null)
        {
            target.TakeDamage(damage);
        }
        else
        {
            FireProjectile(target);
        }

        nextAttackTime = Time.time + attackDelay;
    }

    private void ThrowBomb(EnemyHealth target)
    {
        if (bomberProjectileSprite == null)
        {
            target.TakeDamage(damage);
            return;
        }

        GameObject bomb = new GameObject("Bomber Projectile", typeof(SpriteRenderer), typeof(BomberProjectile));
        bomb.transform.position = transform.position + (Vector3.up * 0.35f);
        bomb.transform.localScale = Vector3.one * 0.075f;

        SpriteRenderer renderer = bomb.GetComponent<SpriteRenderer>();
        renderer.sprite = bomberProjectileSprite;
        renderer.sortingLayerName = "Defender";
        renderer.sortingOrder = 100;

        bomb.GetComponent<BomberProjectile>().Initialize(target, damage, 2.2f);
    }

    private EnemyHealth FindNearestEnemy()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        EnemyHealth nearest = null;
        float nearestLaneDistance = attackRange;

        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null || enemies[i].IsDead)
            {
                continue;
            }

            // Party defenders stand on castle towers at very different heights.
            // Their visual Y position should not consume their lane-facing attack range.
            float laneDistance = Mathf.Abs(enemies[i].transform.position.x - transform.position.x);
            if (laneDistance <= nearestLaneDistance)
            {
                nearest = enemies[i];
                nearestLaneDistance = laneDistance;
            }
        }

        return nearest;
    }

    private void FireProjectile(EnemyHealth target)
    {
        GameObject projectile = Instantiate(projectilePrefab, transform.position + (Vector3.up * 0.35f), Quaternion.identity);
        ArrowProjectile arrow = projectile.GetComponent<ArrowProjectile>();
        if (arrow == null)
        {
            Destroy(projectile);
            target.TakeDamage(damage);
            return;
        }

        if (defenderType == DefenderType.Wizard)
        {
            SpriteRenderer spriteRenderer = projectile.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(0.72f, 0.35f, 1f, 1f);
            }
        }

        arrow.Initialize(target, damage);
    }
}
