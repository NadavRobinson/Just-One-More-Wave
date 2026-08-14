
using System.Collections;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    private const int BaseWaveNumber = 1;
    private const float WaveClearPresentationDelay = 1f;

    [Header("Spawner Reference")]
    [SerializeField] private EnemySpawner enemySpawner;

    [Header("Enemy Prefab")]
    [SerializeField] private GameObject[] enemyPrefab;

    [Header("Boss Prefab")]
    [SerializeField] private GameObject[] bossPrefabs;

    [Tooltip("A boss spawns every X waves. Set to 10 for the real game, lower it to test bosses quickly.")]
    [SerializeField] private int bossWaveInterval = 10;

    [Header("Wave Settings")]
    [SerializeField] private int enemyCount = 5;
    [SerializeField] private float spawnDelay = 2f;
    [SerializeField] private float spawnDelayReductionPerWave = 0.01f;
    [SerializeField] private float minimumSpawnDelay = 0.1f;
    [SerializeField] private float timeBetweenWaves = 3f;
    [SerializeField] private int enemyIncreasePerWave = 2;

    [Header("Enemy Scaling")]
    [SerializeField] private float enemyHealthScalePerWave = 0.01f;
    [SerializeField] private float enemyDamageScalePerWave = 0.01f;

    [Header("Upgrade setting")]
    [SerializeField] private UpgradeManager upgradeManager;

    private int startingEnemyCount;
    private int enemiesAlive;
    private int enemiesSpawned;
    private int waveNumber = BaseWaveNumber;
    private int enemyRnd;
    private int availableEnemyTypes = 1;

    private bool finishedSpawning;
    private bool isChangingWave;

    private void Awake()
    {
        startingEnemyCount = enemyCount;
    }

    private IEnumerator Start()
    {
        while (DefenderRosterManager.IsChoosingStarter)
        {
            yield return null;
        }

        ApplyPermanentStartingWave();
        RunProgressionManager.BeginRun();

        // Start the first wave when the game begins.
        StartCoroutine(SpawnWave());
    }

    private IEnumerator SpawnWave()
    {
        // Reset wave state before spawning starts.
        enemiesAlive = 0;
        enemiesSpawned = 0;
        finishedSpawning = false;
        isChangingWave = false;

        Debug.Log("Wave " + waveNumber + " started with " + enemyCount + " enemies.");

        // Stop safely if required references are missing.
        if (enemySpawner == null || enemyPrefab == null)
        {
            Debug.LogWarning("WaveManager is missing EnemySpawner or EnemyPrefab.");
            yield break;
        }

        int interval = Mathf.Max(1, bossWaveInterval);
        bool isBossWave = (waveNumber % interval == 0) && (bossPrefabs != null && bossPrefabs.Length > 0);
        int enemiesToSpawn = isBossWave ? (enemyCount / 2) : enemyCount; // Half normal enemies on boss wave

        if (isBossWave)
        {
            Debug.Log("BOSS WAVE " + waveNumber + "!");
            int bossIndex = Random.Range(0, bossPrefabs.Length);
            GameObject spawnedBoss = enemySpawner.SpawnEnemy(bossPrefabs[bossIndex]);

            if (spawnedBoss != null)
            {
                ApplyWaveScaling(spawnedBoss);
                enemiesSpawned++;
                enemiesAlive++;

                // Show dramatic boss wave announcement.
                BossBase boss = spawnedBoss.GetComponentInChildren<BossBase>();
                string bossName = boss != null ? boss.BossDisplayName : null;
                BossWaveAnnouncement.ShowAnnouncement(bossName);

                Debug.Log("Boss spawned. Alive enemies: " + enemiesAlive);
            }
        }

        // Spawn regular enemies
        for (int i = 0; i < enemiesToSpawn; i++)
        {
            // Progressively introduce new enemy types over the first few waves
            availableEnemyTypes = Mathf.Clamp(waveNumber, 1, enemyPrefab.Length);
            enemyRnd = Random.Range(0, availableEnemyTypes);

            GameObject spawnedEnemy = enemySpawner.SpawnEnemy(enemyPrefab[enemyRnd]);

            // Count only successful spawns.
            if (spawnedEnemy != null)
            {
                ApplyWaveScaling(spawnedEnemy);
                enemiesSpawned++;
                enemiesAlive++;

                Debug.Log("Enemy spawned. Alive enemies: " + enemiesAlive);
            }

            // Wait before spawning the next enemy.
            yield return new WaitForSeconds(GetCurrentSpawnDelay());
        }

        // Mark that this wave finished spawning all enemies.
        finishedSpawning = true;

        Debug.Log("Wave " + waveNumber + " finished spawning " + enemiesSpawned + " enemies.");

        // Check in case all enemies already died before spawning finished.
        CheckWaveCompleted();
    }

    public void OnEnemyDied()
    {
        // Decrease alive enemy count safely.
        enemiesAlive = Mathf.Max(0, enemiesAlive - 1);

        Debug.Log("Enemy died. Alive enemies: " + enemiesAlive);

        // Check if the wave is now complete.
        CheckWaveCompleted();
    }

    /// <summary>
    /// Registers an enemy spawned outside the normal wave loop (e.g. magician boss summons)
    /// so wave completion still waits until they are defeated.
    /// </summary>
    public void RegisterExternalEnemy(GameObject enemy)
    {
        if (enemy == null)
        {
            return;
        }

        ApplyWaveScaling(enemy);
        enemiesSpawned++;
        enemiesAlive++;
        Debug.Log("External enemy registered. Alive enemies: " + enemiesAlive);
    }

    private void CheckWaveCompleted()
    {
        // Do not complete the wave until all enemies were spawned.
        if (!finishedSpawning)
        {
            return;
        }

        // Do not complete the wave while enemies are still alive.
        if (enemiesAlive > 0)
        {
            return;
        }

        // Prevent starting the next-wave coroutine more than once.
        if (isChangingWave)
        {
            return;
        }

        isChangingWave = true;

        RunProgressionManager.CommitPendingWaveGold();

        Debug.Log("Wave " + waveNumber + " completed! Showing upgrades after the clear animation delay.");
        StartCoroutine(ShowUpgradeChoicesAfterClearDelay());

        //StartCoroutine(StartNextWaveAfterDelay());
    }

    private IEnumerator ShowUpgradeChoicesAfterClearDelay()
    {
        // Let the final enemy death and active ability visuals finish before the
        // upgrade menu freezes scaled game time.
        yield return new WaitForSeconds(WaveClearPresentationDelay);

        if (upgradeManager != null)
        {
            upgradeManager.ShowUpgradeChoices();
        }
        else
        {
            // The upgrade screen is what starts the next wave, so without it the
            // run would stall here. Advance directly instead.
            Debug.LogWarning("WaveManager is missing UpgradeManager after completing a wave.");
            StartCoroutine(StartNextWaveAfterDelay());
        }
    }

    public IEnumerator StartNextWaveAfterDelay()
    {
        // Wait before starting the next wave.
        yield return new WaitForSeconds(timeBetweenWaves);

        // Move to the next wave only once.
        waveNumber++;

        // Increase enemy count in a predictable way.
        enemyCount += enemyIncreasePerWave;

        // Start the next wave.
        StartCoroutine(SpawnWave());
    }

    public int EnemyCount
    {
        get => enemyCount;
        set => enemyCount = Mathf.Max(1, value);
    }

    public float SpawnDelay
    {
        get => spawnDelay;
        set => spawnDelay = Mathf.Max(0.05f, value);
    }

    public float TimeBetweenWaves
    {
        get => timeBetweenWaves;
        set => timeBetweenWaves = Mathf.Max(0f, value);
    }

    public int EnemyIncreasePerWave
    {
        get => enemyIncreasePerWave;
        set => enemyIncreasePerWave = Mathf.Max(0, value);
    }

    public int WaveNumber => waveNumber;

    public void SetWaveNumberForCheat(int requestedWaveNumber)
    {
        waveNumber = Mathf.Max(BaseWaveNumber, requestedWaveNumber);
        RescaleActiveEnemiesForCheat();
    }

    public int GetScaledHealthForCheat(int baseHealth)
    {
        float multiplier = 1f + (waveNumber * enemyHealthScalePerWave);
        return Mathf.Max(1, Mathf.RoundToInt(baseHealth * multiplier));
    }

    public int GetScaledDamageForCheat(int baseDamage)
    {
        float multiplier = 1f + (waveNumber * enemyDamageScalePerWave);
        return Mathf.Max(1, Mathf.RoundToInt(baseDamage * multiplier));
    }

    public void ResetEnemyTypeForCheat(EnemyCheatType enemyType)
    {
        EnemyHealth[] healthComponents =
            FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < healthComponents.Length; i++)
        {
            if (GameCheatSettings.GetEnemyType(healthComponents[i]) == enemyType)
            {
                healthComponents[i].ResetCheatOverrideForWave(waveNumber, enemyHealthScalePerWave);
            }
        }

        EnemyAttack[] attackComponents =
            FindObjectsByType<EnemyAttack>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < attackComponents.Length; i++)
        {
            if (GameCheatSettings.GetEnemyType(attackComponents[i]) == enemyType)
            {
                attackComponents[i].ResetCheatOverrideForWave(waveNumber, enemyDamageScalePerWave);
            }
        }

        PlayerMovement[] movementComponents =
            FindObjectsByType<PlayerMovement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < movementComponents.Length; i++)
        {
            if (GameCheatSettings.GetEnemyType(movementComponents[i]) == enemyType)
            {
                movementComponents[i].ResetCheatOverride();
            }
        }
    }

    public bool StartNextWaveNowForCheat()
    {
        if (!finishedSpawning || enemiesAlive > 0)
        {
            return false;
        }

        StopAllCoroutines();
        isChangingWave = false;
        waveNumber++;
        enemyCount += enemyIncreasePerWave;
        StartCoroutine(SpawnWave());
        return true;
    }

    public void StopSpawningForCheatClear()
    {
        StopAllCoroutines();
        finishedSpawning = true;
        isChangingWave = false;

        if (enemiesAlive == 0)
        {
            CheckWaveCompleted();
        }
    }

    /// <summary>
    /// Display names of every regular enemy prefab wired into this wave manager,
    /// so the cheat menu can list one spawn button per prefab.
    /// </summary>
    public string[] GetEnemyPrefabNamesForCheat()
    {
        return GetPrefabNames(enemyPrefab);
    }

    /// <summary>
    /// Display names of every boss prefab wired into this wave manager.
    /// </summary>
    public string[] GetBossPrefabNamesForCheat()
    {
        return GetPrefabNames(bossPrefabs);
    }

    private static string[] GetPrefabNames(GameObject[] prefabs)
    {
        if (prefabs == null)
        {
            return new string[0];
        }

        string[] names = new string[prefabs.Length];
        for (int i = 0; i < prefabs.Length; i++)
        {
            names[i] = prefabs[i] != null ? prefabs[i].name : "(missing)";
        }

        return names;
    }

    /// <summary>
    /// Spawns a specific regular enemy prefab by its index in <see cref="enemyPrefab"/>,
    /// applying wave scaling and counting it toward the active wave.
    /// </summary>
    public bool SpawnEnemyByIndexForCheat(int index)
    {
        if (enemySpawner == null || enemyPrefab == null ||
            index < 0 || index >= enemyPrefab.Length || enemyPrefab[index] == null)
        {
            return false;
        }

        GameObject spawnedEnemy = enemySpawner.SpawnEnemy(enemyPrefab[index]);
        if (spawnedEnemy == null)
        {
            return false;
        }

        ApplyWaveScaling(spawnedEnemy);
        enemiesSpawned++;
        enemiesAlive++;
        return true;
    }

    /// <summary>
    /// Spawns a specific boss prefab by its index in <see cref="bossPrefabs"/>,
    /// mirroring the boss-wave path (scaling, wave tracking and announcement).
    /// </summary>
    public bool SpawnBossByIndexForCheat(int index)
    {
        if (enemySpawner == null || bossPrefabs == null ||
            index < 0 || index >= bossPrefabs.Length || bossPrefabs[index] == null)
        {
            return false;
        }

        GameObject spawnedBoss = enemySpawner.SpawnEnemy(bossPrefabs[index]);
        if (spawnedBoss == null)
        {
            return false;
        }

        ApplyWaveScaling(spawnedBoss);
        enemiesSpawned++;
        enemiesAlive++;

        BossBase boss = spawnedBoss.GetComponentInChildren<BossBase>();
        string bossName = boss != null ? boss.BossDisplayName : null;
        BossWaveAnnouncement.ShowAnnouncement(bossName);
        return true;
    }

    public bool SpawnEnemyForCheat(EnemyCheatType enemyType)
    {
        if (enemySpawner == null || enemyPrefab == null)
        {
            return false;
        }

        GameObject selectedPrefab = null;
        string expectedName = enemyType == EnemyCheatType.Fast ? "Fast" : "Skeleton";

        for (int i = 0; i < enemyPrefab.Length; i++)
        {
            if (enemyPrefab[i] != null &&
                enemyPrefab[i].name.IndexOf(expectedName, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                selectedPrefab = enemyPrefab[i];
                break;
            }
        }

        if (selectedPrefab == null)
        {
            return false;
        }

        GameObject spawnedEnemy = enemySpawner.SpawnEnemy(selectedPrefab);
        if (spawnedEnemy == null)
        {
            return false;
        }

        ApplyWaveScaling(spawnedEnemy);
        enemiesSpawned++;
        enemiesAlive++;
        return true;
    }

    private void RescaleActiveEnemiesForCheat()
    {
        EnemyHealth[] healthComponents =
            FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < healthComponents.Length; i++)
        {
            healthComponents[i].ScaleForWave(waveNumber, enemyHealthScalePerWave);
        }

        EnemyAttack[] attackComponents =
            FindObjectsByType<EnemyAttack>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < attackComponents.Length; i++)
        {
            attackComponents[i].ScaleForWave(waveNumber, enemyDamageScalePerWave);
        }
    }

    private float GetCurrentSpawnDelay()
    {
        return Mathf.Max(minimumSpawnDelay, spawnDelay - (waveNumber * spawnDelayReductionPerWave));
    }

    private void ApplyWaveScaling(GameObject spawnedEnemy)
    {
        EnemyHealth enemyHealth = spawnedEnemy.GetComponentInChildren<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.ScaleForWave(waveNumber, enemyHealthScalePerWave);
        }

        EnemyAttack enemyAttack = spawnedEnemy.GetComponentInChildren<EnemyAttack>();
        if (enemyAttack != null)
        {
            enemyAttack.ScaleForWave(waveNumber, enemyDamageScalePerWave);
        }
    }

    private void ApplyPermanentStartingWave()
    {
        int configuredStartingWave = Mathf.Max(BaseWaveNumber, PermanentUpgradeManager.GetStartingWave());
        waveNumber = configuredStartingWave;
        enemyCount = startingEnemyCount + ((configuredStartingWave - BaseWaveNumber) * enemyIncreasePerWave);
    }
}
