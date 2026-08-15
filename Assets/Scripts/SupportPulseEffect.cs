using UnityEngine;

/// <summary>
/// A green ring that briefly expands outward from the SupportEnemy to signal a
/// support pulse ("casting"). Cosmetic only -- SupportEnemy calls Play() each
/// pulse. Self-contained: builds its own ring renderer and loads the bundled
/// SupportPulseRing sprite at runtime.
/// </summary>
public class SupportPulseEffect : MonoBehaviour
{
    [Header("Ring")]
    [SerializeField] private Color ringColor = new Color(0.25f, 1f, 0.4f, 0.9f);
    [Tooltip("World diameter the ring starts at.")]
    [SerializeField] private float startDiameter = 0.5f;
    [Tooltip("World diameter the ring expands to before vanishing.")]
    [SerializeField] private float endDiameter = 6f;
    [Tooltip("Seconds for one expand-and-fade.")]
    [SerializeField] private float duration = 0.5f;

    // Ring sprite is authored at 256 px, PPU 256 -> 1 world unit across at scale 1.
    private const float SpriteWorldDiameter = 1f;

    private SpriteRenderer ring;
    private float playTime = float.NegativeInfinity;
    private bool playing;

    private void Awake()
    {
        BuildRing();
        SetVisible(false);
    }

    private void BuildRing()
    {
        GameObject go = new GameObject("SupportPulseRing");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.zero;

        ring = go.AddComponent<SpriteRenderer>();
        ring.sprite = Resources.Load<Sprite>("SupportPulseRing");
        ring.color = ringColor;
        // In front of the ground circle but behind the enemies' bodies is fine;
        // draw it just under the enemies so it reads as an emanating wave.
        ring.sortingOrder = -100;
    }

    /// <summary>Plays one expanding-ring pulse.</summary>
    public void Play()
    {
        playTime = Time.time;
        playing = true;
        SetVisible(true);
    }

    private void Update()
    {
        if (!playing || ring == null)
        {
            return;
        }

        float t = (Time.time - playTime) / Mathf.Max(0.0001f, duration);
        if (t >= 1f)
        {
            playing = false;
            SetVisible(false);
            return;
        }

        // Expand from start to end diameter.
        float diameter = Mathf.Lerp(startDiameter, endDiameter, t);
        float scale = diameter / SpriteWorldDiameter;
        ring.transform.localScale = new Vector3(scale, scale, 1f);

        // Fade out as it grows.
        Color c = ringColor;
        c.a = ringColor.a * (1f - t);
        ring.color = c;
    }

    private void SetVisible(bool visible)
    {
        if (ring != null)
        {
            ring.enabled = visible;
        }
    }
}
