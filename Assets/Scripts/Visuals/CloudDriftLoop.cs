using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class CloudDriftLoop : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField, Min(0f)] private float speed = 0.1f;
    [SerializeField, Min(0f)] private float offscreenPadding = 1f;
    [SerializeField] private bool debugRespawn;

    private Transform cachedTransform;
    private Transform cachedCameraTransform;
    private SpriteRenderer cachedSpriteRenderer;
    private float fixedY;
    private float fixedZ;

    private void Awake()
    {
        cachedTransform = transform;
        cachedSpriteRenderer = GetComponent<SpriteRenderer>();
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera == null)
        {
            Debug.LogError($"{nameof(CloudDriftLoop)} requires an active camera.", this);
            enabled = false;
            return;
        }

        cachedCameraTransform = targetCamera.transform;
        Vector3 initialPosition = cachedTransform.position;
        fixedY = initialPosition.y;
        fixedZ = initialPosition.z;
    }

    private void Update()
    {
        Vector3 position = cachedTransform.position;
        position.x -= speed * Time.unscaledDeltaTime;
        position.y = fixedY;
        position.z = fixedZ;
        cachedTransform.position = position;

        Bounds worldBounds = cachedSpriteRenderer.bounds;
        float cameraHalfWidth = targetCamera.orthographicSize * targetCamera.aspect;
        float cameraCenterX = cachedCameraTransform.position.x;
        float leftCameraEdge = cameraCenterX - cameraHalfWidth;

        if (worldBounds.max.x < leftCameraEdge - offscreenPadding)
        {
            float oldX = position.x;
            float rightCameraEdge = cameraCenterX + cameraHalfWidth;
            float cloudHalfWidth = worldBounds.extents.x;
            position.x = rightCameraEdge + offscreenPadding + cloudHalfWidth;
            cachedTransform.position = position;

            if (debugRespawn)
            {
                Debug.Log(
                    $"{gameObject.name} respawned from X {oldX:F2} to {position.x:F2}.",
                    this);
            }
        }
    }
}
