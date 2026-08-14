using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;

/// <summary>
/// Big boss that periodically charges a devastating beam.
/// A crystal weak point spawns at a random map location; a progress beam runs
/// from the crystal to the boss. Destroy the crystal in time to interrupt.
/// </summary>
public class ChargeBoss : BossBase
{
    [Header("Charge Settings")]
    [SerializeField] private float chargeCooldown = 20f;
    [SerializeField] private float chargeDuration = 5f;
    [SerializeField] private int beamDamage = 50;
    [SerializeField] private float firstChargeDelay = 8f;

    [Header("Crystal Weak Point")]
    [SerializeField] private GameObject crystalPrefab;
    [Tooltip("Never let the crystal spawn off-camera. The player cannot shoot what they cannot see.")]
    [SerializeField] private bool keepCrystalOnScreen = true;
    [Tooltip("Fraction of the screen kept clear at each edge, so the crystal is never half off-view.")]
    [SerializeField, Range(0f, 0.4f)] private float screenEdgeMargin = 0.12f;
    [Tooltip("Prefer a spot inside a defender's firing range. Ignored if it would land off-camera.")]
    [SerializeField] private bool spawnCrystalInDefenderRange = true;
    [Tooltip("How far inside the defender's range edge the crystal stays. 1 = right up to the edge.")]
    [SerializeField, Range(0.1f, 1f)] private float defenderRangeFill = 0.85f;
    [Tooltip("Fallback area used when no defender is placed yet (e.g. EnemySpawner collider).")]
    [SerializeField] private Collider2D crystalSpawnArea;
    [SerializeField] private Vector2 fallbackSpawnMin = new Vector2(-7f, -3f);
    [SerializeField] private Vector2 fallbackSpawnMax = new Vector2(1.5f, 3f);
    [SerializeField] private float minDistanceFromBoss = 2.5f;
    [Tooltip("Keeps the crystal out of the castle so it spawns in the open field.")]
    [SerializeField] private float minDistanceFromCastle = 2f;
    [SerializeField] private int maxSpawnAttempts = 12;

    [Header("Charge Progress Beam (crystal → boss)")]
    [SerializeField] private Color beamStartColor = new Color(0.3f, 0.8f, 1f, 0.35f);
    [SerializeField] private Color beamEndColor = new Color(1f, 0.25f, 0.1f, 0.95f);
    [SerializeField] private float beamStartWidth = 0.05f;
    [SerializeField] private float beamEndWidth = 0.35f;
    [SerializeField] private int beamSortingOrder = 50;

    [Header("Beam Fire Animation")]
    [Tooltip("Sliced frames of 'Death Beam Spawn Sprite Sheet'. Expand the .png in the Project window, select all sub-sprites, drag them here.")]
    [SerializeField] private Sprite[] beamFireFrames;
    [SerializeField] private float beamFireFps = 14f;
    [SerializeField] private float beamFireScale = 2f;
    [Tooltip("How long the full beam stays on screen after the charge completes.")]
    [SerializeField] private float beamFlashDuration = 0.35f;

    [Header("Impact Effect (optional)")]
    [SerializeField] private GameObject beamImpactPrefab;

    [Header("Feedback")]
    [SerializeField] private Color chargingTint = new Color(1f, 0.45f, 0.2f, 1f);

    private float nextChargeTime;
    private bool isCharging;
    private GameObject activeCrystal;
    private LineRenderer chargeBeam;
    private EnemyHealth bossHealth;
    private PlayerMovement bossMovement;
    private float baseMoveSpeed = 1f;
    private SpriteRenderer[] spriteRenderers;
    private Color[] originalColors;
    private CastleHealth cachedCastle;

    private void Awake()
    {
        bossHealth = GetComponent<EnemyHealth>();
        bossMovement = GetComponent<PlayerMovement>();
        if (bossMovement != null)
        {
            baseMoveSpeed = bossMovement.MoveSpeed;
        }

        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            originalColors[i] = spriteRenderers[i] != null ? spriteRenderers[i].color : Color.white;
        }

        if (crystalSpawnArea == null)
        {
            EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();
            if (spawner != null)
            {
                crystalSpawnArea = spawner.GetComponent<Collider2D>();
            }
        }

        // Prefer crystalPrefab field; keep backward-compatible if only weakPoint was assigned in older scenes.
        nextChargeTime = Time.time + firstChargeDelay;
    }

    private void Update()
    {
        if (bossHealth != null && bossHealth.IsDead)
        {
            return;
        }

        if (!isCharging && Time.time >= nextChargeTime)
        {
            StartCoroutine(ChargeRoutine());
        }
    }

    private IEnumerator ChargeRoutine()
    {
        isCharging = true;

        if (bossMovement != null)
        {
            baseMoveSpeed = bossMovement.MoveSpeed > 0f ? bossMovement.MoveSpeed : baseMoveSpeed;
            bossMovement.MoveSpeed = 0f;
        }

        ApplyChargingVisual(true);
        SpawnCrystal();
        EnsureChargeBeam();

        float chargeTimer = 0f;
        bool chargeInterrupted = false;

        while (chargeTimer < chargeDuration)
        {
            if (bossHealth != null && bossHealth.IsDead)
            {
                CleanupChargeVisuals();
                ApplyChargingVisual(false);
                yield break;
            }

            if (IsCrystalDestroyed())
            {
                chargeInterrupted = true;
                break;
            }

            float progress = Mathf.Clamp01(chargeTimer / chargeDuration);
            UpdateChargeBeam(progress);

            chargeTimer += Time.deltaTime;
            yield return null;
        }

        CleanupChargeVisuals();
        ApplyChargingVisual(false);

        if (chargeInterrupted)
        {
            Debug.Log(BossDisplayName + " charge interrupted — crystal destroyed!");
        }
        else
        {
            Debug.Log(BossDisplayName + " firing massive beam at the tower!");
            FireBeam();
        }

        if (bossMovement != null && (bossHealth == null || !bossHealth.IsDead))
        {
            bossMovement.MoveSpeed = baseMoveSpeed;
        }

        isCharging = false;
        nextChargeTime = Time.time + chargeCooldown;
    }

    private void SpawnCrystal()
    {
        if (crystalPrefab == null)
        {
            Debug.LogWarning("ChargeBoss missing crystalPrefab. Create a crystal prefab with EnemyHealth (reportDeathToWaveManager = false).");
            return;
        }

        Vector3 spawnPos = PickCrystalPosition();
        activeCrystal = Instantiate(crystalPrefab, spawnPos, Quaternion.identity);
        activeCrystal.name = "ChargeCrystal";
    }

    private Vector3 PickCrystalPosition()
    {
        // Preferred: somewhere a defender can shoot, otherwise the charge is unstoppable.
        if (spawnCrystalInDefenderRange && TryPickPositionInDefenderRange(out Vector3 defenderPosition))
        {
            return defenderPosition;
        }

        // Next best: anywhere the camera can see.
        if (keepCrystalOnScreen && TryPickPositionOnScreen(out Vector3 screenPosition))
        {
            return screenPosition;
        }

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            Vector2 candidate;
            if (crystalSpawnArea != null)
            {
                Bounds b = crystalSpawnArea.bounds;
                // Bias crystals toward playable mid-field (not only spawn edge).
                candidate = new Vector2(
                    Random.Range(b.min.x, Mathf.Max(b.min.x + 1f, b.max.x + 4f)),
                    Random.Range(b.min.y, b.max.y));
            }
            else
            {
                candidate = new Vector2(
                    Random.Range(fallbackSpawnMin.x, fallbackSpawnMax.x),
                    Random.Range(fallbackSpawnMin.y, fallbackSpawnMax.y));
            }

            if (Vector2.Distance(candidate, transform.position) >= minDistanceFromBoss)
            {
                return new Vector3(candidate.x, candidate.y, 0f);
            }
        }

        // Last resort: offset from boss, still forced into view where possible.
        Vector3 fallback = transform.position + new Vector3(-4f, Random.Range(-2f, 2f), 0f);
        return ClampIntoView(fallback);
    }

    /// <summary>
    /// World-space rectangle the camera can currently see, shrunk by the edge margin.
    /// </summary>
    private bool TryGetViewBounds(out Vector2 min, out Vector2 max)
    {
        min = Vector2.zero;
        max = Vector2.zero;

        Camera camera = Camera.main;
        if (camera == null)
        {
            return false;
        }

        float depth = Mathf.Abs(camera.transform.position.z - transform.position.z);
        float margin = Mathf.Clamp(screenEdgeMargin, 0f, 0.4f);

        Vector3 worldMin = camera.ViewportToWorldPoint(new Vector3(margin, margin, depth));
        Vector3 worldMax = camera.ViewportToWorldPoint(new Vector3(1f - margin, 1f - margin, depth));

        min = new Vector2(Mathf.Min(worldMin.x, worldMax.x), Mathf.Min(worldMin.y, worldMax.y));
        max = new Vector2(Mathf.Max(worldMin.x, worldMax.x), Mathf.Max(worldMin.y, worldMax.y));
        return true;
    }

    private bool TryPickPositionOnScreen(out Vector3 position)
    {
        position = Vector3.zero;

        if (!TryGetViewBounds(out Vector2 min, out Vector2 max))
        {
            return false;
        }

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            Vector2 candidate = new Vector2(Random.Range(min.x, max.x), Random.Range(min.y, max.y));

            if (Vector2.Distance(candidate, transform.position) >= minDistanceFromBoss
                && IsClearOfCastle(candidate))
            {
                position = new Vector3(candidate.x, candidate.y, 0f);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Rejects positions on or next to the castle, so the crystal always lands in the
    /// open field where it reads as a separate target.
    /// </summary>
    private bool IsClearOfCastle(Vector2 point)
    {
        if (minDistanceFromCastle <= 0f)
        {
            return true;
        }

        CastleHealth castle = Castle;
        if (castle == null)
        {
            return true;
        }

        Collider2D castleCollider = castle.GetComponentInChildren<Collider2D>();
        if (castleCollider == null)
        {
            return Vector2.Distance(point, castle.transform.position) >= minDistanceFromCastle;
        }

        Bounds castleBounds = castleCollider.bounds;
        castleBounds.Expand(minDistanceFromCastle * 2f);

        return !castleBounds.Contains(new Vector3(point.x, point.y, castleBounds.center.z));
    }

    private CastleHealth Castle
    {
        get
        {
            if (cachedCastle == null)
            {
                cachedCastle = FindAnyObjectByType<CastleHealth>();
            }

            return cachedCastle;
        }
    }

    private bool IsOnScreen(Vector2 point)
    {
        if (!keepCrystalOnScreen)
        {
            return true;
        }

        if (!TryGetViewBounds(out Vector2 min, out Vector2 max))
        {
            return true;
        }

        return point.x >= min.x && point.x <= max.x && point.y >= min.y && point.y <= max.y;
    }

    private Vector3 ClampIntoView(Vector3 point)
    {
        if (!keepCrystalOnScreen || !TryGetViewBounds(out Vector2 min, out Vector2 max))
        {
            return point;
        }

        return new Vector3(
            Mathf.Clamp(point.x, min.x, max.x),
            Mathf.Clamp(point.y, min.y, max.y),
            0f);
    }

    /// <summary>
    /// Picks a random point inside a random defender's firing range.
    /// Returns false when no defender is placed or every candidate was too close to the boss.
    /// </summary>
    private bool TryPickPositionInDefenderRange(out Vector3 position)
    {
        position = Vector3.zero;

        DefenderAttack[] defenders = FindObjectsByType<DefenderAttack>(FindObjectsSortMode.None);
        if (defenders == null || defenders.Length == 0)
        {
            return false;
        }

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            DefenderAttack defender = defenders[Random.Range(0, defenders.Length)];
            if (defender == null)
            {
                continue;
            }

            Collider2D rangeCollider = defender.AttackRangeCollider;
            if (rangeCollider == null)
            {
                continue;
            }

            // bounds is in world space, so this respects any scaling on the defender.
            Vector3 center = rangeCollider.bounds.center;
            float radius = rangeCollider.bounds.extents.x * defenderRangeFill;

            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 candidate = new Vector3(center.x + offset.x, center.y + offset.y, 0f);

            // A defender's range can be far wider than the camera view, so a point
            // inside it is not automatically a point the player can see.
            if (Vector2.Distance(candidate, transform.position) >= minDistanceFromBoss
                && IsOnScreen(candidate)
                && IsClearOfCastle(candidate))
            {
                position = candidate;
                return true;
            }
        }

        return false;
    }

    private void EnsureChargeBeam()
    {
        if (chargeBeam != null)
        {
            chargeBeam.enabled = true;
            return;
        }

        GameObject beamObject = new GameObject("ChargeProgressBeam");
        beamObject.transform.SetParent(transform, false);
        chargeBeam = beamObject.AddComponent<LineRenderer>();
        chargeBeam.positionCount = 2;
        chargeBeam.useWorldSpace = true;
        chargeBeam.numCapVertices = 4;
        chargeBeam.sortingOrder = beamSortingOrder;
        // Without this the beam sits on the default sorting layer and can be hidden
        // behind the background, which draws on the gameplay layer.
        chargeBeam.sortingLayerID = GetVfxSortingLayerID();
        chargeBeam.material = new Material(Shader.Find("Sprites/Default"));
        chargeBeam.startWidth = beamStartWidth;
        chargeBeam.endWidth = beamStartWidth;
        chargeBeam.startColor = beamStartColor;
        chargeBeam.endColor = beamStartColor;
    }

    private void UpdateChargeBeam(float progress)
    {
        if (chargeBeam == null || activeCrystal == null)
        {
            return;
        }

        Vector3 crystalPos = activeCrystal.transform.position;
        Vector3 bossPos = transform.position;

        // Beam grows from crystal toward boss as charge progresses.
        Vector3 endPoint = Vector3.Lerp(crystalPos, bossPos, progress);

        chargeBeam.SetPosition(0, crystalPos);
        chargeBeam.SetPosition(1, endPoint);

        Color color = Color.Lerp(beamStartColor, beamEndColor, progress);
        chargeBeam.startColor = color;
        chargeBeam.endColor = color;

        float width = Mathf.Lerp(beamStartWidth, beamEndWidth, progress);
        chargeBeam.startWidth = width;
        chargeBeam.endWidth = width * 0.7f;
    }

    private bool IsCrystalDestroyed()
    {
        if (activeCrystal == null)
        {
            return true;
        }

        EnemyHealth crystalHealth = activeCrystal.GetComponentInChildren<EnemyHealth>();
        return crystalHealth != null && crystalHealth.IsDead;
    }

    private void CleanupChargeVisuals()
    {
        if (activeCrystal != null)
        {
            Destroy(activeCrystal);
            activeCrystal = null;
        }

        if (chargeBeam != null)
        {
            chargeBeam.enabled = false;
        }
    }

    private void FireBeam()
    {
        if (beamImpactPrefab != null)
        {
            Instantiate(beamImpactPrefab, transform.position, Quaternion.identity);
        }

        CastleHealth castle = Castle;
        if (castle != null)
        {
            castle.TakeDamage(beamDamage);
        }

        // Visual payoff: muzzle animation at the boss plus a beam flash toward the castle.
        Vector3 beamTarget = castle != null
            ? castle.transform.position
            : transform.position + Vector3.left * 10f;

        SpawnBeamFireAnimation();
        StartCoroutine(BeamFlashRoutine(beamTarget));
    }

    /// <summary>
    /// Middle of the boss body. The root transform sits at ground level, well below
    /// the sprites, so effects anchored to it would appear under the robot's feet.
    /// </summary>
    private Vector3 BeamOrigin
    {
        get
        {
            Collider2D bodyCollider = GetComponent<Collider2D>();
            return bodyCollider != null ? bodyCollider.bounds.center : transform.position;
        }
    }

    private void SpawnBeamFireAnimation()
    {
        if (beamFireFrames == null || beamFireFrames.Length == 0)
        {
            return;
        }

        GameObject effect = new GameObject("ChargeBeamFireVFX");
        effect.transform.position = BeamOrigin;
        effect.transform.localScale = Vector3.one * beamFireScale;

        SpriteRenderer effectRenderer = effect.AddComponent<SpriteRenderer>();
        effectRenderer.sortingOrder = beamSortingOrder + 1;
        effectRenderer.sortingLayerID = GetVfxSortingLayerID();

        SpriteSheetEffect animation = effect.AddComponent<SpriteSheetEffect>();
        animation.Play(beamFireFrames, beamFireFps);
    }

    /// <summary>
    /// Matches the boss's own sorting layer so the VFX is not hidden behind the background.
    /// </summary>
    private int GetVfxSortingLayerID()
    {
        SortingGroup sortingGroup = GetComponent<SortingGroup>();
        if (sortingGroup != null)
        {
            return sortingGroup.sortingLayerID;
        }

        if (spriteRenderers != null && spriteRenderers.Length > 0 && spriteRenderers[0] != null)
        {
            return spriteRenderers[0].sortingLayerID;
        }

        return 0;
    }

    private IEnumerator BeamFlashRoutine(Vector3 targetPosition)
    {
        EnsureChargeBeam();
        chargeBeam.enabled = true;

        float timer = 0f;
        float duration = Mathf.Max(0.05f, beamFlashDuration);

        while (timer < duration)
        {
            // Fade the beam out over the flash so it reads as a single blast.
            float fade = 1f - (timer / duration);

            chargeBeam.SetPosition(0, BeamOrigin);
            chargeBeam.SetPosition(1, targetPosition);

            Color flashColor = beamEndColor;
            flashColor.a = beamEndColor.a * fade;
            chargeBeam.startColor = flashColor;
            chargeBeam.endColor = flashColor;

            float width = beamEndWidth * fade;
            chargeBeam.startWidth = width;
            chargeBeam.endWidth = width;

            timer += Time.deltaTime;
            yield return null;
        }

        chargeBeam.enabled = false;
    }

    private void ApplyChargingVisual(bool charging)
    {
        if (spriteRenderers == null)
        {
            return;
        }

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] == null)
            {
                continue;
            }

            spriteRenderers[i].color = charging ? chargingTint : originalColors[i];
        }
    }

    private void OnDestroy()
    {
        CleanupChargeVisuals();
        if (chargeBeam != null)
        {
            Destroy(chargeBeam.gameObject);
        }
    }
}
