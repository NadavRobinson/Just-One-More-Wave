using UnityEngine;

public class BowWeapon : Weapon
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fallbackProjectileRange = 12f;

    private bool bomberMode;
    private Sprite bomberProjectileSprite;
    private DefenderType defenderType = DefenderType.Archer;
    private Sprite primaryAttackSprite;
    private Sprite alternateAttackSprite;
    
    // We will read the upgrades from the DefenderAttack script!
    private DefenderAttack defenderStats;

    public DefenderType DefenderType => defenderType;
    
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

        if (defenderType != DefenderType.Archer)
        {
            FireUniqueProjectile(fireDirection, currentDamage, currentRange);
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

    public void ConfigureDefenderMode(
        DefenderType configuredType,
        Sprite bombSprite,
        Sprite primarySprite,
        Sprite alternateSprite)
    {
        defenderType = configuredType;
        bomberMode = configuredType == DefenderType.Bomber;
        bomberProjectileSprite = bombSprite;
        primaryAttackSprite = primarySprite;
        alternateAttackSprite = alternateSprite;
    }

    private void FireUniqueProjectile(Vector3 direction, int currentDamage, float currentRange)
    {
        bool useAlternate = DefenderProjectile.RollAlternateAttack(defenderType) && alternateAttackSprite != null;
        Sprite projectileSprite = useAlternate ? alternateAttackSprite : primaryAttackSprite;
        if (projectileSprite == null)
        {
            Debug.LogWarning(defenderType + " attack sprite is missing.");
            return;
        }

        DefenderProjectile projectile = DefenderProjectile.Create(
            "Player " + defenderType + (useAlternate ? " Alternate Projectile" : " Projectile"),
            firePoint.position,
            defenderType,
            projectileSprite,
            useAlternate);
        projectile.InitializeDirection(direction, currentDamage, currentRange);
    }

}
