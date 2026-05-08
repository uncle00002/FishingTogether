#if STEAM_BUILD
using UnityEngine;
using Steamworks;

/// <summary>
/// Initializes and manages the Steamworks API lifecycle.
/// Must be created before any other Steam-related scripts.
/// 
/// Setup requirements:
/// 1. Download Steamworks.NET from https://github.com/rlabrecque/Steamworks.NET
/// 2. Copy Plugins/ folder to Assets/Plugins/Steamworks.NET/
/// 3. Place steam_appid.txt in project root (480 for testing)
/// 4. Add STEAM_BUILD to Player Settings > Scripting Define Symbols
/// </summary>
public class SteamManager : MonoBehaviour
{
    public static SteamManager Instance { get; private set; }
    public bool Initialized { get; private set; }

    // Use 480 (Spacewar) for testing, replace with your App ID for production
    const uint SteamAppId = 480;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoInit()
    {
        if (Instance != null) return;
        var go = new GameObject("[SteamManager]");
        go.AddComponent<SteamManager>();
        DontDestroyOnLoad(go);
    }

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (!Packsize.Test())
        {
            Debug.LogError("[Steamworks] Packsize test failed. Wrong platform?");
            return;
        }

        if (!DllCheck.Test())
        {
            Debug.LogError("[Steamworks] DllCheck test failed. steam_api64.dll missing?");
            return;
        }

        try
        {
            if (SteamAPI.RestartAppIfNecessary((AppId_t)SteamAppId))
            {
                Debug.Log("[Steam] Restarting through Steam client...");
                Application.Quit();
                return;
            }
        }
        catch (System.DllNotFoundException e)
        {
            Debug.LogError($"[Steam] Steamworks.NET DLL not found: {e.Message}");
            return;
        }

        Initialized = SteamAPI.Init();
        if (!Initialized)
        {
            Debug.LogError("[Steam] SteamAPI.Init() failed. Is Steam running?");
            return;
        }

        Debug.Log($"[Steam] Initialized! User: {SteamFriends.GetPersonaName()} (ID: {SteamUser.GetSteamID()})");
    }

    void Update()
    {
        if (Initialized)
            SteamAPI.RunCallbacks();
    }

    void OnApplicationQuit()
    {
        if (Initialized)
            SteamAPI.Shutdown();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public string GetPlayerName()
    {
        return Initialized ? SteamFriends.GetPersonaName() : "Player";
    }

    public ulong GetSteamId()
    {
        return Initialized ? SteamUser.GetSteamID().m_SteamID : 0;
    }
}
#endif
