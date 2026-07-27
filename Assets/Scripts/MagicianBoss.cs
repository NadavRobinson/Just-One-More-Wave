using UnityEngine;

/// <summary>
/// Two-form boss:
/// Form 1 - disables freeze ability periodically and summons skeleton minions.
/// Form 2 (below health threshold) - becomes a fast beast that tramples regular enemies.
/// </summary>
public class MagicianBoss : BossBase
{
    [Header("Form 1 Settings")]
    [Tooltip("Prefer Dark Fantasy skeleton prefab once wired for gameplay.")]
    [SerializeField] private GameObject skeletonPrefab;
    [SerializeField] private int skeletonsPerSummon = 2;
    [SerializeField] private float summonInterval = 8f;
    [SerializeField] private float disableAbilityDuration = 5f;
    [SerializeField] private float disableAbilityInterval = 15f;
    [SerializeField] private float form2HealthThreshold = 0.5f;
    [SerializeField] private float firstSummonDelay = 3f;
    [SerializeField] private float firstDisableDelay = 6f;

    [Header("Form 2 Settings")]
    [SerializeField] private float beastSpeed = 5f;
    [SerializeField] private int beastDamage = 100;
    [SerializeField] private float trampleRadius = 1.25f;
    [SerializeField] private float trampleCheckInterval = 0.1f;

    private EnemyHealth bossHealth;
    private PlayerMovement bossMovement;
    private EnemyAttack bossAttack;
    private WaveManager waveManager;

    private bool isForm2;
    private float nextSummonTime;
    private float nextDisableTime;
    private float nextTrampleCheckTime;

    public bool IsForm2 => isForm2;

    private void Awake()
    {
        bossHealth = GetComponent<EnemyHealth>();
        bossMovement = GetComponent<PlayerMovement>();
        bossAttack = GetComponentInChildren<EnemyAttack>();
        waveManager = FindAnyObjectByType<WaveManager>();

        nextSummonTime = Time.time + firstSummonDelay;
        nextDisableTime = Time.time + firstDisableDelay;
    }

    private void Update()
    {
        if (bossHealth == null || bossHealth.IsDead)
        {
            return;
        }

        if (!isForm2)
        {
            UpdateForm1();

            if (bossHealth.MaxHealth > 0 &&
                (float)bossHealth.CurrentHealth / bossHealth.MaxHealth <= form2HealthThreshold)
            {
                TransformToForm2();
            }
        }
        else if (Time.time >= nextTrampleCheckTime)
        {
            TrampleNearbyEnemies();
            nextTrampleCheckTime = Time.time + trampleCheckInterval;
        }
    }

    private void UpdateForm1()
    {
        if (Time.time >= nextSummonTime)
        {
            SummonSkeletons();
            nextSummonTime = Time.time + summonInterval;
        }

        if (Time.time >= nextDisableTime)
        {
            DisableAbility();
            nextDisableTime = Time.time + disableAbilityInterval;
        }
    }

    private void SummonSkeletons()
    {
        if (skeletonPrefab == null)
        {
            Debug.LogWarning("MagicianBoss missing skeletonPrefab.");
            return;
        }

        int count = Mathf.Max(1, skeletonsPerSummon);
        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPos = transform.position + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(-0.8f, 0.8f), 0f);
            GameObject minion = Instantiate(skeletonPrefab, spawnPos, Quaternion.identity, transform.parent);

            // Keep wave completion correct: summoned minions count as alive enemies.
            if (waveManager != null)
            {
                waveManager.RegisterExternalEnemy(minion);
            }
        }

        Debug.Log(BossDisplayName + " summoned " + count + " skeletons!");
    }

    private void DisableAbility()
    {
        // Disables freeze (secondary ability) only — main shooting is untouched.
        if (!FreezeAbilityController.IsUnlockedForRun)
        {
            return;
        }

        FreezeAbilityController.SetCooldownRemaining(disableAbilityDuration);
        Debug.Log(BossDisplayName + " disabled freeze ability for " + disableAbilityDuration + " seconds!");
    }

    private void TransformToForm2()
    {
        isForm2 = true;
        Debug.Log(BossDisplayName + " transformed into Beast Form!");

        if (bossMovement != null)
        {
            bossMovement.MoveSpeed = beastSpeed;
        }

        if (bossAttack != null)
        {
            bossAttack.Damage = beastDamage;
        }

        Animator anim = GetComponent<Animator>();
        if (anim != null)
        {
            // Optional animator trigger — safe if the controller has no such parameter.
            foreach (AnimatorControllerParameter parameter in anim.parameters)
            {
                if (parameter.type == AnimatorControllerParameterType.Trigger &&
                    parameter.name == "TransformToBeast")
                {
                    anim.SetTrigger("TransformToBeast");
                    break;
                }
            }
        }
    }

    private void TrampleNearbyEnemies()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, trampleRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null)
            {
                continue;
            }

            if (hit.transform.root == transform.root)
            {
                continue;
            }

            if (hit.GetComponentInParent<BossBase>() != null)
            {
                continue;
            }

            EnemyHealth otherHealth = hit.GetComponentInParent<EnemyHealth>();
            if (otherHealth == null)
            {
                otherHealth = hit.GetComponentInChildren<EnemyHealth>();
            }

            if (otherHealth != null && !otherHealth.IsDead && otherHealth.CountsTowardWave)
            {
                otherHealth.TakeDamage(otherHealth.MaxHealth + otherHealth.CurrentHealth, DamageSourceType.True);
                Debug.Log(BossDisplayName + " trampled an enemy!");
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, trampleRadius);
    }
}
