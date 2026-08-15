using UnityEngine;
using UnityEngine.Rendering;

// Purpose: Moves the skeleton enemy until it collides with a wall, then stops and returns to idle.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 1f;

    [Header("Vertical Wander (optional — e.g. goblin)")]
    [Tooltip("Occasionally drifts up/down while advancing. Only used in scenes " +
             "without the castle, since the castle approach path already steers Y.")]
    [SerializeField] private bool enableVerticalWander = false;
    [SerializeField] private float verticalWanderSpeed = 0.55f;
    [SerializeField] [Range(0f, 1f)] private float wanderStartChance = 0.4f;
    [SerializeField] private float minWanderInterval = 0.7f;
    [SerializeField] private float maxWanderInterval = 2.2f;
    [SerializeField] private float minWanderDuration = 0.35f;
    [SerializeField] private float maxWanderDuration = 1.1f;
    [SerializeField] private float minY = -3.5f;
    [SerializeField] private float maxY = 3.5f;

    [Header("Castle Approach Path")]
    [Tooltip("Spawn lane limits used to map each enemy to the angled castle collider.")]
    [SerializeField] private float spawnLaneBottomY = -5.75f;
    [SerializeField] private float spawnLaneTopY = -2.25f;
    private const float PathDipX = -16f;
    private const float TopLaneDip = 0.30f;
    private const float BottomLaneDipY = -7f;
    private const float MinimumAttackX = 0f;
    private const float MaximumAttackX = 6f;
    private const float MinimumAttackY = -4f;
    private const float MaximumAttackY = -2f;
    private const float MaximumAttackXJitter = 2f;
    private const int SortingPrecision = 100;
    private static readonly Vector2 FastBottomAttackPoint = new Vector2(5f, -2f);
    private static readonly Vector2 FastLowerMiddleAttackPoint = new Vector2(2.5f, -1f);
    private static readonly Vector2 FastUpperMiddleAttackPoint = new Vector2(0.5f, -0.5f);
    private static readonly Vector2 FastTopAttackPoint = new Vector2(-2f, -0.4f);

    [Header("Attack Animation Settings")]
    [SerializeField] private float attackSpeedMultiplier = 1f;

    // Purpose: Stores the Rigidbody2D attached to the enemy root object.
    private Rigidbody2D rb;

    // Purpose: Stores the Animator used to control idle/move animation states.
    private Animator animator;
    private SortingGroup sortingGroup;

    // Purpose: Prevents the enemy from continuing movement after hitting the wall.
    private bool isStop = false;
    private bool isFrozen;
    private float freezeEndTime;
    private float configuredMoveSpeed;
    private float configuredAttackSpeedMultiplier;
    private Vector2 pathStart;
    private Vector2 pathDip;
    private Vector2 pathTarget;
    private float pathLength;
    private float descentProgressFraction;
    private float pathProgress;
    private bool hasCastlePath;
    private CastleHealth castleTargetHealth;
    private EnemyCheatType enemyType;

    private float nextWanderDecisionTime;
    private float wanderEndTime;
    private float currentVerticalVelocity;
    private bool isWandering;

    private void Awake()
    {
        // Gets required components from the root character object.
        rb = GetComponent<Rigidbody2D>();
        RefreshAnimator();
        sortingGroup = GetComponent<SortingGroup>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.rotation = 0f;
        configuredMoveSpeed = moveSpeed;
        configuredAttackSpeedMultiplier = attackSpeedMultiplier;

        enemyType = GameCheatSettings.GetEnemyType(this);
        if (GameCheatSettings.TryGetEnemyOverride(enemyType, out EnemyCheatStats cheatStats))
        {
            moveSpeed = cheatStats.MoveSpeed;
            attackSpeedMultiplier = cheatStats.AttackSpeedMultiplier;
        }

        nextWanderDecisionTime = Time.time + Random.Range(minWanderInterval, maxWanderInterval);
    }

    private void Start()
    {
        BuildCastleApproachPath();
    }

    private void Update()
    {
        if (isFrozen && Time.time >= freezeEndTime)
        {
            SetFrozen(false);
        }

        if (hasActiveSpeedBuff && Time.time >= speedBuffEndTime)
        {
            RemoveSpeedBuff();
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

            // Attacking plays at its own speed so slow bosses do not look frantic.
            animator.speed = isFrozen ? 0f : (isStop ? attackSpeedMultiplier : 1f);
        }

        UpdateVerticalWanderState();
    }

    private void LateUpdate()
    {
        if (sortingGroup != null)
        {
            // Lower world-Y enemies stand closer to the camera and must render
            // in front of enemies positioned higher on the battlefield.
            sortingGroup.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingPrecision);
        }
    }

    private void FixedUpdate()
    {
        // Stops applying movement after the enemy hits the wall.
        if (isStop || isFrozen)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.angularVelocity = 0f;
        rb.rotation = 0f;

        if (!hasCastlePath)
        {
            // Safe fallback for test scenes without the gameplay castle. The
            // optional wander only applies here, because the castle approach
            // path already decides the enemy's Y for itself.
            float vertical = 0f;
            if (enableVerticalWander && isWandering)
            {
                vertical = currentVerticalVelocity;
                ClampVerticalPosition(ref vertical);
            }

            rb.linearVelocity = new Vector2(moveSpeed, vertical);
            return;
        }

        rb.linearVelocity = Vector2.zero;
        pathProgress = Mathf.Min(1f, pathProgress + (moveSpeed * Time.fixedDeltaTime / pathLength));
        rb.MovePosition(EvaluateApproachPath(pathProgress));
        if (pathProgress >= 1f)
        {
            StopAtCastle(castleTargetHealth);
        }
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
            isWandering = false;
            currentVerticalVelocity = 0f;
            StopAtCastle(collision.collider.GetComponentInParent<CastleHealth>());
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

    // Active speed buff (e.g. from a SupportEnemy). Applied as a multiplier so it
    // composes with base-speed changes that can happen mid-buff (shield break,
    // cheat overrides). The timer runs on this enemy, so the buff always expires
    // and restores even if the source that granted it is destroyed first.
    private float activeSpeedBuffMultiplier = 1f;
    private float speedBuffEndTime;
    private bool hasActiveSpeedBuff;
    private BuffArrowsEffect buffArrows;

    /// <summary>
    /// Applies (or refreshes) a temporary movement-speed buff. Non-stacking: a
    /// second call replaces the current buff and restarts its timer.
    /// </summary>
    public void ApplySpeedBuff(float multiplier, float duration)
    {
        if (multiplier <= 0f || duration <= 0f)
        {
            return;
        }

        // Remove any buff currently in effect before applying the new one so the
        // multiplier never compounds on top of itself.
        RemoveSpeedBuff();

        moveSpeed *= multiplier;
        activeSpeedBuffMultiplier = multiplier;
        speedBuffEndTime = Time.time + duration;
        hasActiveSpeedBuff = true;

        ShowBuffArrows();
    }

    private void RemoveSpeedBuff()
    {
        if (!hasActiveSpeedBuff)
        {
            return;
        }

        moveSpeed /= activeSpeedBuffMultiplier;
        activeSpeedBuffMultiplier = 1f;
        hasActiveSpeedBuff = false;

        if (buffArrows != null)
        {
            buffArrows.Hide();
        }
    }

    private void ShowBuffArrows()
    {
        // Lazily attach the cosmetic arrows the first time this enemy is buffed,
        // so no prefab needs to carry the component up front.
        if (buffArrows == null)
        {
            buffArrows = GetComponentInChildren<BuffArrowsEffect>();
            if (buffArrows == null)
            {
                buffArrows = gameObject.AddComponent<BuffArrowsEffect>();
            }
        }

        buffArrows.Show();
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
            rb.linearVelocity = Vector2.zero;
        }

        if (animator != null)
        {
            animator.speed = frozen ? 0f : (isStop ? attackSpeedMultiplier : 1f);
        }
    }

    private void BuildCastleApproachPath()
    {
        castleTargetHealth = FindFirstObjectByType<CastleHealth>();
        BoxCollider2D castleCollider = castleTargetHealth != null
            ? castleTargetHealth.GetComponent<BoxCollider2D>()
            : null;
        if (castleCollider == null || !castleCollider.enabled)
        {
            hasCastlePath = false;
            return;
        }

        pathStart = rb.position;

        float topAmount = Mathf.InverseLerp(spawnLaneBottomY, spawnLaneTopY, pathStart.y);
        pathTarget = enemyType == EnemyCheatType.Fast
            ? GetFastAttackTarget(topAmount)
            : GetSkeletonAttackTarget(topAmount);

        float bottomAmount = 1f - topAmount;
        float dipY = Mathf.Lerp(pathStart.y - TopLaneDip, BottomLaneDipY, bottomAmount);
        pathDip = new Vector2(PathDipX, dipY);

        // The dip-based sweep is built for enemies that spawn at the far-left lane.
        // Enemies that start already to the right of PathDipX (e.g. skeletons the
        // magician boss summons next to the castle) would otherwise be dragged back
        // out to the dip and down to BottomLaneDipY first. For them, skip the dip
        // and glide straight from the spawn point to the attack target.
        if (pathStart.x > PathDipX)
        {
            pathDip = pathStart;
            descentProgressFraction = 0f;
            pathLength = EstimateSmoothSegmentLength(pathStart, pathTarget);
            pathProgress = 0f;
            hasCastlePath = pathLength > 0.001f;
            return;
        }

        float descentLength = EstimateSmoothSegmentLength(pathStart, pathDip);
        float ascentLength = EstimateSmoothSegmentLength(pathDip, pathTarget);
        pathLength = descentLength + ascentLength;
        descentProgressFraction = pathLength > 0.001f
            ? descentLength / pathLength
            : 0.5f;
        pathProgress = 0f;
        hasCastlePath = pathLength > 0.001f;
    }

    private static Vector2 GetSkeletonAttackTarget(float topAmount)
    {
        float targetY = Mathf.Lerp(MinimumAttackY, MaximumAttackY, topAmount);

        // The castle edge slopes down toward the right: Y -2 maps to X 0,
        // Y -3 maps to X 3, and Y -4 maps to X 6.
        float targetHeightAmount = Mathf.InverseLerp(MinimumAttackY, MaximumAttackY, targetY);
        float correlatedX = Mathf.Lerp(MaximumAttackX, MinimumAttackX, targetHeightAmount);

        // The middle of the wall has the widest natural spread (about X 1-5
        // at Y -3). The spread narrows near the top and bottom endpoints.
        float middleAmount = 1f - Mathf.Abs((targetHeightAmount * 2f) - 1f);
        float spread = MaximumAttackXJitter * middleAmount;
        float minimumTargetX = correlatedX - spread;
        float maximumTargetX = correlatedX + spread;

        if (targetY < -3f)
        {
            // Move the lower-middle band quickly toward the castle's right
            // side, then narrow it toward X 6 at the bottom edge.
            float lowerMiddleBias = Mathf.InverseLerp(3f, 3.25f, -targetY);
            minimumTargetX = Mathf.Lerp(minimumTargetX, 4f, lowerMiddleBias);
            maximumTargetX = Mathf.Lerp(maximumTargetX, 6f, lowerMiddleBias);

            float bottomBias = Mathf.InverseLerp(3.25f, 4f, -targetY);
            minimumTargetX = Mathf.Lerp(minimumTargetX, MaximumAttackX, bottomBias);
            maximumTargetX = Mathf.Lerp(maximumTargetX, MaximumAttackX, bottomBias);
        }

        float targetX = Mathf.Clamp(
            Random.Range(minimumTargetX, maximumTargetX),
            MinimumAttackX,
            MaximumAttackX);
        return new Vector2(targetX, targetY);
    }

    private static Vector2 GetFastAttackTarget(float topAmount)
    {
        Vector2 target;
        if (topAmount <= 0.4f)
        {
            target = Vector2.Lerp(
                FastBottomAttackPoint,
                FastLowerMiddleAttackPoint,
                topAmount / 0.4f);
        }
        else if (topAmount <= 0.7f)
        {
            target = Vector2.Lerp(
                FastLowerMiddleAttackPoint,
                FastUpperMiddleAttackPoint,
                (topAmount - 0.4f) / 0.3f);
        }
        else
        {
            target = Vector2.Lerp(
                FastUpperMiddleAttackPoint,
                FastTopAttackPoint,
                (topAmount - 0.7f) / 0.3f);
        }

        target.x += Random.Range(-0.3f, 0.3f);
        target.y += Random.Range(-0.06f, 0.06f);
        target.x = Mathf.Clamp(target.x, FastTopAttackPoint.x, FastBottomAttackPoint.x);
        target.y = Mathf.Clamp(target.y, FastBottomAttackPoint.y, FastTopAttackPoint.y);
        return target;
    }

    private void StopAtCastle(CastleHealth castleHealth)
    {
        if (isStop)
        {
            return;
        }

        isStop = true;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.rotation = 0f;

        // Shield/Support controllers drive a Speed float and have no isMoving bool,
        // so go through the guarded setter instead of poking the animator directly.
        SafeSetBool("isMoving", false);
        SafeSetFloat("Speed", 0f);

        EnemyAttack enemyAttack = GetComponentInChildren<EnemyAttack>();
        if (enemyAttack != null)
        {
            enemyAttack.SetCastleTarget(castleHealth != null ? castleHealth : castleTargetHealth);
        }
    }

    private Vector2 EvaluateApproachPath(float progress)
    {
        if (progress <= descentProgressFraction)
        {
            float localProgress = descentProgressFraction > 0f
                ? progress / descentProgressFraction
                : 1f;
            return EvaluateSmoothSegment(pathStart, pathDip, localProgress);
        }

        float ascentFraction = 1f - descentProgressFraction;
        float ascentProgress = ascentFraction > 0f
            ? (progress - descentProgressFraction) / ascentFraction
            : 1f;
        return EvaluateSmoothSegment(pathDip, pathTarget, ascentProgress);
    }

    private static Vector2 EvaluateSmoothSegment(Vector2 start, Vector2 end, float progress)
    {
        float clampedProgress = Mathf.Clamp01(progress);
        float smoothProgress = Mathf.SmoothStep(0f, 1f, clampedProgress);
        return new Vector2(
            Mathf.Lerp(start.x, end.x, clampedProgress),
            Mathf.Lerp(start.y, end.y, smoothProgress));
    }

    private static float EstimateSmoothSegmentLength(Vector2 start, Vector2 end)
    {
        const int SegmentCount = 16;
        float length = 0f;
        Vector2 previous = start;
        for (int i = 1; i <= SegmentCount; i++)
        {
            Vector2 current = EvaluateSmoothSegment(start, end, i / (float)SegmentCount);
            length += Vector2.Distance(previous, current);
            previous = current;
        }

        return Mathf.Max(length, 0.001f);
    }
}
