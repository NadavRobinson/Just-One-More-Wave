using UnityEngine;

public class DirectionalProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private float moveSpeed = 15f;
    [SerializeField] private float maxLifetime = 5f;
    [SerializeField] private float rotationOffset = 180f;

    private Vector3 travelDirection;
    private int damage;
    private float maxDistance;
    private Vector3 startPosition;
    private bool isInitialized;

    public void Initialize(Vector3 direction, int projectileDamage, float maxRange = 100f)
    {
        isInitialized = true;
        travelDirection = direction.normalized;
        damage = projectileDamage;
        maxDistance = maxRange;
        startPosition = transform.position;

        // Rotate the projectile to face the direction it's traveling
        float angle = Mathf.Atan2(travelDirection.y, travelDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + rotationOffset);

        // Safety: Destroy this projectile after maxLifetime seconds so it doesn't fly forever
        Destroy(gameObject, maxLifetime);
    }

    private void Update()
    {
        if (!isInitialized)
        {
            return;
        }

        // Move the projectile forward every frame
        transform.position += travelDirection * moveSpeed * Time.deltaTime;

        // Destroy the arrow if it flies past the defender's max range
        if (Vector3.Distance(startPosition, transform.position) >= maxDistance)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isInitialized)
        {
            return;
        }

        if (collision.CompareTag("Enemy"))
        {
            EnemyHealth enemyHealth = collision.GetComponentInParent<EnemyHealth>();
            
            if (enemyHealth != null && !enemyHealth.IsDead)
            {
                enemyHealth.TakeDamage(damage, DamageSourceType.Tower);
                Destroy(gameObject);
            }
        }
    }
}
