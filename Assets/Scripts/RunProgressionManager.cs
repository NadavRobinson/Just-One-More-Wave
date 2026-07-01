using UnityEngine;

public class RunProgressionManager : MonoBehaviour
{
    private const string TotalCurrencyKey = "TotalCurrency";
    private const string LastRunRewardKey = "LastRunReward";
    private const string LastWaveReachedKey = "LastWaveReached";
    private const float RewardPopupDuration = 6f;

    private static RunProgressionManager instance;

    private WaveManager waveManager;
    private float rewardPopupHideTime;
    private int lastRewardAmount;
    private int lastWaveReached;

    public static int TotalCurrency => PlayerPrefs.GetInt(TotalCurrencyKey, 0);
    public static int LastRunReward => PlayerPrefs.GetInt(LastRunRewardKey, 0);
    public static int LastWaveReached => PlayerPrefs.GetInt(LastWaveReachedKey, 0);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            instance.TryAttachWaveManager();
            return;
        }

        GameObject managerObject = new GameObject("RunProgressionManager");
        DontDestroyOnLoad(managerObject);
        instance = managerObject.AddComponent<RunProgressionManager>();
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
        LoadLastRunState();
        TryAttachWaveManager();
    }

    private void Update()
    {
        if (waveManager == null)
        {
            TryAttachWaveManager();
        }
    }

    private void OnGUI()
    {
        if (waveManager != null)
        {
            GUI.Box(new Rect(Screen.width - 190f, 15f, 175f, 42f), "Wave: " + waveManager.WaveNumber);
        }

        if (Time.unscaledTime <= rewardPopupHideTime)
        {
            string rewardMessage = "Run Over - Wave " + lastWaveReached +
                " | Earned: " + lastRewardAmount +
                " | Total: " + TotalCurrency;

            GUI.Box(new Rect(15f, 55f, 420f, 40f), rewardMessage);
        }
    }

    public static void RegisterRunEnded(int waveReached)
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        int rewardAmount = Mathf.Max(1, waveReached * 10);
        int totalCurrency = TotalCurrency + rewardAmount;

        PlayerPrefs.SetInt(TotalCurrencyKey, totalCurrency);
        PlayerPrefs.SetInt(LastRunRewardKey, rewardAmount);
        PlayerPrefs.SetInt(LastWaveReachedKey, waveReached);
        PlayerPrefs.Save();

        instance.lastRewardAmount = rewardAmount;
        instance.lastWaveReached = waveReached;
        instance.rewardPopupHideTime = Time.unscaledTime + RewardPopupDuration;

        Debug.Log("Run ended on wave " + waveReached + ". Earned " + rewardAmount + " currency. Total: " + totalCurrency);
    }

    private void LoadLastRunState()
    {
        lastRewardAmount = PlayerPrefs.GetInt(LastRunRewardKey, 0);
        lastWaveReached = PlayerPrefs.GetInt(LastWaveReachedKey, 0);
    }

    private void TryAttachWaveManager()
    {
        waveManager = FindAnyObjectByType<WaveManager>();
    }
}
