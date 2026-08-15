using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Support unit that periodically heals and speed-buffs nearby regular enemies.
/// Does not affect bosses.
/// </summary>
public class SupportEnemy : MonoBehaviour
{
    [Header("Support Settings")]
    [SerializeField] private float supportRadius = 5f;
    [SerializeField] private float supportInterval = 5f;
    [SerializeField] private int healAmount = 2;
    [SerializeField] private float speedBuffMultiplier = 1.5f;
    [SerializeField] private float speedBuffDuration = 2f;
    [SerializeField] private float firstSupportDelay = 1.5f;

    private float nextSupportTime;
    private EnemyHealth selfHealth;
    private EnemyEffects selfEffects;
    private SupportPulseEffect pulseEffect;

    private void Awake()
    {
        selfHealth = GetComponentInChildren<EnemyHealth>();
        selfEffects = GetComponentInChildren<EnemyEffects>();

        pulseEffect = GetComponentInChildren<SupportPulseEffect>();
        if (pulseEffect == null)
        {
            pulseEffect = gameObject.AddComponent<SupportPulseEffect>();
        }

        nextSupportTime = Time.time + firstSupportDelay;
    }

    private void Update()
    {
        if (selfHealth != null && selfHealth.IsDead)
        {
            return;
        }

        if (Time.time >= nextSupportTime)
        {
            bool buffedAnyone = ProvideSupport();
            nextSupportTime = Time.time + supportInterval;

            // Only react (flash + emanating ring) when the pulse actually reached
            // an ally, so the wizard does nothing visible when no one is in range.
            if (buffedAnyone)
            {
                if (selfEffects != null)
                {
                    selfEffects.PlaySupportFlash();
                }

                if (pulseEffect != null)
                {
                    pulseEffect.Play();
                }
            }
        }
    }

    /// <summary>
    /// Resolves a collider to a valid ally EnemyHealth (skipping self, bosses,
    /// dead, and non-wave enemies), or null if it is not a supportable ally.
    /// </summary>
    private EnemyHealth IsSupportableAlly(Collider2D col)
    {
        if (col == null)
        {
            return null;
        }

        EnemyHealth allyHealth = col.GetComponentInParent<EnemyHealth>();
        if (allyHealth == null)
        {
            allyHealth = col.GetComponentInChildren<EnemyHealth>();
        }

        if (allyHealth == null || allyHealth == selfHealth)
        {
            return null;
        }

        if (col.GetComponentInParent<BossBase>() != null)
        {
            return null;
        }

        if (allyHealth.IsDead || !allyHealth.CountsTowardWave)
        {
            return null;
        }

        return allyHealth;
    }

    /// <summary>
    /// Runs a support pulse. Returns true if at least one ally was healed/buffed.
    /// </summary>
    private bool ProvideSupport()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, supportRadius);
        HashSet<EnemyHealth> healedAllies = new HashSet<EnemyHealth>();
        bool buffedAnyone = false;

        for (int i = 0; i < colliders.Length; i++)
        {
            Collider2D col = colliders[i];

            // Self, bosses, dead, and non-wave enemies are filtered here. Enemies
            // can share a common scene-hierarchy root, so identity is by the owning
            // EnemyHealth (see IsSupportableAlly), not transform.root.
            EnemyHealth allyHealth = IsSupportableAlly(col);
            if (allyHealth == null)
            {
                continue;
            }

            if (healedAllies.Add(allyHealth))
            {
                int healedTo = Mathf.Min(allyHealth.MaxHealth, allyHealth.CurrentHealth + healAmount);
                allyHealth.SetCurrentHealth(healedTo);
                buffedAnyone = true;
            }

            // The ally owns the buff timer/restoration, so it correctly expires
            // even if this support enemy dies before the buff runs out.
            PlayerMovement allyMovement = col.GetComponentInParent<PlayerMovement>();
            if (allyMovement != null)
            {
                allyMovement.ApplySpeedBuff(speedBuffMultiplier, speedBuffDuration);
                buffedAnyone = true;
            }
        }

        return buffedAnyone;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, supportRadius);
    }
}
