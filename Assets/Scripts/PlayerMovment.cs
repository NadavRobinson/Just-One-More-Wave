using UnityEngine;

// Purpose: Moves the skeleton enemy until it collides with a wall, then stops and returns to idle.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 1f;

    [Header("Vertical Wander (optional — e.g. goblin)")]
    [Tooltip("When enabled, occasionally drifts up/down while advancing.")]
    [SerializeField] private bool enableVerticalWander = false;
    [SerializeField] private float verticalWanderSpeed = 0.55f;
    [SerializeField] [Range(0f, 1f)] private float wanderStartChance = 0.4f;
    [SerializeField] private float minWanderInterval = 0.7f;
    [SerializeField] private float maxWanderInterval = 2.2f;
    [SerializeField] private float minWanderDuration = 0.35f;
    [SerializeField] private float maxWanderDuration = 1.1f;
    [SerializeField] private float minY = -3.5f;
    [SerializeField] private float maxY = 3.5f;

    // Purpose: Stores the Rigidbody2D attached to the enemy root object.
    private Rigidbody2D rb;

    // Purpose: Stores the Animator used to control idle/move animation states.
    private Animator animator;

    // Purpose: Prevents the enemy from continuing movement after hitting the wall.
    private bool isStop = false;
    private bool isFrozen;
    private float freezeEndTime;

    private float nextWanderDecisionTime;
    private float wanderEndTime;
    private float currentVerticalVelocity;
    private bool isWandering;

    private void Awake()
    {
        // Gets required components from the root character object.
        rb = GetComponent<Rigidbody2D>();
        RefreshAnimator();

        if (GameCheatSettings.HasEnemyMoveSpeedOverride)
        {
            moveSpeed = Mathf.Max(0f, GameCheatSettings.EnemyMoveSpeedOverride);
        }

        // EnemyBase freezes Y so units stay on one lane. Goblin wander needs Y free.
        if (enableVerticalWander && rb != null)
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        nextWanderDecisionTime = Time.time + Random.Range(minWanderInterval, maxWanderInterval);
    }

    private void Update()
    {
        if (isFrozen && Time.time >= freezeEndTime)
        {
            SetFrozen(false);
        }

        // Updates the animation state based on whether the enemy is stopped.
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            // Old-style enemies (Skeleton, HeroKnight) use bool parameters.
            SafeSetBool("isMoving", !isStop && !isFrozen);
            SafeSetBool("isAttacking", isStop && !isFrozen);

            // New-style enemies (Shield, Support) use a Speed float.
            float currentSpeed = (!isStop && !isFrozen) ? Mathf.Abs(moveSpeed) : 0f;
            SafeSetFloat("Speed", currentSpeed);

            // Shield enemy: tell the animator whether the shield is still up.
            ShieldEnemy shield = GetComponent<ShieldEnemy>();
            if (shield != null)
            {
                SafeSetBool("ShieldUp", shield.HasShield);
            }

            animator.speed = isFrozen ? 0f : 1f;
        }

        UpdateVerticalWanderState();
    }

    private void FixedUpdate()
    {
        // Stops applying movement after the enemy hits the wall.
        if (isStop || isFrozen)
        {
            rb.linearVelocity = new Vector2(0f, 0f);
            return;
        }

        float vertical = 0f;
        if (enableVerticalWander && isWandering)
        {
            vertical = currentVerticalVelocity;
            ClampVerticalPosition(ref vertical);
        }

        // Moves the enemy to the right (and optionally drifts on Y).
        rb.linearVelocity = new Vector2(moveSpeed, vertical);
    }

    private void UpdateVerticalWanderState()
    {
        if (!enableVerticalWander || isStop || isFrozen)
        {
            isWandering = false;
            currentVerticalVelocity = 0f;
            return;
        }

        if (isWandering)
        {
            if (Time.time >= wanderEndTime)
            {
                isWandering = false;
                currentVerticalVelocity = 0f;
                nextWanderDecisionTime = Time.time + Random.Range(minWanderInterval, maxWanderInterval);
            }

            return;
        }

        if (Time.time < nextWanderDecisionTime)
        {
            return;
        }

        // Not always — only sometimes start a short vertical drift.
        if (Random.value <= wanderStartChance)
        {
            isWandering = true;
            wanderEndTime = Time.time + Random.Range(minWanderDuration, maxWanderDuration);
            float direction = Random.value < 0.5f ? -1f : 1f;
            currentVerticalVelocity = direction * verticalWanderSpeed;
        }
        else
        {
            nextWanderDecisionTime = Time.time + Random.Range(minWanderInterval, maxWanderInterval);
        }
    }

    private void ClampVerticalPosition(ref float verticalVelocity)
    {
        float y = rb.position.y;
        if (y <= minY && verticalVelocity < 0f)
        {
            verticalVelocity = Mathf.Abs(verticalWanderSpeed);
            currentVerticalVelocity = verticalVelocity;
        }
        else if (y >= maxY && verticalVelocity > 0f)
        {
            verticalVelocity = -Mathf.Abs(verticalWanderSpeed);
            currentVerticalVelocity = verticalVelocity;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Stops the enemy when it collides with an object tagged as Wall.
        if (collision.gameObject.CompareTag("Wall"))
        {
            isStop = true;
            isWandering = false;
            currentVerticalVelocity = 0f;

            // Stops horizontal movement while preserving vertical velocity if needed.
            rb.linearVelocity = new Vector2(0f, 0f);

            // Immediately tells the Animator to return to idle.
            SafeSetBool("isMoving", false);
        }
    }

    /// <summary>
    /// Re-finds the Animator this script should drive. Call it after swapping
    /// visuals (e.g. the Magician turning into its demon form) so the new
    /// child's Animator starts receiving isMoving / isAttacking / Speed.
    /// </summary>
    public void RefreshAnimator()
    {
        // EnemyBase leaves an empty Animator on the root while animated art keeps
        // its controller on a visual child, so "the first Animator we find" is
        // usually the wrong one. Prefer a visible Animator that has a controller.
        Animator[] candidates = GetComponentsInChildren<Animator>(true);
        Animator inactiveMatch = null;

        for (int i = 0; i < candidates.Length; i++)
        {
            Animator candidate = candidates[i];
            if (candidate == null || candidate.runtimeAnimatorController == null)
            {
                continue;
            }

            if (candidate.gameObject.activeInHierarchy)
            {
                animator = candidate;
                return;
            }

            if (inactiveMatch == null)
            {
                inactiveMatch = candidate;
            }
        }

        // Nothing visible has a controller — fall back so the field is never null
        // on prefabs that use a plain static sprite.
        animator = inactiveMatch != null ? inactiveMatch : GetComponent<Animator>();
    }

    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = Mathf.Max(0f, value);
    }

    public bool EnableVerticalWander
    {
        get => enableVerticalWander;
        set => enableVerticalWander = value;
    }

    private void SafeSetBool(string parameterName, bool value)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Bool && parameter.name == parameterName)
            {
                animator.SetBool(parameterName, value);
                return;
            }
        }
    }

    private void SafeSetFloat(string parameterName, float value)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Float && parameter.name == parameterName)
            {
                animator.SetFloat(parameterName, value);
                return;
            }
        }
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
            rb.linearVelocity = new Vector2(0f, 0f);
        }

        if (animator != null)
        {
            animator.speed = frozen ? 0f : 1f;
        }
    }
}
