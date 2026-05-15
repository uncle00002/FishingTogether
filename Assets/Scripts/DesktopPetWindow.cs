using UnityEngine;

/// <summary>
/// Manages display mode: fullscreen or windowed with 3 resolution presets.
/// Persists the user's choice across sessions via PlayerPrefs.
/// </summary>
public class DesktopPetWindow : MonoBehaviour
{
    /// <summary>No window dragging in fullscreen/windowed mode.</summary>
    public static bool IsDraggingWindow => false;

    public enum DisplayMode { Fullscreen, WindowLarge, WindowMedium, WindowSmall }

    // Windowed resolution presets
    static readonly (int w, int h)[] WindowSizes = {
        (1280, 720),  // Large
        (960, 540),   // Medium
        (640, 360),   // Small
    };

    static readonly string[] ModeLabels = { "全屏", "窗口(大)", "窗口(中)", "窗口(小)" };

    public static DisplayMode CurrentMode { get; private set; } = DisplayMode.Fullscreen;

    const string PrefKey = "DisplayMode";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        int saved = PlayerPrefs.GetInt(PrefKey, 0);
        if (saved >= 0 && saved <= 3)
            CurrentMode = (DisplayMode)saved;
        ApplyMode(CurrentMode);
    }

    /// <summary>Switch display mode and persist the choice.</summary>
    public static void SetMode(DisplayMode mode)
    {
        CurrentMode = mode;
        PlayerPrefs.SetInt(PrefKey, (int)mode);
        PlayerPrefs.Save();
        ApplyMode(mode);
    }

    /// <summary>Cycle to the next mode.</summary>
    public static void CycleMode()
    {
        int next = ((int)CurrentMode + 1) % 4;
        SetMode((DisplayMode)next);
    }

    public static string GetModeLabel() => ModeLabels[(int)CurrentMode];
    public static string GetModeLabel(DisplayMode mode) => ModeLabels[(int)mode];

    static void ApplyMode(DisplayMode mode)
    {
        switch (mode)
        {
            case DisplayMode.Fullscreen:
                Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
                break;
            case DisplayMode.WindowLarge:
                Screen.SetResolution(WindowSizes[0].w, WindowSizes[0].h, false);
                break;
            case DisplayMode.WindowMedium:
                Screen.SetResolution(WindowSizes[1].w, WindowSizes[1].h, false);
                break;
            case DisplayMode.WindowSmall:
                Screen.SetResolution(WindowSizes[2].w, WindowSizes[2].h, false);
                break;
        }
    }
}
