using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Networking.Transport.Relay;
using System.Threading.Tasks;

/// <summary>
/// Manages network infrastructure with dual-transport support:
/// - Development/Testing: Unity Relay (no Steam needed, works in Editor)
/// - Production/Steam:    Steam P2P via SteamNetworkingSockets
///
/// The active transport is determined by the STEAM_BUILD define symbol.
/// Add STEAM_BUILD to Player Settings > Scripting Define Symbols for release builds.
/// </summary>
public class NetworkSetup : MonoBehaviour
{
    public static NetworkSetup Instance { get; private set; }

    public enum ConnectionState
    {
        Initializing,
        Ready,
        Creating,
        Joining,
        Connected,
        Error
    }

    public enum TransportMode
    {
        Relay,  // Unity Relay (development/testing)
        Steam   // Steam P2P (production)
    }

    public ConnectionState State { get; private set; } = ConnectionState.Initializing;
    public TransportMode ActiveTransport { get; private set; }
    public string JoinCode { get; private set; } = "";
    public string ErrorMessage { get; private set; } = "";
    public bool IsMultiplayer { get; private set; }
    public bool IsSteamAvailable { get; private set; }

    public int ConnectedPlayers
    {
        get
        {
            if (NetworkManager.Singleton == null) return 0;
            if (!NetworkManager.Singleton.IsServer && !NetworkManager.Singleton.IsClient) return 0;
            return NetworkManager.Singleton.ConnectedClientsIds.Count;
        }
    }

    const int MaxPlayers = 4;
    GameObject playerPrefab;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    async void Start()
    {
        // Determine which transport to use
#if STEAM_BUILD
        IsSteamAvailable = SteamManager.Instance != null && SteamManager.Instance.Initialized;
        if (IsSteamAvailable)
        {
            ActiveTransport = TransportMode.Steam;
            SetupNetworkManager();
            State = ConnectionState.Ready;
        }
        else
        {
            // Steam not available, fall back to Relay
            ActiveTransport = TransportMode.Relay;
            await InitializeRelayServices();
            if (State != ConnectionState.Error)
            {
                SetupNetworkManager();
                State = ConnectionState.Ready;
            }
        }
#else
        ActiveTransport = TransportMode.Relay;
        await InitializeRelayServices();
        if (State != ConnectionState.Error)
        {
            SetupNetworkManager();
            State = ConnectionState.Ready;
        }
#endif
    }

    async Task InitializeRelayServices()
    {
        try
        {
            await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"UGS init failed: {e.Message}");
            ErrorMessage = "服务初始化失败";
            State = ConnectionState.Error;
        }
    }

    void SetupNetworkManager()
    {
        var nmGO = new GameObject("[NetworkManager]");
        DontDestroyOnLoad(nmGO);
        var nm = nmGO.AddComponent<NetworkManager>();
        var transport = nmGO.AddComponent<UnityTransport>();

        // Runtime player prefab:
        // 1. Created ACTIVE so NetworkObject.Awake() scans NetworkBehaviours
        // 2. Registered with NetworkManager
        // 3. Then deactivated to prevent Netcode scene-sync from finding it
        // 4. INetworkPrefabInstanceHandler ensures clones are activated on BOTH sides
        playerPrefab = new GameObject("_PlayerPrefab");
        playerPrefab.AddComponent<NetworkPlayer>();
        playerPrefab.AddComponent<NetworkObject>();
        DontDestroyOnLoad(playerPrefab);

        nm.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = transport,
            ConnectionApproval = true,
            TickRate = 15,
        };

        nm.ConnectionApprovalCallback = (request, response) =>
        {
            response.Approved = true;
            response.CreatePlayerObject = false;
        };

        // Register prefab and custom instantiation handler
        nm.AddNetworkPrefab(playerPrefab);

        // Now deactivate so scene sync ignores it
        playerPrefab.SetActive(false);

        // Register custom handler that activates clones (fixes client-side Awake issue)
        nm.PrefabHandler.AddHandler(playerPrefab, new PlayerPrefabInstanceHandler(playerPrefab));

        nm.OnClientConnectedCallback += OnClientConnected;
        nm.OnClientDisconnectCallback += OnClientDisconnected;
    }

    void OnClientConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;

        // Use PrefabHandler to instantiate (which calls SetActive(true))
        var playerGO = Instantiate(playerPrefab);
        playerGO.SetActive(true);
        playerGO.name = $"Player_{clientId}";

        // Move to active scene so camera can render it
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(
            playerGO, UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        playerGO.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId, true);
        Debug.Log($"Player {clientId} spawned");
    }

    void OnClientDisconnected(ulong clientId)
    {
        Debug.Log($"Player {clientId} disconnected");
    }

    // ========== Relay Transport Methods (Development) ==========

    public async void CreateRoom()
    {
        if (State != ConnectionState.Ready) return;
        State = ConnectionState.Creating;
        IsMultiplayer = true;

        try
        {
            var allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
            JoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            var relayData = new RelayServerData(allocation, "dtls");
            transport.SetRelayServerData(relayData);

            NetworkManager.Singleton.StartHost();
            EnsureGameUI();
            State = ConnectionState.Connected;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Create room failed: {e.Message}");
            ErrorMessage = "创建房间失败";
            State = ConnectionState.Error;
        }
    }

    public async void JoinRoom(string code)
    {
        if (State != ConnectionState.Ready || string.IsNullOrEmpty(code)) return;
        State = ConnectionState.Joining;
        IsMultiplayer = true;

        try
        {
            var joinAllocation = await RelayService.Instance.JoinAllocationAsync(code);

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            var relayData = new RelayServerData(joinAllocation, "dtls");
            transport.SetRelayServerData(relayData);

            NetworkManager.Singleton.StartClient();
            EnsureGameUI();
            State = ConnectionState.Connected;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Join room failed: {e.Message}");
            ErrorMessage = "加入房间失败";
            State = ConnectionState.Error;
        }
    }

    // ========== Steam Transport Methods (Production) ==========

#if STEAM_BUILD
    public void CreateSteamLobby()
    {
        if (State != ConnectionState.Ready) return;
        State = ConnectionState.Creating;
        IsMultiplayer = true;

        SteamLobbyManager.Instance.CreateLobby(MaxPlayers, (success, lobbyId) =>
        {
            if (success)
            {
                // Configure UnityTransport for direct connection (Steam handles NAT)
                NetworkManager.Singleton.StartHost();
                EnsureGameUI();
                State = ConnectionState.Connected;
            }
            else
            {
                ErrorMessage = "创建Steam房间失败";
                State = ConnectionState.Error;
            }
        });
    }

    public void JoinSteamLobby(ulong lobbyId)
    {
        if (State != ConnectionState.Ready) return;
        State = ConnectionState.Joining;
        IsMultiplayer = true;

        SteamLobbyManager.Instance.JoinLobby(lobbyId, (success, hostAddress) =>
        {
            if (success)
            {
                var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                transport.SetConnectionData(hostAddress, 7777);
                NetworkManager.Singleton.StartClient();
                EnsureGameUI();
                State = ConnectionState.Connected;
            }
            else
            {
                ErrorMessage = "加入Steam房间失败";
                State = ConnectionState.Error;
            }
        });
    }

    public void InviteSteamFriend()
    {
        SteamLobbyManager.Instance.OpenFriendInviteOverlay();
    }
#endif

    // ========== Common Methods ==========

    public void StartSinglePlayer()
    {
        IsMultiplayer = false;
        State = ConnectionState.Connected;
        GameBootstrap.Instance.StartSinglePlayer();
    }

    public void ReturnToLobby()
    {
        if (NetworkManager.Singleton != null &&
            (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsClient))
        {
            NetworkManager.Singleton.Shutdown();
        }
#if STEAM_BUILD
        SteamLobbyManager.Instance?.LeaveLobby();
#endif
        IsMultiplayer = false;
        State = ConnectionState.Ready;
        JoinCode = "";
        ErrorMessage = "";
    }

    void EnsureGameUI()
    {
        if (Object.FindFirstObjectByType<GameUI>() == null)
        {
            var uiGO = new GameObject("GameUI");
            uiGO.AddComponent<GameUI>();
        }
    }
}

/// <summary>
/// Custom prefab instance handler that ensures runtime-created prefab clones
/// are activated on BOTH server and client sides.
/// This fixes the issue where SetActive(false) prefabs produce inactive clones
/// whose NetworkObject.Awake() never runs, leaving NetworkBehaviours list empty.
/// </summary>
public class PlayerPrefabInstanceHandler : INetworkPrefabInstanceHandler
{
    readonly GameObject prefab;

    public PlayerPrefabInstanceHandler(GameObject prefab)
    {
        this.prefab = prefab;
    }

    public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
    {
        var go = Object.Instantiate(prefab);
        go.SetActive(true); // Critical: activate so Awake() runs and scans NetworkBehaviours
        go.transform.SetPositionAndRotation(position, rotation);

        // Move to active scene so it's visible to the camera
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(
            go, UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        return go.GetComponent<NetworkObject>();
    }

    public void Destroy(NetworkObject networkObject)
    {
        Object.Destroy(networkObject.gameObject);
    }
}
