using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum AbilitySlot
{
    First = 0,
    Second = 1,
    Third = 2
}

public static class AbilitySlotBindings
{
    private const string HudCanvasName = "AbilityHudCanvas";
    private const string GameplaySceneName = "SampleScene";
    private const float SlotSpacing = 124f;
    private static Canvas cachedHudCanvas;

    public static bool IsGameplaySceneActive => SceneManager.GetActiveScene().name == GameplaySceneName;

    public static bool CanUseAbilities =>
        IsGameplaySceneActive &&
        Time.timeScale > 0f &&
        !PauseMenu.IsPaused &&
        !UpgradeManager.IsUpgradeMenuOpen &&
        !GameFlowManager.IsRunOver;

    public static KeyCode GetKey(AbilitySlot slot)
    {
        switch (slot)
        {
            case AbilitySlot.First:
                return KeyCode.Q;
            case AbilitySlot.Second:
                return KeyCode.W;
            case AbilitySlot.Third:
                return KeyCode.E;
            default:
                return KeyCode.None;
        }
    }

    public static string GetKeyLabel(AbilitySlot slot)
    {
        return GetKey(slot).ToString();
    }

    public static Vector2 GetHudPosition(AbilitySlot slot)
    {
        return new Vector2(((int)slot - 1) * SlotSpacing, 18f);
    }

    public static Canvas GetOrCreateHudCanvas()
    {
        if (cachedHudCanvas != null)
        {
            return cachedHudCanvas;
        }

        GameObject existingCanvasObject = GameObject.Find(HudCanvasName);
        if (existingCanvasObject != null)
        {
            cachedHudCanvas = existingCanvasObject.GetComponent<Canvas>();
        }

        if (cachedHudCanvas != null)
        {
            return cachedHudCanvas;
        }

        GameObject canvasObject = new GameObject(HudCanvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Object.DontDestroyOnLoad(canvasObject);

        cachedHudCanvas = canvasObject.GetComponent<Canvas>();
        cachedHudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        cachedHudCanvas.sortingOrder = 250;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return cachedHudCanvas;
    }
}
