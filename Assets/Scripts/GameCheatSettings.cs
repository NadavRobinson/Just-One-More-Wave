using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyCheatType
{
    Base,
    Fast,
    Skeleton
}

public struct DefenderCheatStats
{
    public int Damage;
    public float AttackDelay;
    public float AttackRange;
}

public struct EnemyCheatStats
{
    public int MaxHealth;
    public int Damage;
    public float AttackSpeedMultiplier;
    public float MoveSpeed;
}

public static class GameCheatSettings
{
    private static readonly Dictionary<DefenderType, DefenderCheatStats> DefenderOverrides =
        new Dictionary<DefenderType, DefenderCheatStats>();

    private static readonly Dictionary<EnemyCheatType, EnemyCheatStats> EnemyOverrides =
        new Dictionary<EnemyCheatType, EnemyCheatStats>();

    public static bool HasInfiniteCurrency { get; set; }
    public static bool IsCastleInvincible { get; set; }

    public static void SetDefenderOverride(
        DefenderType type,
        int damage,
        float attackDelay,
        float attackRange)
    {
        DefenderOverrides[type] = new DefenderCheatStats
        {
            Damage = Mathf.Max(1, damage),
            AttackDelay = Mathf.Max(0.05f, attackDelay),
            AttackRange = Mathf.Max(0.1f, attackRange)
        };
    }

    public static bool TryGetDefenderOverride(DefenderType type, out DefenderCheatStats stats)
    {
        return DefenderOverrides.TryGetValue(type, out stats);
    }

    public static void ClearDefenderOverride(DefenderType type)
    {
        DefenderOverrides.Remove(type);
    }

    public static void SetEnemyOverride(
        EnemyCheatType type,
        int maxHealth,
        int damage,
        float attackSpeedMultiplier,
        float moveSpeed)
    {
        EnemyOverrides[type] = new EnemyCheatStats
        {
            MaxHealth = Mathf.Max(1, maxHealth),
            Damage = Mathf.Max(0, damage),
            AttackSpeedMultiplier = Mathf.Max(0.05f, attackSpeedMultiplier),
            MoveSpeed = Mathf.Max(0f, moveSpeed)
        };
    }

    public static bool TryGetEnemyOverride(EnemyCheatType type, out EnemyCheatStats stats)
    {
        return EnemyOverrides.TryGetValue(type, out stats);
    }

    public static void ClearEnemyOverride(EnemyCheatType type)
    {
        EnemyOverrides.Remove(type);
    }

    public static void ResetAll()
    {
        DefenderOverrides.Clear();
        EnemyOverrides.Clear();
        HasInfiniteCurrency = false;
        IsCastleInvincible = false;
    }

    public static EnemyCheatType GetEnemyType(Component component)
    {
        if (component == null)
        {
            return EnemyCheatType.Base;
        }

        PlayerMovement movement = component.GetComponentInParent<PlayerMovement>();
        string objectName = movement != null ? movement.gameObject.name : component.gameObject.name;

        if (objectName.IndexOf("Fast", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return EnemyCheatType.Fast;
        }

        if (objectName.IndexOf("Skeleton", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return EnemyCheatType.Skeleton;
        }

        return EnemyCheatType.Base;
    }
}
