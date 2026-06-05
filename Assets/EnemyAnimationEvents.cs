using UnityEngine;

public class EnemyAnimationEvents : MonoBehaviour
{
    private EnemyAttack enemyAttack;

    private void Awake()
    {
        // Find the EnemyAttack script on this enemy or one of its child objects.
        enemyAttack = GetComponentInChildren<EnemyAttack>();

        // Warn us if the attack script was not found.
        if (enemyAttack == null)
        {
            Debug.LogWarning("EnemyAttack script was not found in this enemy object.");
        }
    }

    public void AttackAnimationTrigger()
    {
        // This method is called by the animation event at the hit frame.

        // Stop safely if EnemyAttack was not found.
        if (enemyAttack == null)
        {
            return;
        }

        // Tell EnemyAttack to apply damage at this exact animation frame.
        enemyAttack.AttackFromAnimationEvent();
    }
}