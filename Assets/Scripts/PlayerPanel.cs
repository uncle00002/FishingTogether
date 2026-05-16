using UnityEngine;

/// <summary>
/// Represents a single player's independent game view.
/// Contains its own camera, environment, character, and fishing system.
/// </summary>
public class PlayerPanel : MonoBehaviour
{
    /// <summary>Layer base offset — panel 0 uses Layer 8, panel 1 uses Layer 9, etc.</summary>
    public const int LAYER_BASE = 8;

    /// <summary>World-space horizontal offset between panels to prevent environment overlap.</summary>
    public const float PANEL_WORLD_OFFSET = 20f;

    public int PanelIndex { get; private set; }
    public Camera PanelCamera { get; private set; }
    public FishingCharacter Character { get; set; }
    public FishingSystem FishingSystem { get; set; }
    public bool IsLocal { get; private set; }

    /// <summary>
    /// The Unity layer assigned to this panel (LAYER_BASE + PanelIndex).
    /// </summary>
    public int PanelLayer { get; private set; }

    /// <summary>
    /// Initializes the panel: offsets it in world space, creates an independent
    /// orthographic camera with culling mask scoped to this panel's layer,
    /// then creates the environment, character, and fishing system.
    /// Viewport rect is not set here — PanelManager.RecalculateViewports handles it.
    /// </summary>
    public void Initialize(int index, bool isLocal)
    {
        PanelIndex = index;
        IsLocal = isLocal;
        PanelLayer = LAYER_BASE + index;

        // Offset panel root so each panel's environment occupies its own world-space region
        transform.localPosition = new Vector3(index * PANEL_WORLD_OFFSET, 0f, 0f);

        CreateCamera();
        CreateEnvironment();
        CreateCharacterAndFishing();
    }

    /// <summary>
    /// Creates the full environment (sky, ocean, pier, waves, clouds, fish) for this panel.
    /// </summary>
    void CreateEnvironment()
    {
        PanelEnvironmentFactory.CreatePanelEnvironment(transform, PanelLayer);
    }

    /// <summary>
    /// Creates the FishingCharacter and FishingSystem within this panel.
    /// Character is placed at the pier position; all objects are set to the panel's layer.
    /// </summary>
    void CreateCharacterAndFishing()
    {
        // Character position relative to panel (at the pier)
        Vector3 charWorldPos = transform.position + new Vector3(-1.2f, 0.2f, 0f);
        Character = CharacterFactory.Create(transform, charWorldPos,
            GameBootstrap.HatColor, GameBootstrap.ShirtColor);
        SetLayerRecursive(Character.gameObject, PanelLayer);

        // FishingSystem as child of this panel
        var fishingGO = new GameObject("FishingSystem");
        fishingGO.transform.SetParent(transform);
        fishingGO.transform.localPosition = Vector3.zero;
        FishingSystem = fishingGO.AddComponent<FishingSystem>();
        FishingSystem.Initialize(Character, IsLocal);
        FishingSystem.SetPanelLayer(PanelLayer);

        // Set layer on all fishing visuals (rod, line, bobber)
        SetLayerRecursive(fishingGO, PanelLayer);
    }

    void CreateCamera()
    {
        var camGO = new GameObject($"PanelCamera_{PanelIndex}");
        camGO.transform.SetParent(transform);
        // Match GameBootstrap main camera framing (0.5f, 0.3f) for correct scene composition
        camGO.transform.localPosition = new Vector3(0.5f, 0.3f, -10f);

        PanelCamera = camGO.AddComponent<Camera>();
        PanelCamera.orthographic = true;
        PanelCamera.orthographicSize = 4.0f;
        PanelCamera.backgroundColor = Color.black;
        PanelCamera.clearFlags = CameraClearFlags.SolidColor;
        PanelCamera.cullingMask = 1 << PanelLayer;
        PanelCamera.depth = PanelIndex;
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
        PanelCamera.rect = new Rect(slot * width, 0f, width, 1f);
    }

    /// <summary>
    /// Recursively sets the layer on a GameObject and all its children.
    /// Uses index-based iteration to avoid GC allocation from Transform enumerator.
    /// </summary>
    public static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        var t = go.transform;
        for (int i = 0, count = t.childCount; i < count; i++)
            SetLayerRecursive(t.GetChild(i).gameObject, layer);
    }
}
