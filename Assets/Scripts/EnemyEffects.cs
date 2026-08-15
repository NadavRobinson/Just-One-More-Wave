using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Visual and audio feedback for enemies: a hit flash and blood splatter
/// when damaged, and a larger blood burst when killed.
///
/// This is driven from code so it works for both single-sprite enemies
/// (FastEnemy) and multi-sprite bone rigs (SkeletonEnemy). The death burst
/// is spawned as a detached object so it survives after the enemy is
/// destroyed by EnemyHealth.Die().
/// </summary>
public class EnemyEffects : MonoBehaviour
{
    [Header("Blood Burst Prefab")]
    [Tooltip("Small standalone prefab with a ParticleSystem + BloodEffect.")]
    [SerializeField] private BloodEffect bloodEffectPrefab;

    [Header("Blood Sizes")]
    [SerializeField] private float hitBloodScale = 0.6f;
    [SerializeField] private float deathBloodScale = 1.4f;
    [Tooltip("Optional tint for the blood. Leave as red for a classic look.")]
    [SerializeField] private Color bloodColor = new Color(0.7f, 0f, 0f, 1f);

    [Header("Hit Flash")]
    [Tooltip("Sprite briefly tints to this color on hit. Use a bright color - " +
             "white looks the same as normal on a plain sprite, so red reads best.")]
    [SerializeField] private Color flashColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private float flashDuration = 0.1f;

    [Header("Hit Reaction")]
    [Tooltip("Quick squash/scale punch when hit. 1 = no punch.")]
    [SerializeField] private float hitPunchScale = 1.12f;
    [SerializeField] private float hitPunchDuration = 0.1f;

    [Header("Spawn Effect")]
    [Tooltip("Play a scale-in + fade-in pop when the enemy appears.")]
    [SerializeField] private bool playSpawnEffect = true;
    [SerializeField] private float spawnDuration = 0.25f;
    [Tooltip("Scale the enemy starts at when spawning, as a fraction of its normal size.")]
    [SerializeField] private float spawnStartScale = 0.2f;

    [Header("Death Animation")]
    [Tooltip("Always play the code fade-out + shrink on death. Keep this ON for " +
             "enemies whose sprite is not driven by an authored death clip (e.g. FastEnemy).")]
    [SerializeField] private bool useFadeDeath = true;
    [Tooltip("Also fire an animator Death trigger if the controller has one. " +
             "Only useful for enemies that actually animate their death.")]
    [SerializeField] private bool useAnimatorDeath = false;
    [Tooltip("Animator trigger played on death (only if 'Use Animator Death' is on).")]
    [SerializeField] private string deathTrigger = "Death";
    [Tooltip("Animator trigger played on a surviving hit, if the animator has it (e.g. \"Hurt\").")]
    [SerializeField] private bool useAnimatorHurt = false;
    [SerializeField] private string hurtTrigger = "Hurt";
    [Tooltip("How long to keep the body before destroying it.")]
    [SerializeField] private float deathFadeDuration = 0.45f;

    [Header("Audio")]
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip deathSound;
    [Range(0f, 1f)]
    [SerializeField] private float soundVolume = 0.7f;

    // Shared material for procedural blood so we do not allocate one per burst.
    private static Material sharedBloodMaterial;

    // All sprite renderers under this enemy, so the flash covers bone rigs.
    private SpriteRenderer[] spriteRenderers;
    private Color[] originalColors;

    // Animator on this enemy (may be null), used to play authored Death/Hurt clips.
    private Animator animator;

    private Vector3 baseScale;
    private Coroutine flashRoutine;
    private Coroutine punchRoutine;

    private void Awake()
    {
        // Collect every sprite renderer so the flash works on multi-part enemies,
        // but exclude cosmetic buff visuals (the support radius circle and the
        // rising buff arrows): they manage their own color and must not be
        // recolored by hit/support flashes.
        List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.GetComponentInParent<SupportRadiusIndicator>() != null ||
                sr.GetComponentInParent<BuffArrowsEffect>() != null ||
                sr.GetComponentInParent<SupportPulseEffect>() != null)
            {
                continue;
            }
            renderers.Add(sr);
        }
        spriteRenderers = renderers.ToArray();

        // Remember each renderer's original color to restore after flashing.
        originalColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            originalColors[i] = spriteRenderers[i].color;
        }

        baseScale = transform.localScale;

        // Cache an animator if the enemy has one (HeroKnight-based enemies do).
        animator = FindAnimatorWithController();
    }

    /// <summary>
    /// EnemyBase leaves an empty Animator on the root, so the first one found is
    /// often the wrong one. Prefer whichever Animator actually has a controller.
    /// </summary>
    private Animator FindAnimatorWithController()
    {
        Animator[] candidates = GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i] != null && candidates[i].runtimeAnimatorController != null)
            {
                return candidates[i];
            }
        }

        return GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        // Give the enemy a small "pop in" when it spawns.
        if (playSpawnEffect)
        {
            StartCoroutine(SpawnRoutine());
        }
    }

    private IEnumerator SpawnRoutine()
    {
        Vector3 startScale = baseScale * Mathf.Clamp(spawnStartScale, 0.01f, 1f);
        float elapsed = 0f;

        // Start small and transparent.
        transform.localScale = startScale;
        SetAllAlpha(0f);

        while (elapsed < spawnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / spawnDuration);

            // Ease-out so it snaps up and settles.
            float eased = 1f - (1f - t) * (1f - t);

            transform.localScale = Vector3.Lerp(startScale, baseScale, eased);
            SetAllAlpha(eased);
            yield return null;
        }

        transform.localScale = baseScale;
        SetAllAlpha(1f);
    }

    /// <summary>
    /// Called by EnemyHealth when the enemy takes damage but survives.
    /// </summary>
    public void PlayHit()
    {
        SpawnBlood(hitBloodScale);
        StartFlash();
        StartPunch();
        PlaySound(hitSound);

        // Optionally play an authored hurt animation.
        if (useAnimatorHurt)
        {
            TriggerIfExists(hurtTrigger);
        }
    }

    /// <summary>
    /// Called by EnemyHealth when the enemy dies. Plays the death animation
    /// (authored clip if available, otherwise a code fade-out) and returns how
    /// long the caller should wait before destroying the enemy GameObject.
    /// </summary>
    public float PlayDeath()
    {
        SpawnBlood(deathBloodScale);
        PlaySound(deathSound);

        // Hide the health bar so it does not float over the dying body,
        // regardless of whether we fade the corpse or play an authored clip.
        Canvas healthBar = GetComponentInChildren<Canvas>();
        if (healthBar != null)
        {
            healthBar.enabled = false;
        }

        // Optionally fire an authored death animation for enemies that have one.
        if (useAnimatorDeath)
        {
            TriggerIfExists(deathTrigger);
        }

        // Fade the body out so it never just pops away. This is the reliable,
        // universal death effect and works for every enemy.
        if (useFadeDeath)
        {
            // Stop the animator first. Otherwise the running Idle/Move clip
            // keeps writing the sprite color every frame and overwrites the
            // fade, so the enemy would stay opaque and then pop out.
            if (animator != null)
            {
                animator.enabled = false;
            }

            StartCoroutine(DeathFadeRoutine());
        }

        return deathFadeDuration;
    }

    private IEnumerator DeathFadeRoutine()
    {
        float elapsed = 0f;

        while (elapsed < deathFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / deathFadeDuration);

            // Fade the whole body out in place (no shrinking).
            SetAllAlpha(1f - t);
            yield return null;
        }
    }

    private bool TriggerIfExists(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName))
        {
            return false;
        }

        // ShieldEnemy carries two animators (shielded/unshielded) and only one is
        // active at a time. The cached 'animator' is resolved once at Awake, so it
        // can point at the currently-inactive visual. Fire the trigger on every
        // active child animator that declares it instead of the stale cache.
        bool fired = false;
        Animator[] candidates = GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < candidates.Length; i++)
        {
            Animator candidate = candidates[i];
            if (candidate == null || !candidate.isActiveAndEnabled || candidate.runtimeAnimatorController == null)
            {
                continue;
            }

            foreach (AnimatorControllerParameter param in candidate.parameters)
            {
                if (param.type == AnimatorControllerParameterType.Trigger && param.name == triggerName)
                {
                    candidate.SetTrigger(triggerName);
                    fired = true;
                    break;
                }
            }
        }

        return fired;
    }

    private void SpawnBlood(float scale)
    {
        // Use the assigned prefab if one was set in the inspector.
        if (bloodEffectPrefab != null)
        {
            BloodEffect blood = Instantiate(
                bloodEffectPrefab,
                transform.position,
                Quaternion.identity
            );

            blood.SetColor(bloodColor);
            blood.SetScale(scale);
            return;
        }

        // Otherwise build a blood burst entirely from code so the effect
        // works even before any prefab has been authored in the editor.
        SpawnProceduralBlood(scale);
    }

    private void SpawnProceduralBlood(float scale)
    {
        // Create a detached object so it survives after this enemy is destroyed.
        GameObject go = new GameObject("BloodBurst");
        go.transform.position = transform.position;
        go.transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Main module: short-lived droplets tinted with the blood color.
        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startColor = bloodColor;
        main.gravityModifier = 1.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;
        main.playOnAwake = false;

        // Emission: a single burst, no continuous stream.
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.RoundToInt(18f * scale))
        });

        // Shape: spray outward in a small sphere for a splatter look.
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        // Fade the droplets out as they die.
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(bloodColor, 0f), new GradientColorKey(bloodColor, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = grad;

        // Give the renderer a visible material and draw it above the enemies.
        // Match the enemy's sorting layer so the blood is not hidden behind them.
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        if (sharedBloodMaterial == null)
        {
            // Fall back through a couple of always-present shaders so the
            // particles are never left with a null (invisible) material.
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader != null)
            {
                sharedBloodMaterial = new Material(shader);
            }
        }
        if (sharedBloodMaterial != null)
        {
            renderer.material = sharedBloodMaterial;
        }
        if (spriteRenderers != null && spriteRenderers.Length > 0 && spriteRenderers[0] != null)
        {
            renderer.sortingLayerID = spriteRenderers[0].sortingLayerID;
        }
        renderer.sortingOrder = 100;

        // Attach BloodEffect so it plays and cleans itself up.
        go.AddComponent<BloodEffect>();
    }

    private void StartFlash()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
        }

        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        // Tint every sprite to the flash color.
        SetAllColors(flashColor);

        yield return new WaitForSeconds(flashDuration);

        // Restore each sprite to its original color.
        RestoreColors();

        flashRoutine = null;
    }

    /// <summary>
    /// Called by SupportEnemy when the heal/buff pulse fires.
    /// Uses a green tint instead of the red hit flash so the player can
    /// distinguish "casting support" from "taking damage."
    /// </summary>
    public void PlaySupportFlash()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
        }

        flashRoutine = StartCoroutine(SupportFlashRoutine());
    }

    private IEnumerator SupportFlashRoutine()
    {
        // Bright green/teal tint to signal the support pulse.
        Color supportColor = new Color(0.2f, 1f, 0.4f, 1f);

        // Flash twice so it reads as "casting" rather than a single hit.
        for (int i = 0; i < 2; i++)
        {
            SetAllColors(supportColor);
            yield return new WaitForSeconds(flashDuration);
            RestoreColors();
            yield return new WaitForSeconds(flashDuration * 0.5f);
        }

        flashRoutine = null;
    }


    private void StartPunch()
    {
        // Skip the punch entirely if it is effectively disabled.
        if (Mathf.Approximately(hitPunchScale, 1f) || hitPunchDuration <= 0f)
        {
            return;
        }

        if (punchRoutine != null)
        {
            StopCoroutine(punchRoutine);
        }

        punchRoutine = StartCoroutine(PunchRoutine());
    }

    private IEnumerator PunchRoutine()
    {
        float half = hitPunchDuration * 0.5f;
        Vector3 target = baseScale * hitPunchScale;

        // Scale up quickly...
        yield return ScaleOver(baseScale, target, half);

        // ...then back to normal.
        yield return ScaleOver(target, baseScale, half);

        transform.localScale = baseScale;
        punchRoutine = null;
    }

    private IEnumerator ScaleOver(Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.localScale = Vector3.Lerp(from, to, t);
            yield return null;
        }
    }

    private void SetAllColors(Color color)
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].color = color;
            }
        }
    }

    private void SetAllAlpha(float alpha)
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                Color c = originalColors[i];
                c.a = originalColors[i].a * alpha;
                spriteRenderers[i].color = c;
            }
        }
    }

    private void RestoreColors()
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].color = originalColors[i];
            }
        }
    }

    private void PlaySound(AudioClip clip)
    {
        // Stop safely if no clip was assigned.
        if (clip == null)
        {
            return;
        }

        if (AudioManager.Instance != null)
        {
            // Route through the shared SFX mixer so both Settings screens control it.
            AudioManager.Instance.PlaySFX(clip, soundVolume);
            return;
        }

        // Safe fallback for direct scene testing without the persistent manager.
        float savedMaster = PlayerPrefs.GetFloat(AudioManager.MasterPrefKey, 1f);
        float savedSfx = PlayerPrefs.GetFloat(AudioManager.SFXPrefKey, 1f);
        AudioSource.PlayClipAtPoint(clip, transform.position, soundVolume * savedMaster * savedSfx);
    }
}
