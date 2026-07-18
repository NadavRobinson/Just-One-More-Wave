using UnityEngine;

public abstract class Weapon : MonoBehaviour
{
    // Every weapon (Bow, Gun, etc.) must have a Shoot function
    public abstract void Shoot(Vector3 fireDirection);
}
