using UnityEngine;

/// <summary>
/// Plays a sliced sprite sheet as a frame animation without needing an
/// Animator Controller or Animation clip. Used for the charge boss beam VFX.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteSheetEffect : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 14f;
    [SerializeField] private bool loop;
    [SerializeField] private bool destroyWhenFinished = true;

    private SpriteRenderer spriteRenderer;
    private float frameTimer;
    private int frameIndex;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    /// <summary>
    /// Configures and restarts the effect from code.
    /// </summary>
    public void Play(Sprite[] animationFrames, float fps)
    {
        frames = animationFrames;
        framesPerSecond = fps;

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        frameIndex = 0;
        frameTimer = 0f;
        ShowCurrentFrame();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0 || framesPerSecond <= 0f)
        {
            return;
        }

        float frameDuration = 1f / framesPerSecond;
        frameTimer += Time.deltaTime;

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex++;

            if (frameIndex >= frames.Length)
            {
                if (loop)
                {
                    frameIndex = 0;
                }
                else if (destroyWhenFinished)
                {
                    Destroy(gameObject);
                    return;
                }
                else
                {
                    // Hold the last frame and stop animating.
                    frameIndex = frames.Length - 1;
                    ShowCurrentFrame();
                    enabled = false;
                    return;
                }
            }

            ShowCurrentFrame();
        }
    }

    private void ShowCurrentFrame()
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
        {
            return;
        }

        spriteRenderer.sprite = frames[Mathf.Clamp(frameIndex, 0, frames.Length - 1)];
    }

    /// <summary>
    /// Total play time of one pass, in seconds.
    /// </summary>
    public float Duration => (frames == null || frames.Length == 0 || framesPerSecond <= 0f)
        ? 0f
        : frames.Length / framesPerSecond;
}
