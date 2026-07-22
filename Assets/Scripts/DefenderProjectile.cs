using UnityEngine;

public class DefenderProjectile : MonoBehaviour
{
    private const float HitDistance = 0.28f;
    public const float WizardFishChance = 0.01f;
    public const float WarriorShieldChance = 0.2f;

    private DefenderType defenderType;
    private EnemyHealth target;
    private Vector3 travelDirection;
    private Vector3 startPosition;
    private int damage;
    private float maxDistance;
    private float moveSpeed;
    private float spinSpeed;
    private bool directionalMode;
    private bool alternateVisual;
    private bool initialized;

    public static DefenderProjectile Create(
        string objectName,
        Vector3 position,
        DefenderType type,
        Sprite sprite,
        bool useAlternateVisual)
    {
        GameObject projectileObject = new GameObject(objectName, typeof(SpriteRenderer), typeof(DefenderProjectile));
        projectileObject.transform.position = position;

        SpriteRenderer renderer = projectileObject.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Defender";
        renderer.sortingOrder = 110;

        DefenderProjectile projectile = projectileObject.GetComponent<DefenderProjectile>();
        projectile.defenderType = type;
        projectile.alternateVisual = useAlternateVisual;
        projectile.ConfigureAppearance(renderer);
        return projectile;
    }

    public static bool RollAlternateAttack(DefenderType type)
    {
        switch (type)
        {
            case DefenderType.Wizard:
                return Random.value < WizardFishChance;
            case DefenderType.Warrior:
                return Random.value < WarriorShieldChance;
            default:
                return false;
        }
    }

    public void InitializeTarget(EnemyHealth targetEnemy, int configuredDamage)
    {
        target = targetEnemy;
        damage = Mathf.Max(1, configuredDamage);
        directionalMode = false;
        initialized = true;
        startPosition = transform.position;
    }

    public void InitializeDirection(Vector3 direction, int configuredDamage, float range)
    {
        travelDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.left;
        damage = Mathf.Max(1, configuredDamage);
        maxDistance = Mathf.Max(0.5f, range);
        directionalMode = true;
        initialized = true;
        startPosition = transform.position;
        FaceDirection(travelDirection);
    }

    private void ConfigureAppearance(SpriteRenderer renderer)
    {
        switch (defenderType)
        {
            case DefenderType.Soldier:
                moveSpeed = 12f;
                spinSpeed = 420f;
                transform.localScale = Vector3.one * 0.52f;
                break;
            case DefenderType.Warrior:
                moveSpeed = 10f;
                spinSpeed = alternateVisual ? 760f : 560f;
                transform.localScale = Vector3.one * (alternateVisual ? 1.25f : 1.4f);
                break;
            case DefenderType.Wizard:
                moveSpeed = alternateVisual ? 11f : 8.5f;
                spinSpeed = alternateVisual ? 520f : 160f;
                transform.localScale = Vector3.one * (alternateVisual ? 0.58f : 0.34f);
                if (!alternateVisual)
                {
                    renderer.color = new Color(0.72f, 0.25f, 1f, 1f);
                    CreateWizardGlow();
                }
                break;
            default:
                moveSpeed = 12f;
                spinSpeed = 360f;
                break;
        }
    }

    private void CreateWizardGlow()
    {
        GameObject glowObject = new GameObject("Purple Orb Glow", typeof(SpriteRenderer));
        glowObject.transform.SetParent(transform, false);
        glowObject.transform.localPosition = Vector3.zero;
        glowObject.transform.localScale = Vector3.one * 4.2f;

        SpriteRenderer glow = glowObject.GetComponent<SpriteRenderer>();
        glow.sprite = AttackImpactVisual.GetCircleSprite();
        glow.color = new Color(0.62f, 0.08f, 1f, 0.38f);
        glow.sortingLayerName = "Defender";
        glow.sortingOrder = 109;
    }

    private void Update()
    {
        if (!initialized)
        {
            return;
        }

        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        if (directionalMode)
        {
            UpdateDirectional();
        }
        else
        {
            UpdateTargeted();
        }
    }

    private void UpdateDirectional()
    {
        float distanceThisFrame = moveSpeed * Time.deltaTime;
        transform.position += travelDirection * distanceThisFrame;

        EnemyHealth enemy = FindEnemyAtPosition(HitDistance + distanceThisFrame);
        if (enemy != null)
        {
            Hit(enemy);
            return;
        }

        if (Vector3.Distance(startPosition, transform.position) >= maxDistance)
        {
            Destroy(gameObject);
        }
    }

    private void UpdateTargeted()
    {
        if (target == null || target.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 targetPosition = target.transform.position + (Vector3.up * 0.45f);
        Vector3 direction = targetPosition - transform.position;
        float distanceThisFrame = moveSpeed * Time.deltaTime;
        if (direction.sqrMagnitude <= Mathf.Pow(HitDistance + distanceThisFrame, 2f))
        {
            Hit(target);
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, targetPosition, distanceThisFrame);
        if (defenderType == DefenderType.Wizard && !alternateVisual)
        {
            FaceDirection(direction);
        }
    }

    private EnemyHealth FindEnemyAtPosition(float radius)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);
        for (int i = 0; i < hits.Length; i++)
        {
            EnemyHealth enemy = hits[i].GetComponentInParent<EnemyHealth>();
            if (enemy != null && !enemy.IsDead)
            {
                return enemy;
            }
        }

        return null;
    }

    private void Hit(EnemyHealth enemy)
    {
        if (enemy != null && !enemy.IsDead)
        {
            enemy.TakeDamage(damage);
        }

        Color impactColor = GetImpactColor();
        float impactSize = defenderType == DefenderType.Warrior ? 0.85f : 0.62f;
        AttackImpactVisual.CreateImpact(transform.position, impactColor, impactSize);
        Destroy(gameObject);
    }

    private Color GetImpactColor()
    {
        switch (defenderType)
        {
            case DefenderType.Soldier:
                return new Color(1f, 0.9f, 0.35f, 1f);
            case DefenderType.Warrior:
                return new Color(0.78f, 0.85f, 0.95f, 1f);
            case DefenderType.Wizard:
                return alternateVisual
                    ? new Color(0.25f, 0.8f, 1f, 1f)
                    : new Color(0.72f, 0.2f, 1f, 1f);
            default:
                return Color.white;
        }
    }

    private void FaceDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
