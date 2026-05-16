using UnityEngine;

/// <summary>
/// Represents a single player's independent game view.
/// Contains its own camera, environment, character, and fishing system.
/// Stub — full implementation in S1-2.
/// </summary>
public class PlayerPanel : MonoBehaviour
{
    public int PanelIndex { get; private set; }
    public Camera PanelCamera { get; private set; }
    public FishingCharacter Character { get; set; }
    public FishingSystem FishingSystem { get; set; }
    public bool IsLocal { get; private set; }

    /// <summary>
    /// Initializes the panel. Full implementation in S1-2.
    /// </summary>
    public void Initialize(int index, int totalPanels, bool isLocal)
    {
        PanelIndex = index;
        IsLocal = isLocal;
    }

    /// <summary>
    /// Updates this panel's Viewport Rect based on its visual slot and total panel count.
    /// </summary>
    /// <param name="slot">Visual position (0-based left to right).</param>
    /// <param name="totalPanels">Total number of active panels.</param>
    public void UpdateViewport(int slot, int totalPanels)
    {
        if (PanelCamera == null) return;

        float width = 1f / totalPanels;
        PanelCamera.rect = new Rect(slot * width, 0, width, 1);
    }
}
