using UnityEngine;
using UnityEngine.UI;

public class CastleHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private Image healthFill;


    private int currentHealth;

    private void Awake()
    {
        // Set the enemy health when it is created.
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damageAmount)
    {
        // Reduce health by the received damage.
        currentHealth -= damageAmount;

        Debug.Log(gameObject.name + "castle took damage. Health: " + currentHealth);
        healthFill.fillAmount = (float)currentHealth / maxHealth;
        // Destroy enemy when health reaches zero.
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        // Remove enemy from the scene.
        Destroy(gameObject);
    }
}