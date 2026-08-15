using UnityEngine;

public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private Weapon equippedWeapon;
    [SerializeField] private float fireRate = 0.5f;
    
    private float nextFireTime = 0f;
    private DefenderAttack defenderStats;

    private void Awake()
    {
        defenderStats = GetComponent<DefenderAttack>();
    }

    private void Update()
    {
        // Don't shoot if the game is paused
        if (Time.timeScale == 0f) return;

        // Get the current attack delay (or default to fireRate)
        float currentFireRate = defenderStats != null ? defenderStats.AttackDelay : fireRate;

        // Shoot when Left Mouse Button (0) is clicked
        if (Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + currentFireRate;
            FireWeapon();
        }
    }

    private void FireWeapon()
    {
        if (equippedWeapon == null) return;

        // Find exactly where the mouse (crosshair) is in the world.
        Vector3 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePosition.z = 0f;

        // Tell the equipped weapon to shoot toward the crosshair. The weapon
        // computes the aim direction from its own fire point so the shot lands
        // on the crosshair regardless of where the muzzle sits.
        equippedWeapon.Shoot(mousePosition);
    }
}
