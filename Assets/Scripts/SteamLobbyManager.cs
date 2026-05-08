#if STEAM_BUILD
using UnityEngine;
using Steamworks;
using System;

/// <summary>
/// Manages Steam Lobby operations:
/// - Create/Join/Leave lobbies
/// - Steam friend invite overlay
/// - Handle game invites from friends
/// 
/// Steam Lobby flow:
/// 1. Host creates lobby → gets LobbyID
/// 2. Host invites friends via Steam overlay
/// 3. Friend accepts → Steam launches game with +connect_lobby <id>
/// 4. Client joins lobby → reads host address → connects via Netcode
/// </summary>
public class SteamLobbyManager : MonoBehaviour
{
    public static SteamLobbyManager Instance { get; private set; }

    public ulong CurrentLobbyId { get; private set; }
    public bool IsInLobby => CurrentLobbyId != 0;

    // Callbacks
    Action<bool, ulong> onLobbyCreated;
    Action<bool, string> onLobbyJoined;

    // Steamworks callbacks
    Callback<LobbyCreated_t> lobbyCreatedCallback;
    Callback<LobbyEnter_t> lobbyEnteredCallback;
    Callback<GameLobbyJoinRequested_t> lobbyJoinRequestedCallback;
    Callback<LobbyMatchList_t> lobbyMatchListCallback;

    const string HostAddressKey = "HostAddress";
    const string GameIdKey = "FishingTogether";

    void Awake()
    {
        if (Instance != null) { Destroy(this); return; }
        Instance = this;
    }

    void Start()
    {
        if (!SteamManager.Instance.Initialized) return;

        lobbyCreatedCallback = Callback<LobbyCreated_t>.Create(OnLobbyCreated);
        lobbyEnteredCallback = Callback<LobbyEnter_t>.Create(OnLobbyEntered);
        lobbyJoinRequestedCallback = Callback<GameLobbyJoinRequested_t>.Create(OnGameLobbyJoinRequested);

        // Check if launched from a friend invite (command line arg)
        CheckCommandLineJoin();
    }

    void CheckCommandLineJoin()
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "+connect_lobby" && ulong.TryParse(args[i + 1], out ulong lobbyId))
            {
                Debug.Log($"[Steam] Joining lobby from invite: {lobbyId}");
                JoinLobby(lobbyId, null);
                break;
            }
        }
    }

    // --- Create Lobby ---

    public void CreateLobby(int maxPlayers, Action<bool, ulong> callback)
    {
        onLobbyCreated = callback;
        SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, maxPlayers);
    }

    void OnLobbyCreated(LobbyCreated_t result)
    {
        if (result.m_eResult != EResult.k_EResultOK)
        {
            Debug.LogError($"[Steam] Lobby creation failed: {result.m_eResult}");
            onLobbyCreated?.Invoke(false, 0);
            return;
        }

        CurrentLobbyId = result.m_ulSteamIDLobby;

        // Store host info in lobby metadata
        var lobbyId = new CSteamID(CurrentLobbyId);
        SteamMatchmaking.SetLobbyData(lobbyId, HostAddressKey,
            SteamUser.GetSteamID().ToString());
        SteamMatchmaking.SetLobbyData(lobbyId, GameIdKey, "1");
        SteamMatchmaking.SetLobbyData(lobbyId, "name",
            $"{SteamFriends.GetPersonaName()}的钓鱼房间");

        Debug.Log($"[Steam] Lobby created: {CurrentLobbyId}");
        onLobbyCreated?.Invoke(true, CurrentLobbyId);
    }

    // --- Join Lobby ---

    public void JoinLobby(ulong lobbyId, Action<bool, string> callback)
    {
        onLobbyJoined = callback;
        SteamMatchmaking.JoinLobby(new CSteamID(lobbyId));
    }

    void OnLobbyEntered(LobbyEnter_t result)
    {
        CurrentLobbyId = result.m_ulSteamIDLobby;

        if (result.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
        {
            Debug.LogError($"[Steam] Failed to join lobby: {result.m_EChatRoomEnterResponse}");
            onLobbyJoined?.Invoke(false, "");
            CurrentLobbyId = 0;
            return;
        }

        // If we're not the host, get the host's address
        var lobbyCSteamId = new CSteamID(CurrentLobbyId);
        string hostAddress = SteamMatchmaking.GetLobbyData(lobbyCSteamId, HostAddressKey);

        Debug.Log($"[Steam] Joined lobby: {CurrentLobbyId}, host: {hostAddress}");
        onLobbyJoined?.Invoke(true, hostAddress);
    }

    // --- Friend Invite ---

    /// <summary>
    /// Opens the Steam overlay to invite friends to the current lobby.
    /// </summary>
    public void OpenFriendInviteOverlay()
    {
        if (!IsInLobby)
        {
            Debug.LogWarning("[Steam] Cannot invite: not in a lobby");
            return;
        }
        SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(CurrentLobbyId));
    }

    /// <summary>
    /// Called by Steam when the user accepts a game invite from a friend.
    /// </summary>
    void OnGameLobbyJoinRequested(GameLobbyJoinRequested_t request)
    {
        Debug.Log($"[Steam] Join request from friend, lobby: {request.m_steamIDLobby}");

        // Auto-join the lobby
        JoinLobby(request.m_steamIDLobby.m_SteamID, (success, hostAddress) =>
        {
            if (success && NetworkSetup.Instance != null)
            {
                NetworkSetup.Instance.JoinSteamLobby(CurrentLobbyId);
            }
        });
    }

    // --- Leave Lobby ---

    public void LeaveLobby()
    {
        if (IsInLobby)
        {
            SteamMatchmaking.LeaveLobby(new CSteamID(CurrentLobbyId));
            CurrentLobbyId = 0;
        }
    }

    void OnDestroy()
    {
        LeaveLobby();
        if (Instance == this)
            Instance = null;
    }

    // --- Lobby Member Info ---

    public int GetLobbyMemberCount()
    {
        if (!IsInLobby) return 0;
        return SteamMatchmaking.GetNumLobbyMembers(new CSteamID(CurrentLobbyId));
    }

    public string GetLobbyMemberName(int index)
    {
        if (!IsInLobby) return "";
        var memberId = SteamMatchmaking.GetLobbyMemberByIndex(new CSteamID(CurrentLobbyId), index);
        return SteamFriends.GetFriendPersonaName(memberId);
    }
}
#endif
