using TMPro;
using UnityEngine;

public sealed class GameplayHudView : MonoBehaviour
{
    private const float ReferenceAspect = 16f / 9f;

    [SerializeField] private RectTransform gameplaySafeArea;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private TextMeshProUGUI waveText;
    [SerializeField] private TextMeshProUGUI goldText;
    [SerializeField] private GameObject waveRewardNotification;
    [SerializeField] private TextMeshProUGUI waveRewardText;

    private int displayedWave = int.MinValue;
    private int displayedGold = int.MinValue;
    private int lastScreenWidth;
    private int lastScreenHeight;

    private void Awake()
    {
        UpdateGameplaySafeArea();
    }

    private void Update()
    {
        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
        {
            UpdateGameplaySafeArea();
        }

        if (waveManager == null)
        {
            waveManager = FindAnyObjectByType<WaveManager>();
        }

        int wave = waveManager != null ? waveManager.WaveNumber : 1;
        int gold = RunProgressionManager.LiveRunGold;

        if (waveText != null && displayedWave != wave)
        {
            displayedWave = wave;
            waveText.text = "Wave: " + wave;
        }

        if (goldText != null && displayedGold != gold)
        {
            displayedGold = gold;
            goldText.text = "Gold: " + gold;
        }

        bool showWaveReward = RunProgressionManager.IsWaveRewardNotificationVisible;
        if (waveRewardNotification != null && waveRewardNotification.activeSelf != showWaveReward)
        {
            waveRewardNotification.SetActive(showWaveReward);
        }

        if (showWaveReward && waveRewardText != null)
        {
            waveRewardText.text = RunProgressionManager.WaveRewardNotificationText;
        }
    }

    private void UpdateGameplaySafeArea()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        if (gameplaySafeArea == null || lastScreenWidth <= 0 || lastScreenHeight <= 0)
        {
            return;
        }

        float screenAspect = (float)lastScreenWidth / lastScreenHeight;
        Vector2 anchorMin = Vector2.zero;
        Vector2 anchorMax = Vector2.one;

        if (screenAspect > ReferenceAspect)
        {
            float normalizedWidth = ReferenceAspect / screenAspect;
            anchorMin.x = (1f - normalizedWidth) * 0.5f;
            anchorMax.x = 1f - anchorMin.x;
        }
        else if (screenAspect < ReferenceAspect)
        {
            float normalizedHeight = screenAspect / ReferenceAspect;
            anchorMin.y = (1f - normalizedHeight) * 0.5f;
            anchorMax.y = 1f - anchorMin.y;
        }

        gameplaySafeArea.anchorMin = anchorMin;
        gameplaySafeArea.anchorMax = anchorMax;
        gameplaySafeArea.anchoredPosition = Vector2.zero;
        gameplaySafeArea.sizeDelta = Vector2.zero;
    }
}
