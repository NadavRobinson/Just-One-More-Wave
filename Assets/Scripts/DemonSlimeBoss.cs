using UnityEngine;

/// <summary>
/// Demon Slime boss: periodically spawns slime clones.
/// When health drops below the rage threshold, enters rage mode —
/// speed increases, damage rises, and clones spawn twice as fast.
/// </summary>
public class DemonSlimeBoss : BossBase
{
    [Header("Clone Settings")]
    [SerializeField] private GameObject clonePrefab;
    [SerializeField] private int clonesPerSpawn = 2;
    [SerializeField] private float spawnInterval = 10f;
    [SerializeField] private float firstSpawnDelay = 4f;

    [Header("Rage Mode (Phase 2)")]
    [SerializeField] private float rageHealthThreshold = 0.4f;
    [SerializeField] private float rageSpeedMultiplier = 1.8f;
    [SerializeField] private int rageDamageBonus = 15;
    [SerializeField] private Color rageTint = new Color(1f, 0.3f, 0.2f, 1f);

    private EnemyHealth bossHealth;
    private PlayerMovement bossMovement;
    private EnemyAttack bossAttack;
    private WaveManager waveManager;
    private bool isRaging;
    private float nextSpawnTime;
    private SpriteRenderer[] spriteRenderers;
    private Color[] originalColors;

    public bool IsRaging => isRaging;

    private void Awake()
    {
        bossHealth = GetComponent<EnemyHealth>();
        bossMovement = GetComponent<PlayerMovement>();
        bossAttack = GetComponent<EnemyAttack>();
        waveManager = FindAnyObjectByType<WaveManager>();

        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        if (spriteRenderers != null && spriteRenderers.Length > 0)
        {
            originalColors = new Color[spriteRenderers.Length];
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                originalColors[i] = spriteRenderers[i].color;
            }
        }

        nextSpawnTime = Time.time + firstSpawnDelay;
    }

    private void Update()
    {
        if (bossHealth == null || bossHealth.IsDead)
        {
            return;
        }

        if (!isRaging && bossHealth.MaxHealth > 0 &&
            (float)bossHealth.CurrentHealth / bossHealth.MaxHealth <= rageHealthThreshold)
        {
            EnterRageMode();
        }

        if (Time.time >= nextSpawnTime)
        {
            SpawnClones();
            nextSpawnTime = Time.time + spawnInterval;
        }
    }

    private void SpawnClones()
    {
        if (clonePrefab == null)
        {
            Debug.LogWarning("DemonSlimeBoss missing clonePrefab.");
            return;
        }

        for (int i = 0; i < clonesPerSpawn; i++)
        {
            Vector3 randomOffset = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-1.5f, 1.5f), 0f);
            GameObject clone = Instantiate(clonePrefab, transform.position + randomOffset, Quaternion.identity);
            
            if (waveManager != null)
            {
                waveManager.RegisterExternalEnemy(clone);
            }
        }

        Debug.Log(BossDisplayName + " spawned " + clonesPerSpawn + " slime clones!");
    }

    private void EnterRageMode()
    {
        isRaging = true;
        Debug.Log(BossDisplayName + " entered Rage Mode!");

        // Clones spawn twice as fast during rage.
        spawnInterval /= 2f;

        if (bossMovement != null)
        {
            bossMovement.MoveSpeed *= rageSpeedMultiplier;
        }

        if (bossAttack != null)
        {
            bossAttack.Damage += rageDamageBonus;
        }

        if (spriteRenderers != null)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                spriteRenderers[i].color = rageTint;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 1.5f);
    }
}
