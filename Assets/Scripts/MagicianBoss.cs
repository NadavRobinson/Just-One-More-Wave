using UnityEngine;

/// <summary>
/// Two-form boss:
/// Form 1 (wizard) - disables freeze ability periodically and summons skeleton minions.
/// Form 2 (demon) - the wizard does NOT die when its bar empties. It transforms and
/// gets a brand new, bigger health bar, then becomes a fast beast that tramples
/// regular enemies. Only the second bar can actually kill it.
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
    [SerializeField] private float firstSummonDelay = 3f;
    [SerializeField] private float firstDisableDelay = 6f;

    [Header("Form Visuals")]
    [Tooltip("Child object holding the wizard sprites. Hidden when the boss transforms.")]
    [SerializeField] private GameObject form1Visual;
    [Tooltip("Child object holding the beast sprites. Shown when the boss transforms.")]
    [SerializeField] private GameObject form2Visual;
    [Tooltip("Extra size for the beast form. 1 keeps the wizard's scale.")]
    [SerializeField] private float form2ScaleMultiplier = 1.3f;

    [Header("Form 2 Hitbox")]
    [Tooltip("On: type exact hitbox numbers for the demon below. Off: just scale the wizard's hitbox.")]
    [SerializeField] private bool overrideForm2Collider = true;
    [Tooltip("Demon body hitbox radius, when the root uses a Circle Collider 2D.")]
    [SerializeField] private float form2ColliderRadius = 0.9f;
    [Tooltip("Demon body hitbox size, when the root uses a Box Collider 2D.")]
    [SerializeField] private Vector2 form2ColliderSize = new Vector2(1.6f, 1.8f);
    [Tooltip("Shifts the demon's body hitbox, e.g. up off the feet.")]
    [SerializeField] private Vector2 form2ColliderOffset = Vector2.zero;
    [Tooltip("Demon attack trigger radius. Leave 0 to keep the wizard's.")]
    [SerializeField] private float form2AttackRangeRadius = 0f;
    [Tooltip("Only used when Override Form 2 Collider is off: grows the wizard's hitbox instead.")]
    [SerializeField] private float form2ColliderScale = 1.3f;

    [Header("Form 2 Settings")]
    [Tooltip("Second health bar size, as a multiple of the wizard's max health. 2 = double the wizard's bar.")]
    [SerializeField] private float form2HealthMultiplier = 2f;
    [Tooltip("Name shown on the boss bar after the transformation. Leave empty to keep form 1's name.")]
    [SerializeField] private string form2DisplayName = "Demon Magician";
    [SerializeField] private float beastSpeed = 5f;
    [SerializeField] private int beastDamage = 100;
    [SerializeField] private float trampleRadius = 1.25f;
    [SerializeField] private float trampleCheckInterval = 0.1f;
    [Tooltip("Seconds the boss stands still while the transformation plays.")]
    [SerializeField] private float transformPauseDuration = 0.6f;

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

        // Take over the killing blow so form 1 turns into form 2 instead of dying.
        if (bossHealth != null)
        {
            bossHealth.SetFatalDamageHandler(SurviveFatalDamage);
        }

        // Start in wizard form regardless of how the prefab was saved.
        ShowForm(false);
    }

    /// <summary>
    /// Called by EnemyHealth the moment health would hit zero. The wizard form
    /// answers "no, I am not done" once; the demon form lets the hit kill it.
    /// </summary>
    private bool SurviveFatalDamage()
    {
        if (isForm2)
        {
            return false;
        }

        TransformToForm2();
        return true;
    }

    /// <summary>
    /// Switches which visual child is active. Safe when either field is unassigned,
    /// so a single-sprite prefab still works.
    /// </summary>
    private void ShowForm(bool beast)
    {
        if (form1Visual != null)
        {
            form1Visual.SetActive(!beast);
        }

        if (form2Visual != null)
        {
            form2Visual.SetActive(beast);
        }
    }

    // Right-click the "Magician Boss" component header in the Inspector to flip
    // between the two visuals while editing, so both can be sized without
    // entering Play mode. Awake() forces form 1 anyway, so it is safe to save
    // the prefab in either state.
    [ContextMenu("Preview Form 1 (Wizard)")]
    private void PreviewForm1()
    {
        ShowForm(false);
    }

    [ContextMenu("Preview Form 2 (Demon)")]
    private void PreviewForm2()
    {
        ShowForm(true);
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

        // Give the demon a brand new, larger bar. Basing it on the wizard's max
        // health means the wave scaling already applied at spawn carries over.
        if (bossHealth != null)
        {
            int form2Health = Mathf.Max(1, Mathf.RoundToInt(bossHealth.MaxHealth * Mathf.Max(0.1f, form2HealthMultiplier)));
            bossHealth.SetMaxHealth(form2Health);
            bossHealth.SetCurrentHealth(form2Health);
        }

        // Renaming re-registers with the boss bar, which snaps it to full instantly.
        SetBossDisplayName(form2DisplayName);

        Debug.Log(BossDisplayName + " transformed into Beast Form with a fresh health bar!");

        ShowForm(true);

        // Only the visual grows: leaving the root scale alone keeps the health bar
        // and spawn logic where the rest of the game expects them. The body
        // collider is grown separately so the hitbox still matches the sprite.
        if (form2Visual != null && form2ScaleMultiplier > 0f)
        {
            form2Visual.transform.localScale *= form2ScaleMultiplier;
        }

        ApplyForm2Hitbox();

        if (bossMovement != null)
        {
            bossMovement.MoveSpeed = beastSpeed;

            // Form 1 and form 2 have their own Animator on their own child object,
            // so the movement script has to be pointed at the new one.
            bossMovement.RefreshAnimator();
        }

        if (bossAttack != null)
        {
            bossAttack.Damage = beastDamage;
        }

        if (transformPauseDuration > 0f && bossMovement != null)
        {
            // A short freeze reads as a transformation beat instead of the boss
            // simply changing sprite mid-stride.
            bossMovement.ApplyFreeze(transformPauseDuration);
        }

        Animator anim = GetComponentInChildren<Animator>();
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

    /// <summary>
    /// Gives the demon its own hitbox. The two forms have very different
    /// silhouettes, so typing exact numbers looks better than scaling the
    /// wizard's collider — but scaling is kept as the simpler fallback.
    /// </summary>
    private void ApplyForm2Hitbox()
    {
        CircleCollider2D circle = GetComponent<CircleCollider2D>();
        BoxCollider2D box = GetComponent<BoxCollider2D>();

        if (!overrideForm2Collider)
        {
            ScaleBodyCollider(form2ColliderScale);
        }
        else if (circle != null)
        {
            if (form2ColliderRadius > 0f)
            {
                circle.radius = form2ColliderRadius;
            }

            circle.offset = form2ColliderOffset;
        }
        else if (box != null)
        {
            if (form2ColliderSize.x > 0f && form2ColliderSize.y > 0f)
            {
                box.size = form2ColliderSize;
            }

            box.offset = form2ColliderOffset;
        }

        // The demon's reach grows with it, otherwise a much bigger sprite still
        // has to walk its face into the castle before it can swing.
        if (form2AttackRangeRadius > 0f && bossAttack != null)
        {
            CircleCollider2D rangeCircle = bossAttack.GetComponent<CircleCollider2D>();
            if (rangeCircle != null)
            {
                rangeCircle.radius = form2AttackRangeRadius;
            }
        }
    }

    /// <summary>
    /// Grows whichever body collider the prefab uses, so the bigger demon sprite
    /// is still hittable across its whole body.
    /// </summary>
    private void ScaleBodyCollider(float multiplier)
    {
        if (multiplier <= 0f || Mathf.Approximately(multiplier, 1f))
        {
            return;
        }

        CircleCollider2D circle = GetComponent<CircleCollider2D>();
        if (circle != null)
        {
            circle.radius *= multiplier;
            return;
        }

        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.size *= multiplier;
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

        // Unity cannot draw drag handles for a hitbox that only exists at runtime,
        // so preview the demon's body hitbox in yellow while editing instead.
        if (!Application.isPlaying && overrideForm2Collider)
        {
            Gizmos.color = Color.yellow;
            Vector3 center = transform.position + (Vector3)form2ColliderOffset;

            if (GetComponent<CircleCollider2D>() != null)
            {
                Gizmos.DrawWireSphere(center, form2ColliderRadius);
            }
            else if (GetComponent<BoxCollider2D>() != null)
            {
                Gizmos.DrawWireCube(center, form2ColliderSize);
            }
        }
    }
}
