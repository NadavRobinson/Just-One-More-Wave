using System.Collections.Generic;
using UnityEngine;

public enum PermanentUpgradeId
{
    ShopUnlock,
    CastleHealthI,
    CastleHealthII,
    CastleHealthIII,
    ArcherDamageI,
    ArcherDamageII,
    ArcherRangeI,
    ArcherRangeII,
    MoneyBonusI,
    MoneyBonusII,
    MoneyBonusIII,
    FreezeCooldownI,
    FreezeCooldownII,
    FreezeDamageI,
    FreezeDamageII,
    WaveStart,
    SoldierDefender,
    WarriorDefender,
    WizardDefender,
    BomberDefender,
    ArcherDefender
}

public sealed class PermanentUpgradeDefinition
{
    public PermanentUpgradeDefinition(
        PermanentUpgradeId id,
        string name,
        string description,
        int cost,
        int tier,
        Vector2 anchoredPosition,
        PermanentUpgradeId? prerequisite = null,
        bool isRepeatable = false,
        DefenderType? requiredDefenderDiscovery = null)
    {
        Id = id;
        Name = name;
        Description = description;
        Cost = cost;
        Tier = tier;
        AnchoredPosition = anchoredPosition;
        Prerequisite = prerequisite;
        IsRepeatable = isRepeatable;
        RequiredDefenderDiscovery = requiredDefenderDiscovery;
    }

    public PermanentUpgradeId Id { get; }
    public string Name { get; }
    public string Description { get; }
    public int Cost { get; }
    public int Tier { get; }
    public Vector2 AnchoredPosition { get; }
    public PermanentUpgradeId? Prerequisite { get; }
    public bool IsRepeatable { get; }
    public DefenderType? RequiredDefenderDiscovery { get; }
}

public static class PermanentUpgradeManager
{
    private const string UpgradePrefix = "PermanentUpgrade_";

    private static readonly PermanentUpgradeDefinition[] Definitions =
    {
        new PermanentUpgradeDefinition(PermanentUpgradeId.ShopUnlock, "Guild Charter", "Unlock the permanent upgrade tree.", 500, 0, new Vector2(0f, 100f)),

        new PermanentUpgradeDefinition(PermanentUpgradeId.CastleHealthI, "Walls I", "+20 castle starting health.", 150, 1, new Vector2(-390f, -10f), PermanentUpgradeId.ShopUnlock),
        new PermanentUpgradeDefinition(PermanentUpgradeId.CastleHealthII, "Walls II", "+25 castle starting health.", 325, 2, new Vector2(-390f, -100f), PermanentUpgradeId.CastleHealthI),
        new PermanentUpgradeDefinition(PermanentUpgradeId.CastleHealthIII, "Masonry", "+35 castle starting health.", 550, 3, new Vector2(-390f, -190f), PermanentUpgradeId.CastleHealthII),

        new PermanentUpgradeDefinition(PermanentUpgradeId.ArcherDamageI, "Arrows I", "+1 archer damage.", 175, 1, new Vector2(-130f, -10f), PermanentUpgradeId.ShopUnlock),
        new PermanentUpgradeDefinition(PermanentUpgradeId.ArcherDamageII, "Arrows II", "+2 archer damage.", 350, 2, new Vector2(-130f, -100f), PermanentUpgradeId.ArcherDamageI),
        new PermanentUpgradeDefinition(PermanentUpgradeId.ArcherRangeI, "Eagle Eye I", "+0.35 archer range.", 250, 3, new Vector2(-130f, -190f), PermanentUpgradeId.ArcherDamageII),
        new PermanentUpgradeDefinition(PermanentUpgradeId.ArcherRangeII, "Eagle Eye II", "+0.55 archer range.", 475, 4, new Vector2(-130f, -280f), PermanentUpgradeId.ArcherRangeI),

        new PermanentUpgradeDefinition(PermanentUpgradeId.MoneyBonusI, "Coin I", "+10% more gold and reward money.", 200, 1, new Vector2(130f, -10f), PermanentUpgradeId.ShopUnlock),
        new PermanentUpgradeDefinition(PermanentUpgradeId.MoneyBonusII, "Coin II", "+15% more gold and reward money.", 375, 2, new Vector2(130f, -100f), PermanentUpgradeId.MoneyBonusI),
        new PermanentUpgradeDefinition(PermanentUpgradeId.MoneyBonusIII, "Treasury", "+20% more gold and reward money.", 650, 3, new Vector2(130f, -190f), PermanentUpgradeId.MoneyBonusII),

        new PermanentUpgradeDefinition(PermanentUpgradeId.FreezeCooldownI, "Cryomancy I", "-2s freeze cooldown.", 275, 1, new Vector2(390f, -10f), PermanentUpgradeId.ShopUnlock),
        new PermanentUpgradeDefinition(PermanentUpgradeId.FreezeCooldownII, "Cryomancy II", "-3s freeze cooldown.", 475, 2, new Vector2(390f, -100f), PermanentUpgradeId.FreezeCooldownI),
        new PermanentUpgradeDefinition(PermanentUpgradeId.FreezeDamageI, "Frostbite I", "Freeze deals 1 damage per second.", 500, 3, new Vector2(390f, -190f), PermanentUpgradeId.FreezeCooldownII),
        new PermanentUpgradeDefinition(PermanentUpgradeId.FreezeDamageII, "Frostbite II", "Freeze deals 2 damage per second.", 725, 4, new Vector2(390f, -280f), PermanentUpgradeId.FreezeDamageI),

        new PermanentUpgradeDefinition(PermanentUpgradeId.ArcherDefender, "Archer", "Permanently adds the Archer to your castle party.", 450, 1, new Vector2(-540f, -370f), PermanentUpgradeId.ShopUnlock, false, DefenderType.Archer),
        new PermanentUpgradeDefinition(PermanentUpgradeId.SoldierDefender, "Soldier", "Permanently adds the Soldier to your castle party.", 600, 2, new Vector2(-324f, -370f), PermanentUpgradeId.ShopUnlock, false, DefenderType.Soldier),
        new PermanentUpgradeDefinition(PermanentUpgradeId.WarriorDefender, "Warrior", "Permanently adds the Warrior to your castle party.", 850, 3, new Vector2(-108f, -370f), PermanentUpgradeId.ShopUnlock, false, DefenderType.Warrior),
        new PermanentUpgradeDefinition(PermanentUpgradeId.WizardDefender, "Wizard", "Permanently adds the Wizard to your castle party.", 1100, 4, new Vector2(108f, -370f), PermanentUpgradeId.ShopUnlock, false, DefenderType.Wizard),
        new PermanentUpgradeDefinition(PermanentUpgradeId.BomberDefender, "Bomber", "Permanently adds the Bomber to your castle party.", 1350, 5, new Vector2(324f, -370f), PermanentUpgradeId.ShopUnlock, false, DefenderType.Bomber),

        new PermanentUpgradeDefinition(PermanentUpgradeId.WaveStart, "Pathfinder", "Each purchase starts the next run one wave later.", 10000, 1, new Vector2(540f, -370f), PermanentUpgradeId.ShopUnlock, true)
    };

    private static readonly Dictionary<PermanentUpgradeId, PermanentUpgradeDefinition> DefinitionMap =
        BuildDefinitionMap();

    public static IReadOnlyList<PermanentUpgradeDefinition> AllDefinitions => Definitions;

    public static bool IsShopTreeUnlocked => GetLevel(PermanentUpgradeId.ShopUnlock) > 0;

    public static PermanentUpgradeDefinition GetDefinition(PermanentUpgradeId id)
    {
        return DefinitionMap[id];
    }

    public static int GetLevel(PermanentUpgradeId id)
    {
        return PlayerPrefs.GetInt(GetKey(id), 0);
    }

    public static bool IsOwned(PermanentUpgradeId id)
    {
        return GetLevel(id) > 0;
    }

    public static bool IsUnlockedForPurchase(PermanentUpgradeId id)
    {
        PermanentUpgradeDefinition definition = GetDefinition(id);
        if (definition.RequiredDefenderDiscovery.HasValue &&
            !DefenderRosterManager.HasDiscoveredCard(definition.RequiredDefenderDiscovery.Value))
        {
            return false;
        }

        if (definition.Prerequisite == null)
        {
            return true;
        }

        return IsOwned(definition.Prerequisite.Value);
    }

    public static bool CanPurchase(PermanentUpgradeId id)
    {
        PermanentUpgradeDefinition definition = GetDefinition(id);
        if (!definition.IsRepeatable && IsOwned(id))
        {
            return false;
        }

        if (!IsUnlockedForPurchase(id))
        {
            return false;
        }

        if (GameCheatSettings.HasInfiniteCurrency)
        {
            return true;
        }

        return RunProgressionManager.TotalCurrency >= GetCurrentCost(id);
    }

    public static bool TryPurchase(PermanentUpgradeId id)
    {
        if (!CanPurchase(id))
        {
            return false;
        }

        int currentCost = GetCurrentCost(id);
        if (!RunProgressionManager.TrySpendCurrency(currentCost))
        {
            return false;
        }

        PlayerPrefs.SetInt(GetKey(id), GetLevel(id) + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void SetOwnedForCheat(PermanentUpgradeId id, bool owned)
    {
        PermanentUpgradeDefinition definition = GetDefinition(id);
        if (definition.IsRepeatable)
        {
            Debug.LogWarning("Cheat ownership toggle does not support repeatable upgrade " + id + ".");
            return;
        }

        if (owned)
        {
            PlayerPrefs.SetInt(GetKey(id), Mathf.Max(1, GetLevel(id)));
        }
        else
        {
            PlayerPrefs.DeleteKey(GetKey(id));
        }

        PlayerPrefs.Save();
    }

    public static int GetCurrentCost(PermanentUpgradeId id)
    {
        PermanentUpgradeDefinition definition = GetDefinition(id);
        if (id != PermanentUpgradeId.WaveStart)
        {
            return definition.Cost;
        }

        int level = GetLevel(id);
        if (level <= 0)
        {
            return definition.Cost;
        }

        return definition.Cost + (level * 5000);
    }

    public static int GetCastleStartHealthBonus()
    {
        int bonus = 0;

        if (IsOwned(PermanentUpgradeId.CastleHealthI))
        {
            bonus += 20;
        }

        if (IsOwned(PermanentUpgradeId.CastleHealthII))
        {
            bonus += 25;
        }

        if (IsOwned(PermanentUpgradeId.CastleHealthIII))
        {
            bonus += 35;
        }

        return bonus;
    }

    public static int GetArcherDamageBonus()
    {
        int bonus = 0;

        if (IsOwned(PermanentUpgradeId.ArcherDamageI))
        {
            bonus += 1;
        }

        if (IsOwned(PermanentUpgradeId.ArcherDamageII))
        {
            bonus += 2;
        }

        return bonus;
    }

    public static float GetArcherRangeBonus()
    {
        float bonus = 0f;

        if (IsOwned(PermanentUpgradeId.ArcherRangeI))
        {
            bonus += 0.35f;
        }

        if (IsOwned(PermanentUpgradeId.ArcherRangeII))
        {
            bonus += 0.55f;
        }

        return bonus;
    }

    public static float GetCurrencyMultiplier()
    {
        float multiplier = 1f;

        if (IsOwned(PermanentUpgradeId.MoneyBonusI))
        {
            multiplier += 0.10f;
        }

        if (IsOwned(PermanentUpgradeId.MoneyBonusII))
        {
            multiplier += 0.15f;
        }

        if (IsOwned(PermanentUpgradeId.MoneyBonusIII))
        {
            multiplier += 0.20f;
        }

        return multiplier;
    }

    public static float GetFreezeCooldownReduction()
    {
        float reduction = 0f;

        if (IsOwned(PermanentUpgradeId.FreezeCooldownI))
        {
            reduction += 2f;
        }

        if (IsOwned(PermanentUpgradeId.FreezeCooldownII))
        {
            reduction += 3f;
        }

        return reduction;
    }

    public static int GetFreezeDamagePerSecond()
    {
        int damage = 0;

        if (IsOwned(PermanentUpgradeId.FreezeDamageI))
        {
            damage += 1;
        }

        if (IsOwned(PermanentUpgradeId.FreezeDamageII))
        {
            damage += 2;
        }

        return damage;
    }

    public static int GetStartingWave()
    {
        return 1 + GetLevel(PermanentUpgradeId.WaveStart);
    }

    public static int GetRefundValue()
    {
        int totalRefund = 0;

        for (int i = 0; i < Definitions.Length; i++)
        {
            PermanentUpgradeDefinition definition = Definitions[i];
            int level = GetLevel(definition.Id);
            if (level <= 0)
            {
                continue;
            }

            if (!definition.IsRepeatable)
            {
                totalRefund += definition.Cost;
                continue;
            }

            for (int purchaseIndex = 0; purchaseIndex < level; purchaseIndex++)
            {
                totalRefund += definition.Cost + (purchaseIndex * 5000);
            }
        }

        return totalRefund;
    }

    public static int RefundAndResetAll()
    {
        int refund = GetRefundValue();
        if (refund > 0)
        {
            RunProgressionManager.AddCurrency(refund);
        }

        for (int i = 0; i < Definitions.Length; i++)
        {
            PlayerPrefs.DeleteKey(GetKey(Definitions[i].Id));
        }

        PlayerPrefs.Save();
        return refund;
    }

    private static string GetKey(PermanentUpgradeId id)
    {
        return UpgradePrefix + id;
    }

    private static Dictionary<PermanentUpgradeId, PermanentUpgradeDefinition> BuildDefinitionMap()
    {
        Dictionary<PermanentUpgradeId, PermanentUpgradeDefinition> map =
            new Dictionary<PermanentUpgradeId, PermanentUpgradeDefinition>();

        for (int i = 0; i < Definitions.Length; i++)
        {
            map[Definitions[i].Id] = Definitions[i];
        }

        return map;
    }
}
