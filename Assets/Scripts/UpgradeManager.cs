using System.Collections.Generic;
using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    [Header("Upgrade Pool")]
    [SerializeField] private UpgradeData[] allUpgrades;


    [Header("Selection Settings")]
    [SerializeField] private int cardsToShow = 3;

    [Header("Upgrade Targets")]
    [SerializeField] private DefenderAttack defenderAttack;

    [SerializeField] private Transform upgradePanel;
    private UpgradeCardUI[] cardSlots;

    [SerializeField] private WaveManager waveManager;

    private bool hasSelectedUpgrade;

    private void Awake()
    {
        if (upgradePanel == null)
        {
            Debug.LogWarning("UpgradeManager is missing UpgradePanel reference.");
            return;
        }

        cardSlots = upgradePanel.GetComponentsInChildren<UpgradeCardUI>(true);

        for (int i = 0; i < cardSlots.Length; i++)
        {
            cardSlots[i].SetManager(this);
        }
    }

    private void Start()
    {
        // Temporary test: show upgrade cards when the game starts.
        upgradePanel.gameObject.SetActive(false);
    }

    public void ShowUpgradeChoices()
    {
        hasSelectedUpgrade = false;
        upgradePanel.gameObject.SetActive(true);

        // Stop safely if no upgrades were assigned.
        if (allUpgrades == null || allUpgrades.Length == 0)
        {
            Debug.LogWarning("UpgradeManager has no upgrades assigned.");
            return;
        }

            // Stop safely if no card UI slots were assigned.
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
            // Pick a random upgrade.
            int randomIndex = Random.Range(0, availableUpgrades.Count);
            UpgradeData selectedUpgrade = availableUpgrades[randomIndex];

            // Remove it so it cannot appear twice in the same selection.
            availableUpgrades.RemoveAt(randomIndex);

            // Send the selected upgrade to the matching card.
            cardSlots[i].SetUpgrade(selectedUpgrade);

            Debug.Log("Card " + (i + 1) + ": " + selectedUpgrade.upgradeName);
        }
    }

    public void OnUpgradeSelected(UpgradeData selectedUpgrade)
    {
        if (hasSelectedUpgrade)
        {
            return;
        }

        hasSelectedUpgrade = true;

        if (selectedUpgrade == null)
        {
            Debug.LogWarning("Selected upgrade is null.");
            return;
        }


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

            default:
                Debug.Log("Upgrade type not implemented yet: " + selectedUpgrade.upgradeType);
                break;
        }
        upgradePanel.gameObject.SetActive(false);
        StartCoroutine(waveManager.StartNextWaveAfterDelay());
    }
}