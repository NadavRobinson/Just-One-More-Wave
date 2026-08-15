using UnityEngine;

/// <summary>
/// Draws a filled circle on the ground under a SupportEnemy to show its buff
/// radius. Green while a buff is active and an ally is inside the radius, red
/// otherwise. The green/red state is set every frame by SupportEnemy, so it is
/// a steady state rather than a per-pulse flash (no flicker).
/// </summary>
public class SupportRadiusIndicator : MonoBehaviour
{
    [Tooltip("Sprite used for the filled disc. If left empty, the bundled " +
             "SupportRadiusCircle sprite is loaded at runtime.")]
    [SerializeField] private SpriteRenderer circleRenderer;

    [Header("Colors")]
    [SerializeField] private Color restColor = new Color(1f, 0.15f, 0.15f, 0.35f);
    [SerializeField] private Color buffColor = new Color(0.2f, 1f, 0.3f, 0.5f);

    [Header("Fade")]
    [Tooltip("Seconds to blend between red and green when the state changes. " +
             "Keeps the transition smooth instead of an instant snap.")]
    [SerializeField] private float colorBlendSpeed = 6f;

    // The circle sprite is authored at 256 px with pixels-per-unit 256, so one
    // sprite unit == the full diameter. Scaling the transform to (2*radius) makes
    // the visible disc span the support radius on each side.
    private const float SpriteWorldDiameter = 1f;

    private float radius = 5f;
    private bool active;

    private void Awake()
    {
        EnsureRenderer();
        ApplyRadius();
        SetColor(restColor);
    }

    private void Update()
    {
        if (circleRenderer == null)
        {
            return;
        }

        // Ease toward the target color so toggling active on/off reads smoothly.
        Color target = active ? buffColor : restColor;
        SetColor(Color.Lerp(circleRenderer.color, target, colorBlendSpeed * Time.deltaTime));
    }

    /// <summary>
    /// Sets whether the circle should show as buffing (green) or idle (red).
    /// Called every frame by SupportEnemy.
    /// </summary>
    public void SetActive(bool isActive)
    {
        active = isActive;
    }

#if UNITY_EDITOR
    // Live-update the circle size/color while tuning values in the inspector.
    private void OnValidate()
    {
        if (circleRenderer != null)
        {
            ApplyRadius();
            SetColor(active ? buffColor : restColor);
        }
    }
#endif

    private void EnsureRenderer()
    {
        if (circleRenderer == null)
        {
            // Create the disc as a child so it can be laid flat and sorted under
            // the enemies without touching the wizard's own renderer.
            GameObject go = new GameObject("SupportRadiusCircle");
            go.transform.SetParent(transform, false);
            circleRenderer = go.AddComponent<SpriteRenderer>();
        }

        if (circleRenderer.sprite == null)
        {
            Sprite disc = Resources.Load<Sprite>("SupportRadiusCircle");
            if (disc == null)
            {
                // Fallback: Unity's built-in knob is a filled circle.
                disc = Resources.GetBuiltinResource<Sprite>("UI/Skin/Knob.psd");
            }
            circleRenderer.sprite = disc;
        }

        // Draw well behind every enemy (enemies sort around -y*100, so a large
        // negative order keeps the ground decal underneath all of them).
        circleRenderer.sortingOrder = -30000;
    }

    /// <summary>Sets the buff radius (world units) the circle should represent.</summary>
    public void SetRadius(float newRadius)
    {
        radius = Mathf.Max(0f, newRadius);
        ApplyRadius();
    }

    private void ApplyRadius()
    {
        if (circleRenderer == null)
        {
            return;
        }

        // Diameter = 2 * radius; divide by the sprite's own world diameter. The
        // drawn circle then matches the OverlapCircle buff radius on every side.
        float scale = (radius * 2f) / SpriteWorldDiameter;
        circleRenderer.transform.localScale = new Vector3(scale, scale, 1f);
        circleRenderer.transform.localPosition = Vector3.zero;
    }

    private void SetColor(Color color)
    {
        if (circleRenderer != null)
        {
            circleRenderer.color = color;
        }
    }
}
