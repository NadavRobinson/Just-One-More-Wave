using UnityEngine;

/// <summary>
/// A tiny world-space health bar that floats above the charge crystal.
/// Built entirely in code (two SpriteRenderers) so the crystal prefab needs no
/// Canvas or manual wiring — just this component alongside <see cref="EnemyHealth"/>.
/// Mirrors the runtime-sprite approach the freeze overlay already uses.
/// </summary>
[RequireComponent(typeof(EnemyHealth))]
public class CrystalHealthBar : MonoBehaviour
{
    [Header("Layout")]
    [Tooltip("Bar size in world units.")]
    [SerializeField] private Vector2 barSize = new Vector2(0.75f, 0.12f);
    [Tooltip("Height above the crystal's visual top edge.")]
    [SerializeField] private float verticalOffset = 0.25f;

    [Header("Colors")]
    [SerializeField] private Color backgroundColor = new Color(0.06f, 0.06f, 0.08f, 0.85f);
    [SerializeField] private Color fillColor = new Color(0.9f, 0.2f, 0.2f, 1f);
    [Tooltip("How much of the bar edge is background border, in world units.")]
    [SerializeField] private float border = 0.02f;

    private EnemyHealth health;
    private Transform barRoot;
    private Transform fill;
    private SpriteRenderer fillRenderer;
    private float fillWidth;
    private float topOffset;

    private static Sprite whiteSprite;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
    }

    private void Start()
    {
        BuildBar();
        UpdateFill();
    }

    private void BuildBar()
    {
        // Anchor the bar just above the crystal's rendered top edge.
        topOffset = GetVisualTopOffset() + verticalOffset;

        barRoot = new GameObject("HealthBar").transform;
        barRoot.SetParent(transform, false);
        // Neutralize the crystal's own scale so barSize is honored in world units,
        // then position/track in world space from LateUpdate.
        NeutralizeScale();

        int sortingLayerID = 0;
        int sortingOrder = 0;
        SpriteRenderer crystalRenderer = GetComponent<SpriteRenderer>();
        if (crystalRenderer != null)
        {
            sortingLayerID = crystalRenderer.sortingLayerID;
            sortingOrder = crystalRenderer.sortingOrder;
        }

        // Background sits behind the fill and doubles as the border.
        SpriteRenderer background = CreateQuad("Background", barRoot, backgroundColor, sortingLayerID, sortingOrder + 1);
        background.transform.localScale = new Vector3(barSize.x, barSize.y, 1f);

        // Fill is left-anchored so it shrinks toward the left as health drops.
        fillWidth = Mathf.Max(0.001f, barSize.x - border * 2f);
        float fillHeight = Mathf.Max(0.001f, barSize.y - border * 2f);

        fillRenderer = CreateQuad("Fill", barRoot, fillColor, sortingLayerID, sortingOrder + 2);
        fill = fillRenderer.transform;
        fill.localScale = new Vector3(fillWidth, fillHeight, 1f);
    }

    private void LateUpdate()
    {
        if (barRoot == null)
        {
            return;
        }

        // Keep the bar upright and correctly placed even if the crystal scales/rotates.
        barRoot.position = transform.position + new Vector3(0f, topOffset * Mathf.Abs(transform.lossyScale.y), 0f);
        barRoot.rotation = Quaternion.identity;
        NeutralizeScale();

        UpdateFill();
    }

    /// <summary>
    /// Cancels out the parent's scale so the bar renders at the sizes configured in
    /// world units, regardless of how large the crystal sprite is scaled.
    /// </summary>
    private void NeutralizeScale()
    {
        Vector3 parentScale = transform.lossyScale;
        barRoot.localScale = new Vector3(
            Mathf.Approximately(parentScale.x, 0f) ? 1f : 1f / parentScale.x,
            Mathf.Approximately(parentScale.y, 0f) ? 1f : 1f / parentScale.y,
            1f);
    }

    private void UpdateFill()
    {
        if (fillRenderer == null || health == null)
        {
            return;
        }

        int max = Mathf.Max(1, health.MaxHealth);
        float pct = Mathf.Clamp01((float)health.CurrentHealth / max);

        // Scale the fill from its left edge so it drains rightward.
        float width = fillWidth * pct;
        fill.localScale = new Vector3(width, fill.localScale.y, 1f);
        fill.localPosition = new Vector3(-fillWidth * 0.5f + width * 0.5f, 0f, 0f);

        fillRenderer.enabled = pct > 0f && !health.IsDead;
    }

    private SpriteRenderer CreateQuad(string name, Transform parent, Color color, int sortingLayerID, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = GetWhiteSprite();
        renderer.color = color;
        renderer.sortingLayerID = sortingLayerID;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    /// <summary>
    /// Distance from this transform's origin to the top of the crystal sprite,
    /// in this transform's local space, so the bar clears the artwork.
    /// </summary>
    private float GetVisualTopOffset()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            return 0.5f;
        }

        float scaleY = Mathf.Abs(transform.lossyScale.y);
        if (scaleY <= 0.0001f)
        {
            return 0.5f;
        }

        return (sr.bounds.extents.y) / scaleY;
    }

    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite != null)
        {
            return whiteSprite;
        }

        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return whiteSprite;
    }
}
