using UnityEngine;
using UnityEngine.UI;

public class CastleHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private Image healthFill;

    [Header("Audio")]
    [Tooltip("Optional sound played through the AudioManager when the castle is hit.")]
    [SerializeField] private AudioClip hitSound;

    private int currentHealth;

    private void Awake()
    {
        if (healthFill == null)
        {
            healthFill = FindHealthFill();
        }

        maxHealth += PermanentUpgradeManager.GetCastleStartHealthBonus();

        // Set castle health when the game starts.
        currentHealth = maxHealth;

        // Make sure the health bar starts full.
        UpdateHealthBar();
    }

    public void TakeDamage(int damageAmount)
    {
        if (GameCheatSettings.IsCastleInvincible)
        {
            return;
        }

        if (AudioManager.Instance != null && hitSound != null)
        {
            AudioManager.Instance.PlaySFX(hitSound);
        }

        // Reduce health by the received damage.
        currentHealth -= damageAmount;

        // Prevent health from going below zero.
        currentHealth = Mathf.Max(currentHealth, 0);

        Debug.Log(gameObject.name + " castle took damage. Health: " + currentHealth + "/" + maxHealth);

        // Update the health bar after taking damage.
        UpdateHealthBar();

        // Trigger castle death when health reaches zero.
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void IncreaseMaxHealth(float amount)
    {
        // Convert upgrade amount to a whole number because health is currently an int.
        int healthIncrease = Mathf.RoundToInt(amount);

        // Increase both max health and current health.
        maxHealth += healthIncrease;
        currentHealth += healthIncrease;

        Debug.Log("Castle max health increased by " + healthIncrease + ". Health: " + currentHealth + "/" + maxHealth);

        // Update the health bar after increasing max health.
        UpdateHealthBar();
    }

    public void Heal(float amount)
    {
        // Convert upgrade amount to a whole number because health is currently an int.
        int healAmount = Mathf.RoundToInt(amount);

        // Heal the castle, but do not go above max health.
        currentHealth = Mathf.Min(currentHealth + healAmount, maxHealth);

        Debug.Log("Castle healed by " + healAmount + ". Health: " + currentHealth + "/" + maxHealth);

        // Update the health bar after healing.
        UpdateHealthBar();
    }

    public int MaxHealth
    {
        get => maxHealth;
        set
        {
            maxHealth = Mathf.Max(1, value);
            currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
            UpdateHealthBar();
        }
    }

    public int CurrentHealth
    {
        get => currentHealth;
        set
        {
            currentHealth = Mathf.Clamp(value, 0, maxHealth);
            UpdateHealthBar();
        }
    }

    private void UpdateHealthBar()
    {
        // Stop safely if the health bar image is missing.
        if (healthFill == null)
        {
            Debug.LogWarning("CastleHealth is missing HealthFill reference.");
            return;
        }

        healthFill.fillAmount = (float)currentHealth / maxHealth;
    }

    private void Die()
    {
        WaveManager waveManager = FindAnyObjectByType<WaveManager>();
        int waveReached = waveManager != null ? waveManager.WaveNumber : 1;

        RunProgressionManager.RegisterRunEnded(waveReached);

        // Trigger the game-over (defeat) flow: freeze gameplay and show the outcome banner.
        GameFlowManager.TriggerDefeat();

        // Hide the fallen castle without leaving the scene, so the defeat banner stays visible.
        gameObject.SetActive(false);
    }

    private Image FindHealthFill()
    {
        Image[] images = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Image fallbackFilledImage = null;

        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image == null)
            {
                continue;
            }

            string objectName = image.gameObject.name.ToLowerInvariant();
            bool looksLikeHealth = objectName.Contains("health") || objectName.Contains("fill") || objectName.Contains("bar");

            if (looksLikeHealth && image.type == Image.Type.Filled)
            {
                return image;
            }

            if (fallbackFilledImage == null && image.type == Image.Type.Filled)
            {
                fallbackFilledImage = image;
            }
        }

        return fallbackFilledImage;
    }
}
