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

    private void Awake()
    {
        selfHealth = GetComponentInChildren<EnemyHealth>();
        selfEffects = GetComponentInChildren<EnemyEffects>();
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
            ProvideSupport();
            nextSupportTime = Time.time + supportInterval;

            // Green flash to show the wizard is casting the support pulse.
            if (selfEffects != null)
            {
                selfEffects.PlaySupportFlash();
            }
        }
    }

    private void ProvideSupport()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, supportRadius);
        HashSet<EnemyHealth> healedAllies = new HashSet<EnemyHealth>();

        for (int i = 0; i < colliders.Length; i++)
        {
            Collider2D col = colliders[i];
            if (col == null)
            {
                continue;
            }

            EnemyHealth allyHealth = col.GetComponentInParent<EnemyHealth>();
            if (allyHealth == null)
            {
                allyHealth = col.GetComponentInChildren<EnemyHealth>();
            }

            // Skip self. Enemies can share a common scene-hierarchy root (they get
            // parented under one spawn container), so transform.root is not a reliable
            // identity check -- compare the owning EnemyHealth instead.
            if (allyHealth == selfHealth)
            {
                continue;
            }

            // Never support bosses
            if (col.GetComponentInParent<BossBase>() != null)
            {
                continue;
            }

            if (allyHealth == null || allyHealth.IsDead || !allyHealth.CountsTowardWave)
            {
                continue;
            }

            if (healedAllies.Add(allyHealth))
            {
                int healedTo = Mathf.Min(allyHealth.MaxHealth, allyHealth.CurrentHealth + healAmount);
                allyHealth.SetCurrentHealth(healedTo);
            }

            // The ally owns the buff timer/restoration, so it correctly expires
            // even if this support enemy dies before the buff runs out.
            PlayerMovement allyMovement = col.GetComponentInParent<PlayerMovement>();
            if (allyMovement != null)
            {
                allyMovement.ApplySpeedBuff(speedBuffMultiplier, speedBuffDuration);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, supportRadius);
    }
}
