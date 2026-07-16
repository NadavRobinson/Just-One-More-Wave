using UnityEngine;

public class FreezeAbilityController : MonoBehaviour
{
    private const float FreezeDuration = 3f;
    private const float BaseFreezeCooldown = 15f;

    private static FreezeAbilityController instance;

    private float nextReadyTime;
    private bool isUnlockedForRun;

    public static bool IsUnlockedForRun => instance != null && instance.isUnlockedForRun;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        GameObject controllerObject = new GameObject("FreezeAbilityController");
        DontDestroyOnLoad(controllerObject);
        instance = controllerObject.AddComponent<FreezeAbilityController>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (!isUnlockedForRun)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Q))
        {
            TryActivate();
        }
    }

    private void OnGUI()
    {
        if (!isUnlockedForRun)
        {
            return;
        }

        Rect area = new Rect(Screen.width - 200f, 130f, 185f, 58f);
        string buttonLabel = IsReady
            ? "Freeze [Q]\nReady"
            : "Freeze [Q]\nCooldown: " + Mathf.CeilToInt(nextReadyTime - Time.time) + "s";

        GUI.Box(area, string.Empty);

        if (GUI.Button(new Rect(area.x + 8f, area.y + 8f, area.width - 16f, area.height - 16f), buttonLabel))
        {
            TryActivate();
        }
    }

    public static void UnlockForRun()
    {
        EnsureInstance();
        instance.isUnlockedForRun = true;
        instance.nextReadyTime = 0f;
    }

    public static void ResetForRun()
    {
        EnsureInstance();
        instance.isUnlockedForRun = false;
        instance.nextReadyTime = 0f;
    }

    private bool IsReady => Time.time >= nextReadyTime;

    private void TryActivate()
    {
        if (!IsReady)
        {
            return;
        }

        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && !enemies[i].IsDead)
            {
                enemies[i].ApplyFreeze(FreezeDuration);
            }
        }

        nextReadyTime = Time.time + GetCurrentCooldown();
        Debug.Log("Freeze ability activated for " + enemies.Length + " enemies.");
    }

    private float GetCurrentCooldown()
    {
        return Mathf.Max(4f, BaseFreezeCooldown - PermanentUpgradeManager.GetFreezeCooldownReduction());
    }
}
