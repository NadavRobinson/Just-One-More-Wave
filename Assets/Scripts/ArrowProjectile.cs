using UnityEngine;

public class ArrowProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float hitDistance = 0.2f;
    [SerializeField] private float rotationOffset = 180f;
    [SerializeField] private float fallbackTargetHeightOffset = 0.6f;
    [SerializeField] [Range(0f, 1f)] private float targetBodyHeightRatio = 0.65f;
    [SerializeField] private float tipInset = 0.05f;

    private EnemyHealth target;
    private int damage;
    private Collider2D targetCollider;
    private Renderer[] targetRenderers;
    private SpriteRenderer projectileSpriteRenderer;
    private bool isInitialized;

    private void Awake()
    {
        projectileSpriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Initialize(EnemyHealth targetEnemy, int projectileDamage)
    {
        isInitialized = true;
        target = targetEnemy;
        damage = Mathf.Max(1, projectileDamage);
        targetCollider = targetEnemy != null ? targetEnemy.GetComponentInChildren<Collider2D>() : null;
        targetRenderers = targetEnemy != null ? targetEnemy.GetComponentsInChildren<Renderer>() : null;
    }

    private void Update()
    {
        if (!isInitialized)
        {
            return;
        }

        if (target == null || target.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 targetPosition = GetTargetPoint();
        Vector3 direction = targetPosition - transform.position;
        float distanceThisFrame = moveSpeed * Time.deltaTime;
        float hitThreshold = hitDistance + distanceThisFrame;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            HitTarget();
            return;
        }

        Vector3 travelDirection = direction.normalized;
        Vector3 tipPosition = GetTipPosition(travelDirection);

        if ((targetPosition - tipPosition).sqrMagnitude <= hitThreshold * hitThreshold)
        {
            HitTarget();
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, targetPosition, distanceThisFrame);

        if (direction.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle + rotationOffset);
        }
    }

    private void HitTarget()
    {
        if (target != null && !target.IsDead)
        {
            target.TakeDamage(damage, DamageSourceType.Tower);
        }

        Destroy(gameObject);
    }

    private Vector3 GetTargetPoint()
    {
        if (TryGetVisualBounds(out Bounds visualBounds))
        {
            Vector3 targetPoint = visualBounds.center;
            targetPoint.y = visualBounds.min.y + (visualBounds.size.y * targetBodyHeightRatio);
            return targetPoint;
        }

        if (targetCollider != null)
        {
            return targetCollider.bounds.center;
        }

        return target.transform.position + (Vector3.up * fallbackTargetHeightOffset);
    }

    private Vector3 GetTipPosition(Vector3 travelDirection)
    {
        return transform.position + (travelDirection * GetTipOffsetDistance());
    }

    private float GetTipOffsetDistance()
    {
        if (projectileSpriteRenderer == null || projectileSpriteRenderer.sprite == null)
        {
            return 0f;
        }

        float halfLength = projectileSpriteRenderer.sprite.bounds.extents.x * Mathf.Abs(transform.lossyScale.x);
        return Mathf.Max(0f, halfLength - tipInset);
    }

    private bool TryGetVisualBounds(out Bounds combinedBounds)
    {
        combinedBounds = default;

        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            return false;
        }

        bool hasBounds = false;

        foreach (Renderer rendererComponent in targetRenderers)
        {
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
}
