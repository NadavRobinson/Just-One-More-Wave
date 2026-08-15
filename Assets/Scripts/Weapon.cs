using UnityEngine;

public abstract class Weapon : MonoBehaviour
{
    // Every weapon (Bow, Gun, etc.) must have a Shoot function.
    // We pass the target world point (where the crosshair is) rather than a
    // pre-computed direction so each weapon can aim from its own fire point.
    public abstract void Shoot(Vector3 targetPoint);
}
