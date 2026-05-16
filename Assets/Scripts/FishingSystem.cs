using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Manages fishing mechanics with simplified input:
/// - Starts in Waiting state (line already cast)
/// - Any key/mouse press = 1 input, 5 inputs triggers reel-in
/// - Random chance to catch one of 3 items or nothing
/// - Auto re-casts after result
/// </summary>
public class FishingSystem : MonoBehaviour
{
    public enum FishingState
    {
        Casting,       // Auto-cast animation
        Waiting,       // Waiting for player inputs
        Reeling,       // Reel-in animation
        ShowCatch,     // Displaying caught item
        ShowNothing    // Nothing caught, brief pause
    }

    // 3 types of catchable items
    public enum CatchType
    {
        Fish,
        Boot,
        Treasure
    }

    FishingState state;
    FishingCharacter character;
    LineRenderer fishingLine;
    GameObject bobber;
    GameObject rodTip;
    GameObject caughtItemDisplay;

    // Rod visual
    GameObject rod;

    // Bobber
    Vector3 bobberTarget;
    Vector3 bobberStart;
    float castTimer;
    float castDuration = 0.5f;
    float reelTimer;
    float stateTimer;
    float bobberBob;

    // Input counting
    int inputCount;
    const int InputsToReel = 5;

    // Catch settings
    float catchChance = 0.6f; // 60% chance to catch something
    CatchType lastCatch;
    bool didCatch;

    // Prevent holding key from counting as multiple presses
    bool inputConsumedThisFrame;

    // Network support
    bool initialized;
    public bool IsLocal { get; private set; } = true;

    // Panel layer for rendering isolation (-1 = default/no panel)
    int panelLayer = -1;

    void OnDestroy()
    {
        if (caughtItemDisplay != null)
        {
            Destroy(caughtItemDisplay);
            caughtItemDisplay = null;
        }
    }

    void Start()
    {
        // Backward compat: auto-init for single player mode
        if (!initialized)
        {
            character = Object.FindFirstObjectByType<FishingCharacter>();
            if (character != null)
            {
                IsLocal = true;
                CreateRod();
                CreateFishingLine();
                CreateBobber();
                StartCasting();
                initialized = true;
            }
        }
    }

    /// <summary>
    /// Initialize for panel/multiplayer. Called by PlayerPanel or NetworkPlayer.
    /// </summary>
    public void Initialize(FishingCharacter targetCharacter, bool isLocal)
    {
        character = targetCharacter;
        IsLocal = isLocal;
        CreateRod();
        CreateFishingLine();
        CreateBobber();
        if (isLocal)
            StartCasting();
        initialized = true;
    }

    /// <summary>
    /// Sets the panel layer so dynamically created objects (caught item display)
    /// are rendered by the correct panel camera.
    /// </summary>
    public void SetPanelLayer(int layer)
    {
        panelLayer = layer;
    }

    void CreateRod()
    {
        rod = new GameObject("FishingRod");
        rod.transform.SetParent(transform);

        if (cachedRodBodySprite == null)
            cachedRodBodySprite = ProceduralSprites.CreateRoundedRect(6, 120, 2, new Color(0.55f, 0.35f, 0.15f));
        ProceduralSprites.CreateSpriteObject("RodBody", cachedRodBodySprite, Vector3.zero, rod.transform, 15);

        if (cachedRodTipSprite == null)
            cachedRodTipSprite = ProceduralSprites.CreateRoundedRect(3, 60, 1, new Color(0.7f, 0.5f, 0.3f));
        rodTip = ProceduralSprites.CreateSpriteObject("RodTip", cachedRodTipSprite, new Vector3(0, 0.9f, 0), rod.transform, 15);

        if (cachedReelSprite == null)
            cachedReelSprite = ProceduralSprites.CreateCircle(8, new Color(0.5f, 0.5f, 0.55f));
        ProceduralSprites.CreateSpriteObject("Reel", cachedReelSprite, new Vector3(0.05f, -0.3f, 0), rod.transform, 16);

        if (cachedHandleSprite == null)
            cachedHandleSprite = ProceduralSprites.CreateRoundedRect(10, 20, 3, new Color(0.3f, 0.2f, 0.1f));
        ProceduralSprites.CreateSpriteObject("Handle", cachedHandleSprite, new Vector3(0, -0.55f, 0), rod.transform, 14);

        UpdateRodPosition();
    }

    // Shared material for fishing lines (avoid per-instance allocation + Shader.Find)
    static Material sharedLineMaterial;

    // Cached rod sprites (created once, shared across all FishingSystem instances)
    static Sprite cachedRodBodySprite;
    static Sprite cachedRodTipSprite;
    static Sprite cachedReelSprite;
    static Sprite cachedHandleSprite;
    static Sprite cachedBobberSprite;

    // Cached catch sprites (created once, reused across catches)
    static Sprite cachedBootSprite;
    static Sprite cachedTreasureSprite;
    static readonly Sprite[] cachedFishSprites = new Sprite[3];
    static readonly Color[] fishSpriteColors = {
        new Color(1f, 0.55f, 0f),
        new Color(0f, 0.81f, 0.82f),
        new Color(1f, 0.41f, 0.71f)
    };

    // Cached GameUI reference (avoid FindFirstObjectByType per catch)
    GameUI cachedGameUI;

    void CreateFishingLine()
    {
        var lineGO = new GameObject("FishingLine");
        lineGO.transform.SetParent(transform);
        fishingLine = lineGO.AddComponent<LineRenderer>();

        fishingLine.startWidth = 0.015f;
        fishingLine.endWidth = 0.01f;
        fishingLine.positionCount = 3;
        if (sharedLineMaterial == null)
            sharedLineMaterial = new Material(Shader.Find("Sprites/Default"));
        fishingLine.material = sharedLineMaterial;
        fishingLine.startColor = new Color(0.8f, 0.8f, 0.8f, 0.8f);
        fishingLine.endColor = new Color(0.7f, 0.7f, 0.7f, 0.6f);
        fishingLine.sortingOrder = 14;
        fishingLine.useWorldSpace = true;
        fishingLine.enabled = false;
    }

    void CreateBobber()
    {
        if (cachedBobberSprite == null)
            cachedBobberSprite = ProceduralSprites.CreateBobber(16, Color.red, Color.white);
        bobber = ProceduralSprites.CreateSpriteObject("Bobber", cachedBobberSprite, new Vector3(2f, -0.5f, 0), transform, 12);
        bobber.transform.localScale = new Vector3(0.7f, 0.7f, 1);
        bobber.SetActive(false);
    }

    void Update()
    {
        if (!initialized) return;

        if (IsLocal)
        {
            HandleInput();
            UpdateState();
        }
        else
        {
            // Remote players run their own visual animations
            UpdateRemoteAnimations();
        }

        UpdateRodPosition();
        UpdateFishingLine();
    }

    /// <summary>
    /// Drives casting/waiting/reeling animations locally for remote players
    /// so they appear just as smooth as the local player.
    /// </summary>
    void UpdateRemoteAnimations()
    {
        stateTimer += Time.deltaTime;

        switch (state)
        {
            case FishingState.Casting:
                castTimer += Time.deltaTime;
                float ct = Mathf.Clamp01(castTimer / castDuration);
                Vector3 pos = Vector3.Lerp(bobberStart, bobberTarget, ct);
                pos.y += Mathf.Sin(ct * Mathf.PI) * 1.5f;
                if (bobber != null) bobber.transform.position = pos;
                if (ct >= 1f)
                {
                    state = FishingState.Waiting;
                    stateTimer = 0;
                    bobberBob = 0;
                }
                break;

            case FishingState.Waiting:
                if (bobber != null)
                {
                    bobberBob += Time.deltaTime;
                    var wPos = bobberTarget;
                    wPos.y += Mathf.Sin(bobberBob * 2f) * 0.02f;
                    if (inputCount > 0)
                    {
                        float nibble = (float)inputCount / InputsToReel;
                        wPos.y += Mathf.Sin(bobberBob * 8f) * 0.04f * nibble;
                    }
                    bobber.transform.position = wPos;
                }
                break;

            case FishingState.Reeling:
                reelTimer += Time.deltaTime;
                float rt = Mathf.Clamp01(reelTimer / 0.8f);
                Vector3 tipPos = GetRodTipWorldPosition();
                if (bobber != null)
                    bobber.transform.position = Vector3.Lerp(bobberTarget, tipPos, rt);
                break;
        }
    }

    void HandleInput()
    {
        if (state != FishingState.Waiting) return;
        if (DesktopPetWindow.IsDraggingWindow) return;

        // Detect any key or any mouse button press this frame
        bool pressed = false;

        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            pressed = true;

        if (!pressed && Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame
                || Mouse.current.rightButton.wasPressedThisFrame
                || Mouse.current.middleButton.wasPressedThisFrame)
                pressed = true;
        }

        if (pressed)
        {
            inputCount++;

            // Bobber reacts to each press
            character?.SetState(FishingCharacter.CharacterState.Excited);

            if (inputCount >= InputsToReel)
            {
                StartReeling();
            }
        }
    }

    // --- State transitions ---

    void StartCasting()
    {
        state = FishingState.Casting;
        stateTimer = 0;
        castTimer = 0;
        inputCount = 0;
        character?.SetState(FishingCharacter.CharacterState.Casting);

        bobberStart = GetRodTipWorldPosition();
        // Bobber lands relative to this panel's world position (not hardcoded origin)
        Vector3 panelOrigin = transform.position;
        bobberTarget = panelOrigin + new Vector3(
            Random.Range(0.5f, 3f),
            Random.Range(-0.8f, -0.3f),
            0
        );

        bobber.SetActive(true);
        fishingLine.enabled = true;

        // Clean up previous display
        if (caughtItemDisplay != null)
        {
            Destroy(caughtItemDisplay);
            caughtItemDisplay = null;
        }
    }

    void EnterWaiting()
    {
        state = FishingState.Waiting;
        stateTimer = 0;
        inputCount = 0;
        bobberBob = 0;
        character?.SetState(FishingCharacter.CharacterState.Waiting);
        bobber.transform.position = bobberTarget;
    }

    void StartReeling()
    {
        state = FishingState.Reeling;
        stateTimer = 0;
        reelTimer = 0;

        // Determine catch result
        didCatch = Random.value < catchChance;
        if (didCatch)
        {
            float r = Random.value;
            if (r < 0.5f)
                lastCatch = CatchType.Fish;
            else if (r < 0.8f)
                lastCatch = CatchType.Boot;
            else
                lastCatch = CatchType.Treasure;
        }

        character?.SetState(FishingCharacter.CharacterState.Reeling);
    }

    void ShowResult()
    {
        if (didCatch)
        {
            state = FishingState.ShowCatch;
            character?.SetState(FishingCharacter.CharacterState.Celebrating);
            ShowCaughtItem(lastCatch);

            if (cachedGameUI == null)
                cachedGameUI = Object.FindFirstObjectByType<GameUI>();
            if (cachedGameUI != null) cachedGameUI.AddCatch(lastCatch);
        }
        else
        {
            state = FishingState.ShowNothing;
            character?.SetState(FishingCharacter.CharacterState.Disappointed);
        }
        stateTimer = 0;
        bobber.SetActive(false);
        fishingLine.enabled = false;
    }

    // --- State updates ---

    void UpdateState()
    {
        stateTimer += Time.deltaTime;

        switch (state)
        {
            case FishingState.Casting:
                UpdateCasting();
                break;
            case FishingState.Waiting:
                UpdateWaiting();
                break;
            case FishingState.Reeling:
                UpdateReeling();
                break;
            case FishingState.ShowCatch:
                if (stateTimer > 2.5f) StartCasting();
                break;
            case FishingState.ShowNothing:
                if (stateTimer > 1.5f) StartCasting();
                break;
        }
    }

    void UpdateCasting()
    {
        castTimer += Time.deltaTime;
        float t = Mathf.Clamp01(castTimer / castDuration);

        Vector3 pos = Vector3.Lerp(bobberStart, bobberTarget, t);
        pos.y += Mathf.Sin(t * Mathf.PI) * 1.5f;
        bobber.transform.position = pos;

        if (t >= 1f)
            EnterWaiting();
    }

    void UpdateWaiting()
    {
        // Bobber gentle bobbing
        bobberBob += Time.deltaTime;
        var pos = bobberTarget;
        pos.y += Mathf.Sin(bobberBob * 2f) * 0.02f;

        // Extra dip on recent input
        if (inputCount > 0)
        {
            float nibbleIntensity = (float)inputCount / InputsToReel;
            pos.y += Mathf.Sin(bobberBob * 8f) * 0.04f * nibbleIntensity;
        }

        bobber.transform.position = pos;

        // After excitement, return to waiting pose
        if (stateTimer > 0.3f && inputCount < InputsToReel)
        {
            if (character != null && character.GetState() == FishingCharacter.CharacterState.Excited)
                character.SetState(FishingCharacter.CharacterState.Waiting);
        }
    }

    void UpdateReeling()
    {
        reelTimer += Time.deltaTime;
        float t = Mathf.Clamp01(reelTimer / 0.8f);

        Vector3 tipPos = GetRodTipWorldPosition();
        bobber.transform.position = Vector3.Lerp(bobberTarget, tipPos, t);

        if (t >= 1f)
            ShowResult();
    }

    // --- Display caught item ---

    void ShowCaughtItem(CatchType type)
    {
        var charPos = character != null ? character.transform.position : Vector3.zero;
        Sprite sprite;
        float scale = 0.8f;

        switch (type)
        {
            case CatchType.Fish:
                int colorIdx = Random.Range(0, 3);
                if (cachedFishSprites[colorIdx] == null)
                    cachedFishSprites[colorIdx] = ProceduralSprites.CreateFishSprite(48, 32, fishSpriteColors[colorIdx]);
                sprite = cachedFishSprites[colorIdx];
                break;
            case CatchType.Boot:
                if (cachedBootSprite == null)
                    cachedBootSprite = CreateBootSprite();
                sprite = cachedBootSprite;
                scale = 0.6f;
                break;
            case CatchType.Treasure:
                if (cachedTreasureSprite == null)
                    cachedTreasureSprite = CreateTreasureSprite();
                sprite = cachedTreasureSprite;
                scale = 0.7f;
                break;
            default:
                sprite = ProceduralSprites.CreateCircle(16, Color.gray);
                break;
        }

        caughtItemDisplay = ProceduralSprites.CreateSpriteObject("CaughtItem", sprite,
            charPos + new Vector3(0.3f, 1.2f, 0), null, 20);
        caughtItemDisplay.transform.SetParent(transform);
        caughtItemDisplay.transform.localScale = new Vector3(scale, scale, 1);
        if (panelLayer >= 0)
            caughtItemDisplay.layer = panelLayer;
    }

    Sprite CreateBootSprite()
    {
        int w = 40, h = 48;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[w * h];
        Color brown = new Color(0.45f, 0.30f, 0.15f);
        Color darkBrown = new Color(0.30f, 0.18f, 0.08f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool inside = false;
                // Boot shaft (upper part)
                if (x >= 10 && x <= 28 && y >= 20 && y <= 45)
                    inside = true;
                // Boot sole (bottom)
                if (x >= 5 && x <= 35 && y >= 2 && y <= 10)
                    inside = true;
                // Boot toe (front)
                if (x >= 25 && x <= 38 && y >= 8 && y <= 22)
                    inside = true;
                // Connection
                if (x >= 10 && x <= 35 && y >= 10 && y <= 22)
                    inside = true;

                if (inside)
                    pixels[y * w + x] = y < 10 ? darkBrown : brown;
                else
                    pixels[y * w + x] = Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
    }

    Sprite CreateTreasureSprite()
    {
        int w = 44, h = 36;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[w * h];
        Color gold = new Color(1f, 0.84f, 0f);
        Color chest = new Color(0.55f, 0.35f, 0.10f);
        Color dark = new Color(0.35f, 0.20f, 0.05f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool inside = false;
                // Chest body
                if (x >= 4 && x <= 40 && y >= 2 && y <= 20)
                    inside = true;
                // Chest lid (rounded top)
                if (x >= 4 && x <= 40 && y >= 20 && y <= 28)
                {
                    float dx = (x - 22f) / 18f;
                    float dy = (y - 20f) / 10f;
                    inside = (dx * dx + dy * dy) <= 1f;
                }

                if (inside)
                {
                    // Clasp in center
                    if (x >= 19 && x <= 25 && y >= 16 && y <= 24)
                        pixels[y * w + x] = gold;
                    else if (y == 20 || y == 2 || x == 4 || x == 40)
                        pixels[y * w + x] = dark;
                    else
                        pixels[y * w + x] = chest;
                }
                else
                {
                    // Sparkle dots around chest
                    if ((x == 2 && y == 30) || (x == 42 && y == 28) || (x == 22 && y == 34))
                        pixels[y * w + x] = new Color(1, 1, 0.5f, 0.8f);
                    else
                        pixels[y * w + x] = Color.clear;
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
    }

    // --- Rod & Line visuals ---

    void UpdateRodPosition()
    {
        if (rod == null || character == null) return;

        Vector3 handPos;
        if (character.HandTransform != null)
            handPos = character.HandTransform.position;
        else
            handPos = character.transform.position + new Vector3(0.3f, 0.4f, 0);

        rod.transform.position = handPos;

        float targetAngle;
        switch (state)
        {
            case FishingState.Waiting:
                targetAngle = 30f;
                break;
            case FishingState.Casting:
                targetAngle = Mathf.Lerp(45f, 20f, castTimer / castDuration);
                break;
            case FishingState.Reeling:
                targetAngle = 45f + Mathf.Sin(reelTimer * 6f) * 10f;
                break;
            default:
                targetAngle = 45f;
                break;
        }

        rod.transform.rotation = Quaternion.Euler(0, 0, targetAngle);
    }

    void UpdateFishingLine()
    {
        if (!fishingLine.enabled) return;

        Vector3 tipPos = GetRodTipWorldPosition();
        Vector3 bobberPos = bobber.transform.position;
        Vector3 mid = (tipPos + bobberPos) / 2f;
        mid.y -= 0.15f;

        fishingLine.SetPosition(0, tipPos);
        fishingLine.SetPosition(1, mid);
        fishingLine.SetPosition(2, bobberPos);
    }

    Vector3 GetRodTipWorldPosition()
    {
        if (rodTip != null)
            return rodTip.transform.position;
        return rod != null ? rod.transform.position + rod.transform.up * 1.5f : Vector3.zero;
    }

    public FishingState GetState() => state;
    public int GetInputCount() => inputCount;
    public int GetInputsRequired() => InputsToReel;
    public CatchType GetLastCatch() => lastCatch;
    public bool GetDidCatch() => didCatch;
    public Vector3 GetBobberPosition() => bobber != null ? bobber.transform.position : Vector3.zero;
    public Vector3 GetBobberTarget() => bobberTarget;

    // --- Network sync for remote players ---

    /// <summary>
    /// Apply a full state snapshot from the network (remote players only).
    /// </summary>
    public void ApplyNetworkState(FishingState newState, int newInputCount,
        Vector3 newBobberPos, bool newDidCatch, CatchType newCatchType)
    {
        if (IsLocal) return;

        if (state != newState)
        {
            // Trigger local animations for the new state
            switch (newState)
            {
                case FishingState.Casting:
                    bobber.SetActive(true);
                    fishingLine.enabled = true;
                    castTimer = 0;
                    bobberStart = GetRodTipWorldPosition();
                    bobberTarget = newBobberPos; // Use network position as cast target
                    if (caughtItemDisplay != null)
                    {
                        Destroy(caughtItemDisplay);
                        caughtItemDisplay = null;
                    }
                    break;
                case FishingState.Waiting:
                    bobberTarget = newBobberPos;
                    bobberBob = 0;
                    break;
                case FishingState.Reeling:
                    reelTimer = 0;
                    bobberTarget = newBobberPos; // Where bobber was before reel-in
                    break;
                case FishingState.ShowCatch:
                    bobber.SetActive(false);
                    fishingLine.enabled = false;
                    ShowCaughtItem(newCatchType);
                    break;
                case FishingState.ShowNothing:
                    bobber.SetActive(false);
                    fishingLine.enabled = false;
                    break;
            }

            state = newState;
            stateTimer = 0;
        }

        inputCount = newInputCount;
    }

    /// <summary>
    /// Update the bobber target for remote Waiting state (for nibble intensity sync).
    /// </summary>
    public void SetRemoteBobberPosition(Vector3 pos)
    {
        if (IsLocal) return;
        if (state == FishingState.Waiting)
            bobberTarget = pos;
    }

    /// <summary>
    /// Update input count for remote player (drives bobber nibble intensity).
    /// </summary>
    public void SetRemoteInputCount(int count)
    {
        if (IsLocal) return;
        inputCount = count;
    }
}
