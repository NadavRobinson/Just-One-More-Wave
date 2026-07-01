using System.Collections.Generic;
using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    [System.Serializable]
    private struct RarityWeight
    {
        public UpgradeRarity rarity;
        public int weight;
    }

    [Header("Upgrade Pool")]
    [SerializeField] private UpgradeData[] allUpgrades;

    [Header("Selection Settings")]
    [SerializeField] private int cardsToShow = 3;

    [Header("Rarity Weights")]
    [SerializeField] private RarityWeight[] rarityWeights =
    {
        new RarityWeight { rarity = UpgradeRarity.Common, weight = 60 },
        new RarityWeight { rarity = UpgradeRarity.Rare, weight = 25 },
        new RarityWeight { rarity = UpgradeRarity.Epic, weight = 10 },
        new RarityWeight { rarity = UpgradeRarity.Legendary, weight = 5 }
    };

    [Header("Upgrade Targets")]
    [SerializeField] private DefenderAttack defenderAttack;

    [Header("UI References")]
    [SerializeField] private Transform upgradePanel;

    [Header("Wave Reference")]
    [SerializeField] private WaveManager waveManager;

    [SerializeField] private CastleHealth castleHealth;

    private UpgradeCardUI[] cardSlots;
    private bool hasSelectedUpgrade;

    private void Awake()
    {
        // Stop safely if the upgrade panel was not assigned.
        if (upgradePanel == null)
        {
            Debug.LogWarning("UpgradeManager is missing UpgradePanel reference.");
            return;
        }

        // Find all card UI scripts under the upgrade panel.
        cardSlots = upgradePanel.GetComponentsInChildren<UpgradeCardUI>(true);

        // Give each card a reference back to this manager.
        for (int i = 0; i < cardSlots.Length; i++)
        {
            cardSlots[i].SetManager(this);
        }
    }

    private void Start()
    {
        // Hide upgrade panel when the game starts.
        upgradePanel.gameObject.SetActive(false);
    }

    public void ShowUpgradeChoices()
    {
        // Allow the player to select one card again.
        hasSelectedUpgrade = false;

        // Show the upgrade card panel.
        upgradePanel.gameObject.SetActive(true);

        // Stop safely if no upgrades were assigned.
        if (allUpgrades == null || allUpgrades.Length == 0)
        {
            Debug.LogWarning("UpgradeManager has no upgrades assigned.");
            return;
        }

        // Stop safely if no card UI slots were found.
        if (cardSlots == null || cardSlots.Length == 0)
        {
            Debug.LogWarning("UpgradeManager has no card slots assigned.");
            return;
        }

        // Create a temporary list so each upgrade can only appear once.
        List<UpgradeData> availableUpgrades = new List<UpgradeData>(allUpgrades);

        // Pick only as many cards as we can actually display.
        int amountToPick = Mathf.Min(cardsToShow, availableUpgrades.Count, cardSlots.Length);

        Debug.Log("Showing upgrade choices:");

        for (int i = 0; i < amountToPick; i++)
        {
            UpgradeData selectedUpgrade = GetWeightedRandomUpgrade(availableUpgrades);

            if (selectedUpgrade == null)
            {
                Debug.LogWarning("UpgradeManager could not find a valid upgrade to show.");
                break;
            }

            // Remove it so it cannot appear twice in the same selection.
            availableUpgrades.Remove(selectedUpgrade);

            // Send the selected upgrade to the matching card.
            cardSlots[i].SetUpgrade(selectedUpgrade);

            Debug.Log("Card " + (i + 1) + ": " + selectedUpgrade.upgradeName);
        }
    }

    public void OnUpgradeSelected(UpgradeData selectedUpgrade)
    {
        // Prevent the player from selecting more than one card.
        if (hasSelectedUpgrade)
        {
            return;
        }

        hasSelectedUpgrade = true;

        // Stop safely if the selected upgrade is missing.
        if (selectedUpgrade == null)
        {
            Debug.LogWarning("Selected upgrade is null.");
            return;
        }

        Debug.Log("Selected upgrade: " + selectedUpgrade.upgradeName);

        // Apply the selected upgrade based on its type.
        switch (selectedUpgrade.upgradeType)
        {
            case UpgradeType.DefenderDamage:
                if (defenderAttack == null)
                {
                    Debug.LogWarning("UpgradeManager is missing DefenderAttack reference.");
                    return;
                }

                defenderAttack.IncreaseDamage(selectedUpgrade.amount);
                break;

            case UpgradeType.DefenderRange:
                if (defenderAttack == null)
                {
                    Debug.LogWarning("UpgradeManager is missing DefenderAttack reference.");
                    return;
                }

                defenderAttack.IncreaseRange(selectedUpgrade.amount);
                break;

            case UpgradeType.CastleMaxHealth:
                if (castleHealth == null)
                {
                    Debug.LogWarning("UpgradeManager is missing CastleHealth reference.");
                    return;
                }

                castleHealth.IncreaseMaxHealth(selectedUpgrade.amount);
                break;

            case UpgradeType.CastleHeal:
                if (castleHealth == null)
                {
                    Debug.LogWarning("UpgradeManager is missing CastleHealth reference.");
                    return;
                }

                castleHealth.Heal(selectedUpgrade.amount);
                break;

            case UpgradeType.DefenderAttackSpeed:
                if (defenderAttack == null)
                {
                    Debug.LogWarning("UpgradeManager is missing DefenderAttack reference.");
                    return;
                }

                defenderAttack.ReduceAttackDelay(selectedUpgrade.amount);
                break;
            default:
                Debug.Log("Upgrade type not implemented yet: " + selectedUpgrade.upgradeType);
                break;
        }

        // Hide the upgrade panel after one card is selected.
        upgradePanel.gameObject.SetActive(false);

        // Continue to the next wave after the upgrade selection.
        if (waveManager == null)
        {
            Debug.LogWarning("UpgradeManager is missing WaveManager reference.");
            return;
        }

        StartCoroutine(waveManager.StartNextWaveAfterDelay());
    }

    public int CardsToShow
    {
        get => cardsToShow;
        set => cardsToShow = Mathf.Max(1, value);
    }

    private UpgradeData GetWeightedRandomUpgrade(List<UpgradeData> availableUpgrades)
    {
        if (availableUpgrades == null || availableUpgrades.Count == 0)
        {
            return null;
        }

        int totalWeight = 0;

        for (int i = 0; i < availableUpgrades.Count; i++)
        {
            totalWeight += GetWeightForRarity(availableUpgrades[i].rarity);
        }

        if (totalWeight <= 0)
        {
            return availableUpgrades[Random.Range(0, availableUpgrades.Count)];
        }

        int randomRoll = Random.Range(0, totalWeight);
        int currentWeight = 0;

        for (int i = 0; i < availableUpgrades.Count; i++)
        {
            currentWeight += GetWeightForRarity(availableUpgrades[i].rarity);

            if (randomRoll < currentWeight)
            {
                return availableUpgrades[i];
            }
        }

        return availableUpgrades[availableUpgrades.Count - 1];
    }

    private int GetWeightForRarity(UpgradeRarity rarity)
    {
        for (int i = 0; i < rarityWeights.Length; i++)
        {
            if (rarityWeights[i].rarity == rarity)
            {
                return Mathf.Max(0, rarityWeights[i].weight);
            }
        }

        return 0;
    }
}
