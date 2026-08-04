using UnityEngine;

/// <summary>
/// Marker component for boss enemies. Used by support/trample logic to exclude bosses.
/// Automatically registers with the BossHealthBarUI when spawned.
/// </summary>
public class BossBase : MonoBehaviour
{
    [Header("Boss Identity")]
    [SerializeField] private string bossDisplayName = "Boss";

    public string BossDisplayName => bossDisplayName;

    private EnemyHealth registeredHealth;

    protected virtual void Start()
    {
        registeredHealth = GetComponentInChildren<EnemyHealth>();
        if (registeredHealth != null)
        {
            BossHealthBarUI.RegisterBoss(registeredHealth, this);
        }
    }

    protected virtual void OnDestroy()
    {
        // Unregister so the health bar hides when the boss is destroyed.
        BossHealthBarUI.UnregisterBoss();
    }
}
