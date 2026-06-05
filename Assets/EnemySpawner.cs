using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class EnemySpawner : MonoBehaviour
{
    private BoxCollider2D spawnArea;
    [SerializeField] private Transform enemyParent;
    private void Awake()
    {
        // Cache the spawn area collider once when the object is created.
        spawnArea = GetComponent<BoxCollider2D>();
    }

    public GameObject SpawnEnemy(GameObject enemyPrefab)
    {
        // Stop safely if the WaveManager did not provide an enemy prefab.
        if (enemyPrefab == null)
        {
            Debug.LogWarning("EnemySpawner received a null enemy prefab.");
            return null;
        }

        // Get the world-space bounds of the spawn area.
        Bounds bounds = spawnArea.bounds;

        // Pick a random position inside the spawn area.
        float x = Random.Range(bounds.min.x, bounds.max.x);
        float y = Random.Range(bounds.min.y, bounds.max.y);

        // Spawn the provided enemy prefab at the selected position.
        GameObject enemy = Instantiate(
            enemyPrefab,
            new Vector2(x, y),
            Quaternion.identity
        );
        if (enemyParent != null)
        {
            enemy.transform.SetParent(enemyParent, true);
        }

        // Return the spawned enemy so WaveManager can track it later.
        return enemy;
    }


    
}