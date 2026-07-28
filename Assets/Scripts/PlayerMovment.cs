using UnityEngine;

// Purpose: Moves the skeleton enemy until it collides with a wall, then stops and returns to idle.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 1f;

    [Header("Attack Animation Settings")]
    [SerializeField] private float attackSpeedMultiplier = 1f;

    // Purpose: Stores the Rigidbody2D attached to the enemy root object.
    private Rigidbody2D rb;

    // Purpose: Stores the Animator used to control idle/move animation states.
    private Animator animator;

    // Purpose: Prevents the enemy from continuing movement after hitting the wall.
    private bool isStop = false;
    private bool isFrozen;
    private float freezeEndTime;
    private float configuredMoveSpeed;
    private float configuredAttackSpeedMultiplier;

    private void Awake()
    {
        // Gets required components from the root character object.
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        configuredMoveSpeed = moveSpeed;
        configuredAttackSpeedMultiplier = attackSpeedMultiplier;

        EnemyCheatType enemyType = GameCheatSettings.GetEnemyType(this);
        if (GameCheatSettings.TryGetEnemyOverride(enemyType, out EnemyCheatStats cheatStats))
        {
            moveSpeed = cheatStats.MoveSpeed;
            attackSpeedMultiplier = cheatStats.AttackSpeedMultiplier;
        }
    }

    private void Update()
    {
        if (isFrozen && Time.time >= freezeEndTime)
        {
            SetFrozen(false);
        }

        // Updates the animation state based on whether the enemy is stopped.
        animator.SetBool("isMoving", !isStop && !isFrozen);
        animator.SetBool("isAttacking", isStop && !isFrozen);
        animator.speed = isFrozen ? 0f : (isStop ? attackSpeedMultiplier : 1f);
    }

    private void FixedUpdate()
    {
        // Stops applying movement after the enemy hits the wall.
        if (isStop || isFrozen)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        // Moves the enemy to the right.
        rb.linearVelocity = new Vector2(moveSpeed, rb.linearVelocity.y);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Stops the enemy when it collides with an object tagged as Wall.
        if (collision.gameObject.CompareTag("Wall"))
        {
            isStop = true;

            // Stops horizontal movement while preserving vertical velocity if needed.
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            // Immediately tells the Animator to return to idle.
            animator.SetBool("isMoving", false);
        }
    }

    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = Mathf.Max(0f, value);
    }

    public float AttackSpeedMultiplier
    {
        get => attackSpeedMultiplier;
        set => attackSpeedMultiplier = Mathf.Max(0.05f, value);
    }

    public void ResetCheatOverride()
    {
        moveSpeed = configuredMoveSpeed;
        attackSpeedMultiplier = configuredAttackSpeedMultiplier;
    }

    public void ApplyFreeze(float duration)
    {
        if (duration <= 0f)
        {
            return;
        }

        freezeEndTime = Mathf.Max(freezeEndTime, Time.time + duration);
        SetFrozen(true);
    }

    private void SetFrozen(bool frozen)
    {
        isFrozen = frozen;

        if (rb != null && frozen)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        if (animator != null)
        {
            animator.speed = frozen ? 0f : (isStop ? attackSpeedMultiplier : 1f);
        }
    }
}
