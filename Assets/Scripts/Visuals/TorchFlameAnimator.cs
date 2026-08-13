using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class TorchFlameAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(1f)] private float framesPerSecond = 11f;
    [SerializeField] private bool randomizeStartingFrame = true;

    private SpriteRenderer spriteRenderer;
    private int currentFrame;
    private float elapsed;
    private float frameDuration;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        frameDuration = 1f / framesPerSecond;

        if (frames == null || frames.Length == 0)
        {
            return;
        }

        currentFrame = randomizeStartingFrame ? Random.Range(0, frames.Length) : 0;
        elapsed = randomizeStartingFrame ? Random.value * frameDuration : 0f;
        spriteRenderer.sprite = frames[currentFrame];
    }

    private void Update()
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
        {
            return;
        }

        elapsed += Time.unscaledDeltaTime;
        while (elapsed >= frameDuration)
        {
            elapsed -= frameDuration;
            currentFrame = (currentFrame + 1) % frames.Length;
        }

        spriteRenderer.sprite = frames[currentFrame];
    }
}
