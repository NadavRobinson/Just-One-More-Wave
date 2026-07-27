using UnityEngine;

/// <summary>
/// Marker component for boss enemies. Used by support/trample logic to exclude bosses.
/// </summary>
public class BossBase : MonoBehaviour
{
    [Header("Boss Identity")]
    [SerializeField] private string bossDisplayName = "Boss";

    public string BossDisplayName => bossDisplayName;
}
