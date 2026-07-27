/// <summary>
/// Distinguishes tower projectiles from spells/abilities so enemies can react differently.
/// </summary>
public enum DamageSourceType
{
    /// <summary>Main tower / player projectiles.</summary>
    Tower,

    /// <summary>Spells and abilities (e.g. freeze DoT). Can bypass shields.</summary>
    Spell,

    /// <summary>Unblockable damage (trample, cheats, etc.).</summary>
    True
}
