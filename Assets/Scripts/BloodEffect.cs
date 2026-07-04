using UnityEngine;

/// <summary>
/// Plays a one-shot blood particle burst and then destroys itself.
/// This lives on a small standalone prefab so it can survive after the
/// enemy that spawned it is destroyed on death.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class BloodEffect : MonoBehaviour
{
    [Header("Cleanup")]
    [Tooltip("Extra seconds kept alive after the particle system reports it is done.")]
    [SerializeField] private float extraLifetime = 0.5f;

    private ParticleSystem bloodParticles;

    private void Awake()
    {
        // Cache the particle system that drives the blood splatter.
        bloodParticles = GetComponent<ParticleSystem>();
    }

    private void Start()
    {
        // Make sure the burst actually plays when this effect is spawned.
        if (bloodParticles != null)
        {
            bloodParticles.Play();
        }

        // Destroy this effect once the particles have finished.
        float lifetime = GetTotalLifetime() + extraLifetime;
        Destroy(gameObject, lifetime);
    }

    /// <summary>
    /// Optionally tint the blood burst. Useful if different enemies bleed
    /// different colors (for example a green "slime" enemy).
    /// </summary>
    public void SetColor(Color color)
    {
        if (bloodParticles == null)
        {
            bloodParticles = GetComponent<ParticleSystem>();
        }

        ParticleSystem.MainModule main = bloodParticles.main;
        main.startColor = color;
    }

    /// <summary>
    /// Scale the whole burst up or down. Used to make death bursts bigger
    /// than hit spurts without needing separate prefabs.
    /// </summary>
    public void SetScale(float scale)
    {
        transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);
    }

    private float GetTotalLifetime()
    {
        // Stop safely if the particle system was not found.
        if (bloodParticles == null)
        {
            return 1f;
        }

        // A burst lasts roughly its emission duration plus the longest
        // any single particle can stay alive.
        ParticleSystem.MainModule main = bloodParticles.main;
        return main.duration + main.startLifetime.constantMax;
    }
}
