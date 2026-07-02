using UnityEngine;
using UnityEngine.UI;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 3;

    [Header("UI Health Bar")]
    [SerializeField] private Image healthFill;

    private int currentHealth;
    private bool isDead;
    private WaveManager waveManager;
    private int baseMaxHealth;

    private void Awake()
    {
        if (GameCheatSettings.HasEnemyMaxHealthOverride)
        {
            maxHealth = Mathf.Max(1, GameCheatSettings.EnemyMaxHealthOverride);
        }

        baseMaxHealth = maxHealth;

        // Set the enemy health when it is created.
        currentHealth = maxHealth;
        Debug.Log("max health increased. New max health: " + maxHealth);

        // Find the active WaveManager in the scene.
        waveManager = FindAnyObjectByType<WaveManager>();

        // Make sure the health bar starts full.
        UpdateHealthBar();
    }

    public void TakeDamage(int damageAmount)
    {
        // Ignore damage if this enemy already died.
        if (isDead)
        {
            return;
        }

        // Reduce health and prevent it from going below zero.
        currentHealth -= damageAmount;
        currentHealth = Mathf.Max(currentHealth, 0);

        Debug.Log(gameObject.name + " took damage. Health: " + currentHealth);

        // Update the enemy health bar.
        UpdateHealthBar();

        // Destroy enemy when health reaches zero.
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void UpdateHealthBar()
    {
        // Stop safely if no health fill image was assigned.
        if (healthFill == null)
        {
            return;
        }

        // Convert health to a fill value between 0 and 1.
        healthFill.fillAmount = (float)currentHealth / maxHealth;
    }

    private void Die()
    {
        // Prevent this enemy from reporting death more than once.
        if (isDead)
        {
            return;
        }

        isDead = true;

        // Notify WaveManager that one enemy died.
        if (waveManager != null)
        {
            waveManager.OnEnemyDied();
        }

        Debug.Log(gameObject.name + " defeated.");

        // Remove enemy from the scene.
        Destroy(gameObject);
    }
    public void SetMaxHealth(int newMaxHealth)
    {
        maxHealth = Mathf.Max(1, newMaxHealth);
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        UpdateHealthBar();
    }

    public void SetCurrentHealth(int newCurrentHealth)
    {
        currentHealth = Mathf.Clamp(newCurrentHealth, 0, maxHealth);
        UpdateHealthBar();
    }

    public int MaxHealth => maxHealth;

    public int CurrentHealth => currentHealth;

    public void ScaleForWave(int waveNumber, float healthScalePerWave)
    {
        float healthMultiplier = 1f + (waveNumber * healthScalePerWave);
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(baseMaxHealth * healthMultiplier));
        currentHealth = maxHealth;
        UpdateHealthBar();
    }
}
