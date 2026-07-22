using UnityEngine;

public class AttackImpactVisual : MonoBehaviour
{
    private static Sprite circleSprite;

    private SpriteRenderer[] renderers;
    private Vector3[] startScales;
    private float duration;
    private float elapsed;
    private float expansion;

    public static void CreateImpact(Vector3 position, Color color, float size = 0.65f)
    {
        CreateBurst("Projectile Impact", position, color, size, 0.28f, 0.8f, 3);
    }

    public static void CreateExplosion(Vector3 position, float radius)
    {
        CreateBurst(
            "Bomber Explosion",
            position,
            new Color(1f, 0.32f, 0.04f, 0.92f),
            Mathf.Max(1.2f, radius * 1.45f),
            0.48f,
            1.15f,
            7);
    }

    public static Sprite GetCircleSprite()
    {
        if (circleSprite != null)
        {
            return circleSprite;
        }

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Runtime Soft Circle";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float normalizedDistance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = 1f - Mathf.SmoothStep(0.68f, 1f, normalizedDistance);
                pixels[(y * size) + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        circleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        circleSprite.name = "Runtime Soft Circle";
        return circleSprite;
    }

    private static void CreateBurst(
        string objectName,
        Vector3 position,
        Color color,
        float size,
        float duration,
        float expansion,
        int puffCount)
    {
        GameObject root = new GameObject(objectName, typeof(AttackImpactVisual));
        root.transform.position = position;

        SpriteRenderer[] burstRenderers = new SpriteRenderer[puffCount];
        Vector3[] burstScales = new Vector3[puffCount];
        for (int i = 0; i < puffCount; i++)
        {
            GameObject puff = new GameObject("Burst " + (i + 1), typeof(SpriteRenderer));
            puff.transform.SetParent(root.transform, false);

            float angle = puffCount > 1 ? (360f / puffCount) * i : 0f;
            float offset = i == 0 ? 0f : size * 0.18f;
            puff.transform.localPosition = Quaternion.Euler(0f, 0f, angle) * (Vector3.right * offset);
            float scale = size * (i == 0 ? 0.8f : Random.Range(0.28f, 0.48f));
            puff.transform.localScale = Vector3.one * scale;

            SpriteRenderer renderer = puff.GetComponent<SpriteRenderer>();
            renderer.sprite = GetCircleSprite();
            renderer.color = i % 3 == 0 ? Color.Lerp(color, Color.yellow, 0.55f) : color;
            renderer.sortingLayerName = "Defender";
            renderer.sortingOrder = 150 + i;
            burstRenderers[i] = renderer;
            burstScales[i] = puff.transform.localScale;
        }

        AttackImpactVisual visual = root.GetComponent<AttackImpactVisual>();
        visual.renderers = burstRenderers;
        visual.startScales = burstScales;
        visual.duration = duration;
        visual.expansion = expansion;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
        float scaleMultiplier = 1f + (progress * expansion);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
            {
                continue;
            }

            Color color = renderers[i].color;
            color.a = 1f - progress;
            renderers[i].color = color;
            renderers[i].transform.localScale = startScales[i] * scaleMultiplier;
        }

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
