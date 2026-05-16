using UnityEngine;
using Unity.Netcode;

/// <summary>
/// Per-player NetworkBehaviour. Spawned for each connected player.
/// - Owner: runs local FishingSystem, syncs state to NetworkVariables
/// - Remote: applies NetworkVariables to drive character visuals
/// </summary>
public class NetworkPlayer : NetworkBehaviour
{
    public static NetworkPlayer LocalPlayer { get; private set; }

    // --- Synced state (owner-write, everyone-read) ---
    public NetworkVariable<int> NetFishingState = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> NetCharacterState = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> NetInputCount = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<Vector3> NetBobberPos = new(Vector3.zero,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<Vector3> NetBobberTarget = new(Vector3.zero,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> NetDidCatch = new(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> NetCatchType = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> NetFishScore = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> NetBootScore = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> NetTreasureScore = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public FishingSystem FishingSystem { get; private set; }
    public FishingCharacter Character { get; private set; }

    // Player appearance per index
    static readonly Color[] HatColors = {
        new Color(0.42f, 0.56f, 0.14f),  // Green
        new Color(0.85f, 0.25f, 0.25f),  // Red
        new Color(0.25f, 0.41f, 0.88f),  // Blue
        new Color(0.85f, 0.60f, 0.10f),  // Orange
    };
    static readonly Color[] ShirtColors = {
        new Color(1f, 0.84f, 0f),        // Yellow
        new Color(0.90f, 0.50f, 0.50f),  // Pink
        new Color(0.50f, 0.85f, 0.50f),  // Light Green
        new Color(0.70f, 0.50f, 0.90f),  // Purple
    };

    // Spawn positions on pier
    static readonly Vector3[] SpawnPositions = {
        new Vector3(-1.5f, 0.2f, 0),
        new Vector3(-0.3f, 0.2f, 0),
        new Vector3(0.8f, 0.2f, 0),
        new Vector3(1.9f, 0.2f, 0),
    };

    // Track previous states for change detection
    FishingSystem.FishingState prevFishingState;
    int lastRemoteCharState = -1;
    FishingSystem.FishingState lastRemoteFishState = (FishingSystem.FishingState)(-1);

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            LocalPlayer = this;

        int playerIndex = GetPlayerIndex();
        Vector3 spawnPos = SpawnPositions[playerIndex % SpawnPositions.Length];

        // Position the NetworkPlayer object itself
        transform.position = spawnPos;

        CreateCharacterVisuals(spawnPos, playerIndex);
        CreateFishingSystem();
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner && LocalPlayer == this)
            LocalPlayer = null;
    }

    int GetPlayerIndex()
    {
        int index = 0;
        if (NetworkManager.Singleton != null)
        {
            foreach (var id in NetworkManager.Singleton.ConnectedClientsIds)
            {
                if (id == OwnerClientId) break;
                index++;
            }
        }
        return index;
    }

    void CreateCharacterVisuals(Vector3 position, int playerIndex)
    {
        Color hatColor = HatColors[playerIndex % HatColors.Length];
        Color shirtColor = ShirtColors[playerIndex % ShirtColors.Length];
        Character = CharacterFactory.Create(transform, position, hatColor, shirtColor);
    }

    void CreateFishingSystem()
    {
        var fishingGO = new GameObject("FishingSystem");
        fishingGO.transform.SetParent(transform);
        FishingSystem = fishingGO.AddComponent<FishingSystem>();
        FishingSystem.Initialize(Character, IsOwner);
    }

    void Update()
    {
        if (!IsSpawned || FishingSystem == null || Character == null) return;

        if (IsOwner)
            SyncStateOut();
        else
            ApplyRemoteState();
    }

    void SyncStateOut()
    {
        var curState = FishingSystem.GetState();

        NetFishingState.Value = (int)curState;
        NetCharacterState.Value = (int)Character.GetState();
        NetInputCount.Value = FishingSystem.GetInputCount();
        NetBobberPos.Value = FishingSystem.GetBobberPosition();
        NetBobberTarget.Value = FishingSystem.GetBobberTarget();

        // Detect catch events
        if (curState == FishingSystem.FishingState.ShowCatch &&
            prevFishingState != FishingSystem.FishingState.ShowCatch)
        {
            var catchType = FishingSystem.GetLastCatch();
            NetDidCatch.Value = true;
            NetCatchType.Value = (int)catchType;
            switch (catchType)
            {
                case FishingSystem.CatchType.Fish: NetFishScore.Value++; break;
                case FishingSystem.CatchType.Boot: NetBootScore.Value++; break;
                case FishingSystem.CatchType.Treasure: NetTreasureScore.Value++; break;
            }
        }
        else if (curState == FishingSystem.FishingState.ShowNothing &&
                 prevFishingState != FishingSystem.FishingState.ShowNothing)
        {
            NetDidCatch.Value = false;
        }

        prevFishingState = curState;
    }

    void ApplyRemoteState()
    {
        var newFishState = (FishingSystem.FishingState)NetFishingState.Value;
        if (newFishState != lastRemoteFishState)
        {
            FishingSystem.ApplyNetworkState(
                newFishState,
                NetInputCount.Value,
                NetBobberTarget.Value,
                NetDidCatch.Value,
                (FishingSystem.CatchType)NetCatchType.Value
            );
            lastRemoteFishState = newFishState;
        }
        else
        {
            // Update input count and bobber target for waiting animations
            FishingSystem.SetRemoteInputCount(NetInputCount.Value);
            FishingSystem.SetRemoteBobberPosition(NetBobberTarget.Value);
        }

        // Apply character animation state on change
        int charState = NetCharacterState.Value;
        if (charState != lastRemoteCharState)
        {
            Character.SetState((FishingCharacter.CharacterState)charState);
            lastRemoteCharState = charState;
        }
    }
}
