using UnityEngine;
using System;

/// <summary>
/// Manages creation, destruction, and layout of player panels.
/// Each panel is an independent game view with its own camera, environment, and character.
/// </summary>
public class PanelManager : MonoBehaviour
{
    public const int MAX_PANELS = 4;

    public static PanelManager Instance { get; private set; }

    readonly PlayerPanel[] panels = new PlayerPanel[MAX_PANELS];

    public int PanelCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < MAX_PANELS; i++)
                if (panels[i] != null) count++;
            return count;
        }
    }

    public PlayerPanel LocalPanel
    {
        get
        {
            for (int i = 0; i < MAX_PANELS; i++)
                if (panels[i] != null && panels[i].IsLocal) return panels[i];
            return null;
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Creates a new player panel at the given index.
    /// </summary>
    /// <param name="playerIndex">Panel slot [0..3].</param>
    /// <param name="isLocal">True if this panel belongs to the local player.</param>
    /// <returns>The created PlayerPanel.</returns>
    public PlayerPanel CreatePanel(int playerIndex, bool isLocal)
    {
        if (playerIndex < 0 || playerIndex >= MAX_PANELS)
            throw new ArgumentOutOfRangeException(nameof(playerIndex),
                $"playerIndex must be [0..{MAX_PANELS - 1}], got {playerIndex}");

        if (panels[playerIndex] != null)
            throw new InvalidOperationException(
                $"Panel at index {playerIndex} already exists. Remove it first.");

        var panelGO = new GameObject($"[PlayerPanel_{playerIndex}]");
        panelGO.transform.SetParent(transform);
        var panel = panelGO.AddComponent<PlayerPanel>();

        panels[playerIndex] = panel;
        int total = PanelCount;

        panel.Initialize(playerIndex, total, isLocal);

        // Update viewports for all existing panels
        RecalculateViewports();

        return panel;
    }

    /// <summary>
    /// Removes and destroys the panel at the given index.
    /// </summary>
    public void RemovePanel(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= MAX_PANELS) return;

        var panel = panels[playerIndex];
        if (panel == null) return;

        panels[playerIndex] = null;
        Destroy(panel.gameObject);

        // Recalculate remaining panels
        RecalculateViewports();
    }

    /// <summary>
    /// Returns the panel at the given index, or null if empty.
    /// </summary>
    public PlayerPanel GetPanel(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= MAX_PANELS) return null;
        return panels[playerIndex];
    }

    /// <summary>
    /// Recalculates Viewport Rect for all active panels so they tile horizontally.
    /// </summary>
    void RecalculateViewports()
    {
        int total = PanelCount;
        if (total == 0) return;

        int slot = 0;
        for (int i = 0; i < MAX_PANELS; i++)
        {
            if (panels[i] != null)
            {
                panels[i].UpdateViewport(slot, total);
                slot++;
            }
        }
    }
}
