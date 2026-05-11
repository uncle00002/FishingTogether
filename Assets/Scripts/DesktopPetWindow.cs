using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Runtime.InteropServices;

/// <summary>
/// Runs the game in exclusive fullscreen mode.
/// Keeps the static IsDraggingWindow property for backward compatibility with FishingSystem.
/// </summary>
public class DesktopPetWindow : MonoBehaviour
{
    /// <summary>Always false in fullscreen mode (no window dragging).</summary>
    public static bool IsDraggingWindow => false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        Screen.fullScreen = true;
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
    }
}
