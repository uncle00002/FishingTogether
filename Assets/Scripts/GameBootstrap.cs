using UnityEngine;

/// <summary>
/// Auto-bootstraps the entire fishing game scene at runtime.
/// No manual scene setup needed - just hit Play.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    public static GameBootstrap Instance { get; private set; }

    // Color palette (public for NetworkPlayer character creation)
    public static readonly Color SkyTop = new Color(0.53f, 0.81f, 0.92f);
    public static readonly Color SkyBottom = new Color(0.75f, 0.91f, 0.97f);
    public static readonly Color OceanSurface = new Color(0.29f, 0.56f, 0.85f);
    public static readonly Color OceanDeep = new Color(0.10f, 0.23f, 0.36f);
    public static readonly Color WaveColor = new Color(0.42f, 0.71f, 1f, 0.9f);
    public static readonly Color PierWood = new Color(0.55f, 0.41f, 0.08f);
    public static readonly Color PierDark = new Color(0.40f, 0.26f, 0.13f);
    public static readonly Color SkinColor = new Color(1f, 0.84f, 0.71f);
    public static readonly Color HairColor = new Color(0.29f, 0.16f, 0.06f);
    public static readonly Color HatColor = new Color(0.42f, 0.56f, 0.14f);
    public static readonly Color ShirtColor = new Color(1f, 0.84f, 0f);
    public static readonly Color OverallsColor = new Color(0.25f, 0.41f, 0.88f);
    public static readonly Color CheekColor = new Color(1f, 0.6f, 0.6f, 0.5f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoInit()
    {
        var go = new GameObject("[GameBootstrap]");
        go.AddComponent<GameBootstrap>();
    }

    void Awake()
    {
        Instance = this;
        SetupCamera();
        CreateSky();
        CreateOcean();
        CreatePier();
        CreateFishSpawner();
        CreateClouds();
        CreatePanelManager();
        CreateNetworkSetup();
    }

    void CreatePanelManager()
    {
        var go = new GameObject("[PanelManager]");
        go.AddComponent<PanelManager>();
    }

    /// <summary>
    /// Called when user chooses single player mode.
    /// Creates character and fishing system the old-fashioned way.
    /// </summary>
    public void StartSinglePlayer()
    {
        CreateCharacter();
        CreateFishingSystem();
        CreateUI();
    }

    void CreateNetworkSetup()
    {
        var netGO = new GameObject("[NetworkSetup]");
        netGO.AddComponent<NetworkSetup>();
        netGO.AddComponent<LobbyUI>();
#if STEAM_BUILD
        netGO.AddComponent<SteamLobbyManager>();
#endif
    }

    void SetupCamera()
    {
        var cam = Camera.main;
        if (cam == null) return;
        cam.orthographic = true;
        cam.orthographicSize = 4.0f; // Wider view for multiplayer
        cam.transform.position = new Vector3(0.5f, 0.3f, -10);
        cam.backgroundColor = SkyTop;
    }

    void CreateSky()
    {
        var sprite = ProceduralSprites.CreateGradientRect(256, 256, SkyTop, SkyBottom);
        var sky = ProceduralSprites.CreateSpriteObject("Sky", sprite, new Vector3(0, 2.5f, 0), null, -100);
        sky.transform.localScale = new Vector3(20f / 2.56f, 5f / 2.56f, 1);
    }

    void CreateOcean()
    {
        // Ocean body
        var oceanSprite = ProceduralSprites.CreateGradientRect(256, 256, OceanSurface, OceanDeep);
        var ocean = ProceduralSprites.CreateSpriteObject("Ocean", oceanSprite, new Vector3(0, -2.5f, 0), null, -90);
        ocean.transform.localScale = new Vector3(20f / 2.56f, 5f / 2.56f, 1);

        // Wave strips
        var wavesParent = new GameObject("Waves");
        wavesParent.transform.position = Vector3.zero;
        var waveCtrl = wavesParent.AddComponent<OceanWaves>();

        for (int i = 0; i < 3; i++)
        {
            var waveSprite = ProceduralSprites.CreateWaveStrip(512, 32,
                new Color(WaveColor.r, WaveColor.g, WaveColor.b, 0.6f - i * 0.15f), i * 2f);
            var wave = ProceduralSprites.CreateSpriteObject($"Wave_{i}", waveSprite,
                new Vector3(0, -0.1f - i * 0.15f, 0), wavesParent.transform, -85 + i);
            wave.transform.localScale = new Vector3(20f / 5.12f, 0.8f, 1);
        }
    }

    void CreatePier()
    {
        var pierParent = new GameObject("Pier");
        pierParent.transform.position = new Vector3(-0.5f, 0, 0);

        // Main platform (wider for multiplayer - up to 4 players)
        var planks = ProceduralSprites.CreateRoundedRect(200, 30, 4, PierWood);
        var platform = ProceduralSprites.CreateSpriteObject("Platform", planks,
            new Vector3(0, 0.1f, 0), pierParent.transform, -50);
        platform.transform.localScale = new Vector3(3.5f, 1.2f, 1);

        // Plank lines on platform
        for (int i = 0; i < 9; i++)
        {
            var line = ProceduralSprites.CreateRect(2, 26, PierDark);
            ProceduralSprites.CreateSpriteObject($"PlankLine_{i}", line,
                new Vector3(-1.4f + i * 0.35f, 0.1f, 0), pierParent.transform, -49);
        }

        // Support posts
        var postSprite = ProceduralSprites.CreateRoundedRect(16, 80, 3, PierDark);
        for (int i = 0; i < 5; i++)
        {
            var post = ProceduralSprites.CreateSpriteObject($"Post_{i}", postSprite,
                new Vector3(-1.2f + i * 0.6f, -0.35f, 0), pierParent.transform, -55);
        }

        // Railing on left side
        var railSprite = ProceduralSprites.CreateRect(4, 60, PierDark);
        ProceduralSprites.CreateSpriteObject("RailLeft", railSprite,
            new Vector3(-0.9f, 0.45f, 0), pierParent.transform, -48);
        ProceduralSprites.CreateSpriteObject("RailRight", railSprite,
            new Vector3(-0.5f, 0.45f, 0), pierParent.transform, -48);
        var railTopSprite = ProceduralSprites.CreateRect(50, 6, PierWood);
        ProceduralSprites.CreateSpriteObject("RailTop", railTopSprite,
            new Vector3(-0.7f, 0.7f, 0), pierParent.transform, -47);
    }

    void CreateCharacter()
    {
        CharacterFactory.Create(null, new Vector3(-1.2f, 0.2f, 0), HatColor, ShirtColor);
    }

    void CreateFishingSystem()
    {
        var fishingGO = new GameObject("FishingSystem");
        fishingGO.AddComponent<FishingSystem>();
    }

    void CreateFishSpawner()
    {
        var spawnerGO = new GameObject("FishSpawner");
        spawnerGO.AddComponent<FishPool>();
    }

    void CreateUI()
    {
        var uiGO = new GameObject("GameUI");
        uiGO.AddComponent<GameUI>();
    }

    void CreateClouds()
    {
        var cloudSprite = ProceduralSprites.CreateCloud(128, 64);

        var c1 = ProceduralSprites.CreateSpriteObject("Cloud1", cloudSprite, new Vector3(-5f, 3.8f, 0), null, -95);
        c1.transform.localScale = new Vector3(1.5f, 1.5f, 1);
        c1.AddComponent<CloudDrift>();

        var c2 = ProceduralSprites.CreateSpriteObject("Cloud2", cloudSprite, new Vector3(2f, 4.2f, 0), null, -95);
        c2.transform.localScale = new Vector3(1f, 1f, 1);
        c2.AddComponent<CloudDrift>();

        var c3 = ProceduralSprites.CreateSpriteObject("Cloud3", cloudSprite, new Vector3(6f, 3.5f, 0), null, -95);
        c3.transform.localScale = new Vector3(1.2f, 1.2f, 1);
        c3.AddComponent<CloudDrift>();
    }
}

/// <summary>
/// Simple cloud drifting behavior. Uses localPosition for panel-relative movement.
/// </summary>
public class CloudDrift : MonoBehaviour
{
    float speed;

    void Start()
    {
        speed = Random.Range(0.1f, 0.3f);
    }

    void Update()
    {
        var pos = transform.localPosition;
        pos.x += speed * Time.deltaTime;
        if (pos.x > 12f)
            pos.x = -12f;
        transform.localPosition = pos;
    }
}
