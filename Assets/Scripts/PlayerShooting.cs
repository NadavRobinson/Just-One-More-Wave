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

        // 1. Find exactly where the mouse is in the world
        Vector3 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePosition.z = 0f;

        // 2. Find exactly where we are
        Vector3 myPosition = transform.position;
        myPosition.z = 0f;

        // 3. Calculate the direction from us to the mouse
        Vector3 aimDirection = (mousePosition - myPosition).normalized;

        // 4. Tell the equipped weapon to shoot in that direction!
        equippedWeapon.Shoot(aimDirection);
    }
}
