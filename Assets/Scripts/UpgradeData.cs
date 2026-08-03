using UnityEngine;

public enum UpgradeRarity
{
    Common,
    Rare,
    Epic,
    Legendary,
    Mystic
}

public enum UpgradeType
{
    DefenderDamage,
    DefenderRange,
    CastleMaxHealth,
    CastleHeal,
    DefenderAttackSpeed,
    FreezeAbilityUnlock,
    CandyShowerAbilityUnlock,
    SoldierDefenderRecruit,
    WarriorDefenderRecruit,
    WizardDefenderRecruit,
    BomberDefenderRecruit,
    EmotionalDamageAbilityUnlock,
    ArcherDefenderRecruit
}

[CreateAssetMenu(fileName = "NewUpgradeData", menuName = "Upgrades/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    [Header("Upgrade Info")]
    public string upgradeName;
    public string description;
    public Sprite icon;

    [Header("Upgrade Settings")]
    public UpgradeRarity rarity;
    public UpgradeType upgradeType;
    public float amount;
}
