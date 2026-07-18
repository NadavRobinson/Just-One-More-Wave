using UnityEngine;

public class CrosshairAim : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        // We will manage cursor visibility in Update
    }

    private void Update()
    {
        // If the game is paused (or in a menu like the upgrade screen)
        if (Time.timeScale == 0f || UpgradeManager.IsUpgradeMenuOpen)
        {
            Cursor.visible = true;
            if (spriteRenderer != null) spriteRenderer.enabled = false;
        }
        else
        {
            Cursor.visible = false;
            if (spriteRenderer != null) spriteRenderer.enabled = true;
        }

        // Get the mouse position from the screen
        Vector3 mousePosition = Input.mousePosition;
        
        // Convert the screen position to a world position
        Vector3 worldPosition = Camera.main.ScreenToWorldPoint(mousePosition);
        
        // Keep the Z position at 0 since this is a 2D game
        worldPosition.z = 0f;
        
        // Move the crosshair object to the mouse position
        transform.position = worldPosition;
    }

    private void OnDestroy()
    {
        // Make sure the regular cursor comes back if the crosshair is destroyed or we leave the scene
        Cursor.visible = true;
    }
}
