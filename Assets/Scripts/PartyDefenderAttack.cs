using UnityEngine;

public class PartyDefenderAttack : MonoBehaviour
{
    private DefenderType defenderType;
    private GameObject projectilePrefab;
    private Sprite bomberProjectileSprite;
    private Sprite primaryAttackSprite;
    private Sprite alternateAttackSprite;
    private int damage;
    private float attackDelay;
    private float attackRange;
    private float nextAttackTime;
    private Transform presentationFirePoint;

    public DefenderType DefenderType => defenderType;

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

    public float AttackRange
    {
        get => attackRange;
        set => attackRange = Mathf.Max(0.1f, value);
    }

    public void Configure(
        DefenderType type,
        GameObject projectile,
        Sprite bombSprite,
        Sprite primarySprite,
        Sprite alternateSprite,
        int configuredDamage,
        float configuredDelay,
        float configuredRange,
        Transform visualFirePoint)
    {
        defenderType = type;
        projectilePrefab = projectile;
        bomberProjectileSprite = bombSprite;
        primaryAttackSprite = primarySprite;
        alternateAttackSprite = alternateSprite;
        damage = Mathf.Max(1, configuredDamage);
        attackDelay = Mathf.Max(0.1f, configuredDelay);
        attackRange = Mathf.Max(0.5f, configuredRange);
        presentationFirePoint = visualFirePoint;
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
        else if (defenderType == DefenderType.Archer)
        {
            FireArrow(target);
        }
        else
        {
            FireUniqueProjectile(target);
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
        bomb.transform.position = GetProjectileOrigin();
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

    private void FireUniqueProjectile(EnemyHealth target)
    {
        bool useAlternate = DefenderProjectile.RollAlternateAttack(defenderType) && alternateAttackSprite != null;
        Sprite projectileSprite = useAlternate ? alternateAttackSprite : primaryAttackSprite;
        if (projectileSprite == null)
        {
            Debug.LogWarning(defenderType + " attack sprite is missing. Falling back to the shared arrow.");
            FireArrow(target);
            return;
        }

        DefenderProjectile projectile = DefenderProjectile.Create(
            defenderType + (useAlternate ? " Alternate Projectile" : " Projectile"),
            GetProjectileOrigin(),
            defenderType,
            projectileSprite,
            useAlternate);
        projectile.InitializeTarget(target, damage);
    }

    private void FireArrow(EnemyHealth target)
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning(defenderType + " has no visible projectile configured.");
            return;
        }

        GameObject projectile = Instantiate(projectilePrefab, GetProjectileOrigin(), Quaternion.identity);
        ArrowProjectile arrow = projectile.GetComponent<ArrowProjectile>();
        if (arrow == null)
        {
            Destroy(projectile);
            target.TakeDamage(damage);
            return;
        }

        arrow.Initialize(target, damage);
    }

    private Vector3 GetProjectileOrigin()
    {
        return presentationFirePoint != null
            ? presentationFirePoint.position
            : transform.position + (Vector3.up * 0.35f);
    }
}
