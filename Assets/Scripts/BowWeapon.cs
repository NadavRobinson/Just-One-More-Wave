using UnityEngine;

public class BowWeapon : Weapon
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fallbackProjectileRange = 12f;
    
    // We will read the upgrades from the DefenderAttack script!
    private DefenderAttack defenderStats;
    
    private void Awake()
    {
        defenderStats = GetComponent<DefenderAttack>();
    }

    public override void Shoot(Vector3 fireDirection)
    {
        if (projectilePrefab == null || firePoint == null) return;

        // Get the upgraded damage and range, or default to 1 and 5
        int currentDamage = defenderStats != null ? defenderStats.Damage : 1;
        float currentRange = fallbackProjectileRange;

        if (defenderStats != null && defenderStats.AttackRange > 0f)
        {
            currentRange = defenderStats.AttackRange;
        }

        // Create the arrow at the fire point
        GameObject arrowObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
        
        DirectionalProjectile projectile = arrowObj.GetComponent<DirectionalProjectile>();
        if (projectile != null)
        {
            projectile.Initialize(fireDirection, currentDamage, currentRange);
        }
    }
}
