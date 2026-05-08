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
        Color skinColor = GameBootstrap.SkinColor;
        Color hairColor = GameBootstrap.HairColor;
        Color hatColor = HatColors[playerIndex % HatColors.Length];
        Color shirtColor = ShirtColors[playerIndex % ShirtColors.Length];
        Color overallsColor = GameBootstrap.OverallsColor;
        Color cheekColor = GameBootstrap.CheekColor;
        Color pierDark = GameBootstrap.PierDark;

        var charGO = new GameObject($"Character_P{playerIndex}");
        charGO.transform.position = position;
        charGO.transform.SetParent(transform);
        Character = charGO.AddComponent<FishingCharacter>();

        // Legs
        var legSprite = ProceduralSprites.CreateRoundedRect(14, 30, 4, overallsColor);
        ProceduralSprites.CreateSpriteObject("LeftLeg", legSprite,
            new Vector3(-0.08f, -0.05f, 0), charGO.transform, 5);
        ProceduralSprites.CreateSpriteObject("RightLeg", legSprite,
            new Vector3(0.08f, -0.05f, 0), charGO.transform, 5);

        // Feet
        var footSprite = ProceduralSprites.CreateRoundedRect(18, 10, 3, pierDark);
        ProceduralSprites.CreateSpriteObject("LeftFoot", footSprite,
            new Vector3(-0.08f, -0.2f, 0), charGO.transform, 6);
        ProceduralSprites.CreateSpriteObject("RightFoot", footSprite,
            new Vector3(0.08f, -0.2f, 0), charGO.transform, 6);

        // Torso
        var torsoSprite = ProceduralSprites.CreateRoundedRect(36, 35, 6, overallsColor);
        ProceduralSprites.CreateSpriteObject("Torso", torsoSprite,
            new Vector3(0, 0.2f, 0), charGO.transform, 7);

        // Shirt
        var shirtSprite = ProceduralSprites.CreateRoundedRect(32, 15, 4, shirtColor);
        ProceduralSprites.CreateSpriteObject("Shirt", shirtSprite,
            new Vector3(0, 0.38f, 0), charGO.transform, 6);

        // Arms
        var armSprite = ProceduralSprites.CreateRoundedRect(12, 30, 4, skinColor);
        var leftArm = ProceduralSprites.CreateSpriteObject("LeftArm", armSprite,
            new Vector3(-0.22f, 0.22f, 0), charGO.transform, 4);
        leftArm.transform.localRotation = Quaternion.Euler(0, 0, 15);

        var rightArm = ProceduralSprites.CreateSpriteObject("RightArm", armSprite,
            new Vector3(0.22f, 0.25f, 0), charGO.transform, 8);
        rightArm.transform.localRotation = Quaternion.Euler(0, 0, -30);
        Character.RightArm = rightArm.transform;

        var handSprite = ProceduralSprites.CreateCircle(7, skinColor);
        var hand = ProceduralSprites.CreateSpriteObject("Hand", handSprite,
            new Vector3(0, -0.14f, 0), rightArm.transform, 9);
        Character.HandTransform = hand.transform;

        // Head
        var headSprite = ProceduralSprites.CreateCircle(28, skinColor);
        var head = ProceduralSprites.CreateSpriteObject("Head", headSprite,
            new Vector3(0, 0.6f, 0), charGO.transform, 10);
        Character.HeadTransform = head.transform;

        var hairBack = ProceduralSprites.CreateSemiCircle(28, hairColor);
        ProceduralSprites.CreateSpriteObject("HairBack", hairBack,
            new Vector3(0, 0.06f, 0), head.transform, 9);

        var bangsSprite = ProceduralSprites.CreateRoundedRect(50, 14, 5, hairColor);
        ProceduralSprites.CreateSpriteObject("HairBangs", bangsSprite,
            new Vector3(0, 0.12f, 0), head.transform, 12);

        // Hat (player-colored)
        var hatBrim = ProceduralSprites.CreateRoundedRect(64, 10, 3, hatColor);
        ProceduralSprites.CreateSpriteObject("HatBrim", hatBrim,
            new Vector3(0, 0.17f, 0), head.transform, 13);
        var hatTop = ProceduralSprites.CreateRoundedRect(44, 22, 6, hatColor);
        ProceduralSprites.CreateSpriteObject("HatTop", hatTop,
            new Vector3(0, 0.28f, 0), head.transform, 13);

        // Eyes
        var eyeWhite = ProceduralSprites.CreateCircle(9, Color.white);
        var eyeBlack = ProceduralSprites.CreateCircle(6, Color.black);
        var eyeShine = ProceduralSprites.CreateCircle(3, Color.white);

        var leftEye = ProceduralSprites.CreateSpriteObject("LeftEyeWhite", eyeWhite,
            new Vector3(-0.08f, 0.02f, 0), head.transform, 11);
        ProceduralSprites.CreateSpriteObject("LeftEyeBlack", eyeBlack,
            new Vector3(0, -0.01f, 0), leftEye.transform, 12);
        ProceduralSprites.CreateSpriteObject("LeftEyeShine", eyeShine,
            new Vector3(0.02f, 0.02f, 0), leftEye.transform, 13);

        var rightEye = ProceduralSprites.CreateSpriteObject("RightEyeWhite", eyeWhite,
            new Vector3(0.08f, 0.02f, 0), head.transform, 11);
        ProceduralSprites.CreateSpriteObject("RightEyeBlack", eyeBlack,
            new Vector3(0, -0.01f, 0), rightEye.transform, 12);
        ProceduralSprites.CreateSpriteObject("RightEyeShine", eyeShine,
            new Vector3(0.02f, 0.02f, 0), rightEye.transform, 13);

        Character.LeftEye = leftEye.transform;
        Character.RightEye = rightEye.transform;

        // Cheeks
        var cheekSprite = ProceduralSprites.CreateCircle(6, cheekColor);
        ProceduralSprites.CreateSpriteObject("LeftCheek", cheekSprite,
            new Vector3(-0.14f, -0.04f, 0), head.transform, 11);
        ProceduralSprites.CreateSpriteObject("RightCheek", cheekSprite,
            new Vector3(0.14f, -0.04f, 0), head.transform, 11);

        // Mouth
        var mouthSprite = ProceduralSprites.CreateRoundedRect(10, 5, 2, new Color(0.9f, 0.4f, 0.4f));
        var mouth = ProceduralSprites.CreateSpriteObject("Mouth", mouthSprite,
            new Vector3(0, -0.08f, 0), head.transform, 11);
        Character.MouthTransform = mouth.transform;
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
