using UnityEngine;

public class BowWeapon : Weapon
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fallbackProjectileRange = 12f;

    private bool bomberMode;
    private Sprite bomberProjectileSprite;
    
    // We will read the upgrades from the DefenderAttack script!
    private DefenderAttack defenderStats;
    
    private void Awake()
    {
        defenderStats = GetComponent<DefenderAttack>();
    }

    public override void Shoot(Vector3 fireDirection)
    {
        if (firePoint == null) return;

        // Get the upgraded damage and range, or default to 1 and 5
        int currentDamage = defenderStats != null ? defenderStats.Damage : 1;
        float currentRange = fallbackProjectileRange;

        if (defenderStats != null && defenderStats.AttackRange > 0f)
        {
            currentRange = defenderStats.AttackRange;
        }

        if (bomberMode && bomberProjectileSprite != null)
        {
            GameObject bombObject = new GameObject("Player Bomb", typeof(SpriteRenderer), typeof(BomberProjectile));
            bombObject.transform.position = firePoint.position;
            bombObject.transform.localScale = Vector3.one * 0.075f;

            SpriteRenderer bombRenderer = bombObject.GetComponent<SpriteRenderer>();
            bombRenderer.sprite = bomberProjectileSprite;
            bombRenderer.sortingLayerName = "Defender";
            bombRenderer.sortingOrder = 100;

            bombObject.GetComponent<BomberProjectile>().InitializeDirection(fireDirection, currentDamage, currentRange, 2.2f);
            return;
        }

        if (projectilePrefab == null) return;

        // Create the arrow at the fire point
        GameObject arrowObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
        
        DirectionalProjectile projectile = arrowObj.GetComponent<DirectionalProjectile>();
        if (projectile != null)
        {
            projectile.Initialize(fireDirection, currentDamage, currentRange);
        }
    }

    public void ConfigureBomberMode(bool enabled, Sprite bombSprite)
    {
        bomberMode = enabled;
        bomberProjectileSprite = bombSprite;
    }
}
