using UnityEngine;
using System;
using System.Runtime.InteropServices;

/// <summary>
/// Makes the game window small, borderless, always-on-top, and positioned at the bottom-right
/// corner of the screen - like Bongo Cat desktop pet style.
/// </summary>
public class DesktopPetWindow : MonoBehaviour
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR

    const int GWL_STYLE = -16;
    const int GWL_EXSTYLE = -20;

    // Window styles
    const uint WS_OVERLAPPED = 0x00000000;
    const uint WS_POPUP = 0x80000000;
    const uint WS_VISIBLE = 0x10000000;
    const uint WS_SYSMENU = 0x00080000;
    const uint WS_MINIMIZEBOX = 0x00020000;

    // Extended styles
    const uint WS_EX_TOPMOST = 0x00000008;
    const uint WS_EX_TOOLWINDOW = 0x00000080;
    const uint WS_EX_LAYERED = 0x00080000;

    const int SWP_FRAMECHANGED = 0x0020;
    const int SWP_SHOWWINDOW = 0x0040;
    const int SWP_NOSIZE = 0x0001;
    const int SWP_NOMOVE = 0x0002;

    const int HWND_TOPMOST = -1;

    const int SM_CXSCREEN = 0;
    const int SM_CYSCREEN = 1;

    [DllImport("user32.dll")]
    static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    static extern int SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);

    [DllImport("user32.dll")]
    static extern uint GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
        int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll")]
    static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey,
        byte bAlpha, uint dwFlags);

    static IntPtr hwnd;
    static readonly int windowWidth = 400;
    static readonly int windowHeight = 350;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        var go = new GameObject("[DesktopPetWindow]");
        go.AddComponent<DesktopPetWindow>();
        DontDestroyOnLoad(go);
    }

    void Start()
    {
        SetupWindow();
    }

    void SetupWindow()
    {
        hwnd = GetActiveWindow();
        if (hwnd == IntPtr.Zero) return;

        // Set window style: popup (no title bar / borders) + visible + sysmenu (for taskbar)
        uint style = WS_POPUP | WS_VISIBLE | WS_SYSMENU | WS_MINIMIZEBOX;
        SetWindowLong(hwnd, GWL_STYLE, style);

        // Set extended style: topmost + toolwindow (smaller taskbar entry)
        uint exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
        exStyle |= WS_EX_TOPMOST;
        SetWindowLong(hwnd, GWL_EXSTYLE, exStyle);

        // Get screen size and position at bottom-right
        int screenW = GetSystemMetrics(SM_CXSCREEN);
        int screenH = GetSystemMetrics(SM_CYSCREEN);

        int margin = 10;
        int posX = screenW - windowWidth - margin;
        int posY = screenH - windowHeight - margin - 40; // 40px for taskbar

        // Apply position, size, and topmost
        SetWindowPos(hwnd, (IntPtr)HWND_TOPMOST,
            posX, posY, windowWidth, windowHeight,
            SWP_FRAMECHANGED | SWP_SHOWWINDOW);

        // Set resolution to match
        Screen.SetResolution(windowWidth, windowHeight, false);
    }

#endif

    // In editor, just set a small game view size hint
    void Awake()
    {
#if UNITY_EDITOR
        Screen.SetResolution(400, 350, false);
#endif
    }
}
