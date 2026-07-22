using System.Collections.Generic;
using UnityEngine;

public class BomberProjectile : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float hitDistance = 0.18f;
    [SerializeField] private float spinSpeed = 240f;

    private EnemyHealth target;
    private int damage;
    private float explosionRadius;
    private Vector3 travelDirection;
    private float remainingDistance;
    private bool directionalMode;

    public void Initialize(EnemyHealth targetEnemy, int configuredDamage, float configuredRadius)
    {
        target = targetEnemy;
        damage = Mathf.Max(1, configuredDamage);
        explosionRadius = Mathf.Max(0.5f, configuredRadius);
    }

    public void InitializeDirection(Vector3 direction, int configuredDamage, float range, float configuredRadius)
    {
        travelDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.left;
        damage = Mathf.Max(1, configuredDamage);
        remainingDistance = Mathf.Max(0.5f, range);
        explosionRadius = Mathf.Max(0.5f, configuredRadius);
        directionalMode = true;
    }

    private void Update()
    {
        if (directionalMode)
        {
            float distanceThisFrame = moveSpeed * Time.deltaTime;
            transform.position += travelDirection * distanceThisFrame;
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
            remainingDistance -= distanceThisFrame;

            if (remainingDistance <= 0f || HasEnemyAtCurrentPosition())
            {
                Explode();
            }

            return;
        }

        if (target == null || target.IsDead)
        {
            Explode();
            return;
        }

        Vector3 targetPosition = target.transform.position + (Vector3.up * 0.35f);
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        if ((targetPosition - transform.position).sqrMagnitude <= hitDistance * hitDistance)
        {
            Explode();
        }
    }

    private bool HasEnemyAtCurrentPosition()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, hitDistance);
        for (int i = 0; i < hits.Length; i++)
        {
            EnemyHealth enemy = hits[i].GetComponentInParent<EnemyHealth>();
            if (enemy != null && !enemy.IsDead)
            {
                return true;
            }
        }

        return false;
    }

    private void Explode()
    {
        AttackImpactVisual.CreateExplosion(transform.position, explosionRadius);

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
        HashSet<EnemyHealth> damagedEnemies = new HashSet<EnemyHealth>();

        for (int i = 0; i < hits.Length; i++)
        {
            EnemyHealth enemy = hits[i].GetComponentInParent<EnemyHealth>();
            if (enemy != null && !enemy.IsDead && damagedEnemies.Add(enemy))
            {
                enemy.TakeDamage(damage);
            }
        }

        Destroy(gameObject);
    }
}
