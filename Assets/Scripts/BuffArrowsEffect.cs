using UnityEngine;

/// <summary>
/// Little rising green up-arrows shown above an enemy while it has an active buff
/// (e.g. the SupportEnemy speed buff). Purely cosmetic: PlayerMovement turns it
/// on/off via Show()/Hide().
///
/// The arrow renderers live on a detached root object (not under the enemy) so
/// the enemy's SortingGroup cannot flatten them behind a closer ally, and they
/// render on a sorting layer above all enemies. The container follows the enemy
/// each frame and is destroyed with it.
/// </summary>
public class BuffArrowsEffect : MonoBehaviour
{
    [Header("Arrows")]
    [Tooltip("How many arrows rise in the stagger loop.")]
    [SerializeField] private int arrowCount = 3;
    [SerializeField] private Color arrowColor = new Color(0.3f, 1f, 0.4f, 1f);

    [Header("Placement")]
    [Tooltip("World offset from the enemy origin to the arrows' base.")]
    [SerializeField] private Vector2 anchorOffset = new Vector2(0f, 0.6f);
    [Tooltip("World size of a single arrow.")]
    [SerializeField] private float arrowSize = 0.6f;
    [Tooltip("Horizontal spacing between stacked arrows.")]
    [SerializeField] private float arrowSpacing = 0.33f;

    [Header("Motion")]
    [Tooltip("How far each arrow rises before looping back down.")]
    [SerializeField] private float riseHeight = 0.8f;
    [Tooltip("Seconds for one full rise-and-fade cycle.")]
    [SerializeField] private float cycleDuration = 0.9f;

    [Header("Sorting")]
    [Tooltip("Sorting layer the arrows draw on. Should sit above the Enemy layer " +
             "so a closer ally never occludes them.")]
    [SerializeField] private string sortingLayer = "Defender";
    [SerializeField] private int sortingOrder = 5000;

    private Transform container;
    private SpriteRenderer[] arrows;
    private bool showing;

    private void Awake()
    {
        BuildArrows();
        SetVisible(false);
    }

    private void BuildArrows()
    {
        Sprite arrowSprite = Resources.Load<Sprite>("BuffArrow");

        // Detached container: NOT a child of the enemy, so the enemy's
        // SortingGroup can't pull the arrows into its sorting slot.
        container = new GameObject("BuffArrows (" + name + ")").transform;

        arrows = new SpriteRenderer[Mathf.Max(1, arrowCount)];
        float rowWidth = (arrows.Length - 1) * arrowSpacing;
        float startX = -rowWidth * 0.5f;

        for (int i = 0; i < arrows.Length; i++)
        {
            GameObject go = new GameObject("BuffArrow" + i);
            go.transform.SetParent(container, false);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = arrowSprite;
            sr.color = arrowColor;
            if (!string.IsNullOrEmpty(sortingLayer) && SortingLayerExists(sortingLayer))
            {
                sr.sortingLayerName = sortingLayer;
            }
            sr.sortingOrder = sortingOrder;

            go.transform.localScale = new Vector3(arrowSize, arrowSize, 1f);
            go.transform.localPosition = new Vector3(startX + i * arrowSpacing, 0f, 0f);

            arrows[i] = sr;
        }
    }

    /// <summary>Start showing the rising arrows.</summary>
    public void Show()
    {
        showing = true;
        SetVisible(true);
    }

    /// <summary>Stop showing the arrows.</summary>
    public void Hide()
    {
        showing = false;
        SetVisible(false);
    }

    private void LateUpdate()
    {
        if (container == null)
        {
            return;
        }

        // Follow the enemy (LateUpdate so it tracks after movement each frame).
        container.position = transform.position + (Vector3)anchorOffset;

        if (!showing || arrows == null)
        {
            return;
        }

        float rowWidth = (arrows.Length - 1) * arrowSpacing;
        float startX = -rowWidth * 0.5f;

        for (int i = 0; i < arrows.Length; i++)
        {
            SpriteRenderer sr = arrows[i];
            if (sr == null)
            {
                continue;
            }

            // Stagger each arrow so they form a continuous upward stream.
            float phase = (Time.time / cycleDuration + (float)i / arrows.Length) % 1f;

            float y = phase * riseHeight;
            sr.transform.localPosition = new Vector3(startX + i * arrowSpacing, y, 0f);

            // Fade in quickly, fade out toward the top of the rise.
            float alpha = Mathf.Sin(phase * Mathf.PI);
            Color c = arrowColor;
            c.a = arrowColor.a * alpha;
            sr.color = c;
        }
    }

    private static bool SortingLayerExists(string layerName)
    {
        foreach (SortingLayer layer in SortingLayer.layers)
        {
            if (layer.name == layerName)
            {
                return true;
            }
        }
        return false;
    }

    private void SetVisible(bool visible)
    {
        if (arrows == null)
        {
            return;
        }

        for (int i = 0; i < arrows.Length; i++)
        {
            if (arrows[i] != null)
            {
                arrows[i].enabled = visible;
            }
        }
    }

    // The container is detached, so it must be torn down with the enemy (death,
    // despawn, scene unload) or it would linger in the scene.
    private void OnDestroy()
    {
        if (container != null)
        {
            Destroy(container.gameObject);
        }
    }

    private void OnDisable()
    {
        // Hide immediately if the component/enemy is disabled while dying.
        SetVisible(false);
    }
}
