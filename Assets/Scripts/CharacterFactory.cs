using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Shared factory for creating character visual hierarchies.
/// Used by both GameBootstrap (single player) and NetworkPlayer (multiplayer).
/// Sprites that don't vary per player are cached and shared across all instances.
/// </summary>
public static class CharacterFactory
{
    // Cache for sprites shared across all characters (same color for everyone)
    static readonly Dictionary<string, Sprite> sharedSpriteCache = new();

    static Sprite GetOrCreate(string key, System.Func<Sprite> factory)
    {
        if (!sharedSpriteCache.TryGetValue(key, out var sprite))
        {
            sprite = factory();
            sharedSpriteCache[key] = sprite;
        }
        return sprite;
    }

    /// <summary>
    /// Creates a full character sprite hierarchy and returns the FishingCharacter component.
    /// </summary>
    /// <param name="parent">Optional parent transform.</param>
    /// <param name="position">World position for the character.</param>
    /// <param name="hatColor">Hat color (varies per player).</param>
    /// <param name="shirtColor">Shirt color (varies per player).</param>
    public static FishingCharacter Create(Transform parent, Vector3 position, Color hatColor, Color shirtColor)
    {
        Color skinColor = GameBootstrap.SkinColor;
        Color hairColor = GameBootstrap.HairColor;
        Color overallsColor = GameBootstrap.OverallsColor;
        Color cheekColor = GameBootstrap.CheekColor;
        Color pierDark = GameBootstrap.PierDark;

        var charGO = new GameObject("Character");
        charGO.transform.position = position;
        if (parent != null)
            charGO.transform.SetParent(parent);
        var character = charGO.AddComponent<FishingCharacter>();

        // --- Body (bottom up) ---

        // Legs (shared — same color for all players)
        var legSprite = GetOrCreate("leg", () => ProceduralSprites.CreateRoundedRect(14, 30, 4, overallsColor));
        ProceduralSprites.CreateSpriteObject("LeftLeg", legSprite,
            new Vector3(-0.08f, -0.05f, 0), charGO.transform, 5);
        ProceduralSprites.CreateSpriteObject("RightLeg", legSprite,
            new Vector3(0.08f, -0.05f, 0), charGO.transform, 5);

        // Feet (shared)
        var footSprite = GetOrCreate("foot", () => ProceduralSprites.CreateRoundedRect(18, 10, 3, pierDark));
        ProceduralSprites.CreateSpriteObject("LeftFoot", footSprite,
            new Vector3(-0.08f, -0.2f, 0), charGO.transform, 6);
        ProceduralSprites.CreateSpriteObject("RightFoot", footSprite,
            new Vector3(0.08f, -0.2f, 0), charGO.transform, 6);

        // Torso (shared)
        var torsoSprite = GetOrCreate("torso", () => ProceduralSprites.CreateRoundedRect(36, 35, 6, overallsColor));
        ProceduralSprites.CreateSpriteObject("Torso", torsoSprite,
            new Vector3(0, 0.2f, 0), charGO.transform, 7);

        // Shirt (per-player color)
        var shirtSprite = GetOrCreate($"shirt_{shirtColor}",
            () => ProceduralSprites.CreateRoundedRect(32, 15, 4, shirtColor));
        ProceduralSprites.CreateSpriteObject("Shirt", shirtSprite,
            new Vector3(0, 0.38f, 0), charGO.transform, 6);

        // Arms (shared)
        var armSprite = GetOrCreate("arm", () => ProceduralSprites.CreateRoundedRect(12, 30, 4, skinColor));
        var leftArm = ProceduralSprites.CreateSpriteObject("LeftArm", armSprite,
            new Vector3(-0.22f, 0.22f, 0), charGO.transform, 4);
        leftArm.transform.localRotation = Quaternion.Euler(0, 0, 15);

        var rightArm = ProceduralSprites.CreateSpriteObject("RightArm", armSprite,
            new Vector3(0.22f, 0.25f, 0), charGO.transform, 8);
        rightArm.transform.localRotation = Quaternion.Euler(0, 0, -30);
        character.RightArm = rightArm.transform;

        // Hand (shared)
        var handSprite = GetOrCreate("hand", () => ProceduralSprites.CreateCircle(7, skinColor));
        var hand = ProceduralSprites.CreateSpriteObject("Hand", handSprite,
            new Vector3(0, -0.14f, 0), rightArm.transform, 9);
        character.HandTransform = hand.transform;

        // --- Head (shared) ---
        var headSprite = GetOrCreate("head", () => ProceduralSprites.CreateCircle(28, skinColor));
        var head = ProceduralSprites.CreateSpriteObject("Head", headSprite,
            new Vector3(0, 0.6f, 0), charGO.transform, 10);
        character.HeadTransform = head.transform;

        // Hair (shared)
        var hairBack = GetOrCreate("hairBack", () => ProceduralSprites.CreateSemiCircle(28, hairColor));
        ProceduralSprites.CreateSpriteObject("HairBack", hairBack,
            new Vector3(0, 0.06f, 0), head.transform, 9);

        var bangsSprite = GetOrCreate("hairBangs", () => ProceduralSprites.CreateRoundedRect(50, 14, 5, hairColor));
        ProceduralSprites.CreateSpriteObject("HairBangs", bangsSprite,
            new Vector3(0, 0.12f, 0), head.transform, 12);

        // Hat (per-player color)
        var hatBrim = GetOrCreate($"hatBrim_{hatColor}",
            () => ProceduralSprites.CreateRoundedRect(64, 10, 3, hatColor));
        ProceduralSprites.CreateSpriteObject("HatBrim", hatBrim,
            new Vector3(0, 0.17f, 0), head.transform, 13);
        var hatTop = GetOrCreate($"hatTop_{hatColor}",
            () => ProceduralSprites.CreateRoundedRect(44, 22, 6, hatColor));
        ProceduralSprites.CreateSpriteObject("HatTop", hatTop,
            new Vector3(0, 0.28f, 0), head.transform, 13);

        // Eyes (shared)
        var eyeWhite = GetOrCreate("eyeWhite", () => ProceduralSprites.CreateCircle(9, Color.white));
        var eyeBlack = GetOrCreate("eyeBlack", () => ProceduralSprites.CreateCircle(6, Color.black));
        var eyeShine = GetOrCreate("eyeShine", () => ProceduralSprites.CreateCircle(3, Color.white));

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

        character.LeftEye = leftEye.transform;
        character.RightEye = rightEye.transform;

        // Cheeks (shared)
        var cheekSprite = GetOrCreate("cheek", () => ProceduralSprites.CreateCircle(6, cheekColor));
        ProceduralSprites.CreateSpriteObject("LeftCheek", cheekSprite,
            new Vector3(-0.14f, -0.04f, 0), head.transform, 11);
        ProceduralSprites.CreateSpriteObject("RightCheek", cheekSprite,
            new Vector3(0.14f, -0.04f, 0), head.transform, 11);

        // Mouth (shared)
        var mouthSprite = GetOrCreate("mouth",
            () => ProceduralSprites.CreateRoundedRect(10, 5, 2, new Color(0.9f, 0.4f, 0.4f)));
        var mouth = ProceduralSprites.CreateSpriteObject("Mouth", mouthSprite,
            new Vector3(0, -0.08f, 0), head.transform, 11);
        character.MouthTransform = mouth.transform;

        return character;
    }
}
