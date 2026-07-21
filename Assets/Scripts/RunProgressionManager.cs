using System.Collections.Generic;
using UnityEngine;

public class RunProgressionManager : MonoBehaviour
{
    private const string TotalCurrencyKey = "TotalCurrency";
    private const string LastRunRewardKey = "LastRunReward";
    private const string LastWaveReachedKey = "LastWaveReached";
    private const float RewardPopupDuration = 6f;
    private const float WaveRewardPopupDuration = 2.25f;
    private const float GoldPopupDuration = 1f;

    private static RunProgressionManager instance;

    private WaveManager waveManager;
    private float rewardPopupHideTime;
    private float waveRewardPopupHideTime;
    private int lastRewardAmount;
    private int lastWaveReached;
    private int currentRunGold;
    private int pendingWaveGold;
    private int lastCommittedWaveReward;
    private bool runActive;

    private readonly List<GoldPopupEntry> goldPopups = new List<GoldPopupEntry>();

    private sealed class GoldPopupEntry
    {
        public int Amount;
        public Vector3 WorldPosition;
        public float ExpireTime;
    }

    public static int TotalCurrency => PlayerPrefs.GetInt(TotalCurrencyKey, 0);
    public static int LastRunReward => PlayerPrefs.GetInt(LastRunRewardKey, 0);
    public static int LastWaveReached => PlayerPrefs.GetInt(LastWaveReachedKey, 0);
    public static int CurrentRunGold => instance != null ? instance.currentRunGold : 0;
    public static int PendingWaveGold => instance != null ? instance.pendingWaveGold : 0;

    public static bool TrySpendCurrency(int amount)
    {
        if (GameCheatSettings.HasInfiniteCurrency)
        {
            return true;
        }

        int safeAmount = Mathf.Max(0, amount);
        if (safeAmount <= 0)
        {
            return true;
        }

        int totalCurrency = TotalCurrency;
        if (totalCurrency < safeAmount)
        {
            return false;
        }

        PlayerPrefs.SetInt(TotalCurrencyKey, totalCurrency - safeAmount);
        PlayerPrefs.Save();
        return true;
    }

    public static void AddCurrency(int amount)
    {
        int safeAmount = Mathf.Max(0, amount);
        if (safeAmount <= 0)
        {
            return;
        }

        PlayerPrefs.SetInt(TotalCurrencyKey, TotalCurrency + safeAmount);
        PlayerPrefs.Save();
    }

    public static void SetTotalCurrency(int amount)
    {
        PlayerPrefs.SetInt(TotalCurrencyKey, Mathf.Max(0, amount));
        PlayerPrefs.Save();
    }

    public static void SetCurrentRunGold(int amount)
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        instance.currentRunGold = Mathf.Max(0, amount);
    }

    public static void SetPendingWaveGold(int amount)
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        instance.pendingWaveGold = Mathf.Max(0, amount);
    }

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

        for (int i = goldPopups.Count - 1; i >= 0; i--)
        {
            if (Time.unscaledTime > goldPopups[i].ExpireTime)
            {
                goldPopups.RemoveAt(i);
            }
        }
    }

    private void OnGUI()
    {
        if (waveManager != null)
        {
            string hudText = "Wave: " + waveManager.WaveNumber + "\nGold: " + currentRunGold;

            if (pendingWaveGold > 0)
            {
                hudText += "\nNext: +" + pendingWaveGold;
            }

            GUI.Box(new Rect(Screen.width - 200f, 15f, 185f, 68f), hudText);
        }

        if (Time.unscaledTime <= waveRewardPopupHideTime && lastCommittedWaveReward > 0)
        {
            GUI.Box(
                new Rect(Screen.width - 260f, 90f, 245f, 32f),
                "Wave Reward: +" + lastCommittedWaveReward + " | Gold: " + currentRunGold);
        }

        if (Time.unscaledTime <= rewardPopupHideTime)
        {
            string rewardMessage = "Run Over - Wave " + lastWaveReached +
                " | Earned: " + lastRewardAmount +
                " | Total: " + TotalCurrency;

            GUI.Box(new Rect(15f, 55f, 420f, 40f), rewardMessage);
        }

        DrawGoldPopups();
    }

    public static void BeginRun()
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        instance.currentRunGold = 0;
        instance.pendingWaveGold = 0;
        instance.lastCommittedWaveReward = 0;
        instance.waveRewardPopupHideTime = 0f;
        instance.rewardPopupHideTime = 0f;
        instance.runActive = true;
        instance.goldPopups.Clear();

        FreezeAbilityController.ResetForRun();
        CandyShowerAbilityController.ResetForRun();
        EmotionalDamageAbilityController.ResetForRun();
    }

    public static void RegisterEnemyDefeated(int rewardAmount, Vector3 worldPosition)
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        if (!instance.runActive)
        {
            return;
        }

        int clampedReward = Mathf.Max(0, rewardAmount);
        if (clampedReward <= 0)
        {
            return;
        }

        int adjustedReward = Mathf.Max(1, Mathf.RoundToInt(clampedReward * PermanentUpgradeManager.GetCurrencyMultiplier()));

        instance.pendingWaveGold += adjustedReward;
        instance.goldPopups.Add(new GoldPopupEntry
        {
            Amount = adjustedReward,
            WorldPosition = worldPosition,
            ExpireTime = Time.unscaledTime + GoldPopupDuration
        });
    }

    public static void CommitPendingWaveGold()
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        if (instance.pendingWaveGold <= 0)
        {
            instance.lastCommittedWaveReward = 0;
            return;
        }

        instance.currentRunGold += instance.pendingWaveGold;
        instance.lastCommittedWaveReward = instance.pendingWaveGold;
        instance.pendingWaveGold = 0;
        instance.waveRewardPopupHideTime = Time.unscaledTime + WaveRewardPopupDuration;
    }

    public static void RegisterRunEnded(int waveReached)
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        int waveBonus = Mathf.Max(1, waveReached * 10);
        int rewardAmount = Mathf.Max(1, Mathf.RoundToInt((instance.currentRunGold + waveBonus) * PermanentUpgradeManager.GetCurrencyMultiplier()));
        int totalCurrency = TotalCurrency + rewardAmount;

        PlayerPrefs.SetInt(TotalCurrencyKey, totalCurrency);
        PlayerPrefs.SetInt(LastRunRewardKey, rewardAmount);
        PlayerPrefs.SetInt(LastWaveReachedKey, waveReached);
        PlayerPrefs.Save();

        instance.lastRewardAmount = rewardAmount;
        instance.lastWaveReached = waveReached;
        instance.rewardPopupHideTime = Time.unscaledTime + RewardPopupDuration;
        instance.runActive = false;

        Debug.Log(
            "Run ended on wave " + waveReached +
            ". Earned " + rewardAmount +
            " currency (" + instance.currentRunGold +
            " gold + " + waveBonus +
            " wave bonus). Total: " + totalCurrency);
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

    private void DrawGoldPopups()
    {
        Camera activeCamera = Camera.main;
        if (activeCamera == null)
        {
            return;
        }

        Color previousColor = GUI.color;

        foreach (GoldPopupEntry popup in goldPopups)
        {
            float progress = Mathf.Clamp01(1f - ((popup.ExpireTime - Time.unscaledTime) / GoldPopupDuration));
            Vector3 worldPosition = popup.WorldPosition + (Vector3.up * progress * 0.8f);
            Vector3 screenPosition = activeCamera.WorldToScreenPoint(worldPosition);

            if (screenPosition.z <= 0f)
            {
                continue;
            }

            GUI.color = new Color(1f, 0.85f, 0.15f, 1f - (progress * 0.15f));
            Rect labelRect = new Rect(screenPosition.x - 28f, Screen.height - screenPosition.y - 12f, 70f, 24f);
            GUI.Label(labelRect, "+" + popup.Amount);
        }

        GUI.color = previousColor;
    }
}
