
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
        // Spawn enemies one by one.
        for (int i = 0; i < enemyCount; i++)
        {
            // Spawn one enemy through the EnemySpawner.
            if (waveNumber == 1) availableEnemyTypes = 1;
            else if (waveNumber >= 2) availableEnemyTypes = 2;
            if (availableEnemyTypes > enemyPrefab.Length) availableEnemyTypes = enemyPrefab.Length;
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
            Debug.LogWarning("WaveManager is missing UpgradeManager after completing a wave.");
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
