using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Factory that creates a complete environment (sky, ocean, waves, pier, clouds, fish)
/// under a given parent transform, with all renderers assigned to a specific layer.
/// Sprites are cached so multiple panels share the same textures.
/// </summary>
public static class PanelEnvironmentFactory
{
    // Sprite cache — identical textures shared across all panels
    static readonly Dictionary<string, Sprite> spriteCache = new();

    /// <summary>
    /// Creates a full panel environment parented under the given transform.
    /// All GameObjects are grouped under an "Environment" container and set to the specified layer.
    /// </summary>
    /// <param name="parent">Root transform for all environment objects.</param>
    /// <param name="layer">Unity layer index for rendering isolation.</param>
    /// <returns>The environment root GameObject (for lifetime management).</returns>
    public static GameObject CreatePanelEnvironment(Transform parent, int layer)
    {
        var envRoot = new GameObject("Environment");
        envRoot.transform.SetParent(parent);
        envRoot.transform.localPosition = Vector3.zero;

        CreateSky(envRoot.transform);
        CreateOcean(envRoot.transform);
        CreatePier(envRoot.transform);
        CreateClouds(envRoot.transform);
        CreateFishSpawner(envRoot.transform, layer);

        // Single recursive pass to set layer on entire environment tree
        PlayerPanel.SetLayerRecursive(envRoot, layer);

        return envRoot;
    }

    static Sprite GetOrCreateSprite(string key, System.Func<Sprite> factory)
    {
        if (!spriteCache.TryGetValue(key, out var sprite))
        {
            sprite = factory();
            spriteCache[key] = sprite;
        }
        return sprite;
    }

    static void CreateSky(Transform parent)
    {
        var sprite = GetOrCreateSprite("sky_gradient",
            () => ProceduralSprites.CreateGradientRect(256, 256, GameBootstrap.SkyTop, GameBootstrap.SkyBottom));
        var sky = ProceduralSprites.CreateSpriteObject("Sky", sprite,
            new Vector3(0, 2.5f, 0), parent, -100);
        sky.transform.localScale = new Vector3(20f / 2.56f, 5f / 2.56f, 1);
    }

    static void CreateOcean(Transform parent)
    {
        // Ocean body
        var oceanSprite = GetOrCreateSprite("ocean_gradient",
            () => ProceduralSprites.CreateGradientRect(256, 256, GameBootstrap.OceanSurface, GameBootstrap.OceanDeep));
        var ocean = ProceduralSprites.CreateSpriteObject("Ocean", oceanSprite,
            new Vector3(0, -2.5f, 0), parent, -90);
        ocean.transform.localScale = new Vector3(20f / 2.56f, 5f / 2.56f, 1);

        // Wave strips
        var wavesParent = new GameObject("Waves");
        wavesParent.transform.SetParent(parent);
        wavesParent.transform.localPosition = Vector3.zero;
        wavesParent.AddComponent<OceanWaves>();

        for (int i = 0; i < 3; i++)
        {
            int idx = i; // capture for lambda
            var waveSprite = GetOrCreateSprite($"wave_{i}",
                () => ProceduralSprites.CreateWaveStrip(512, 32,
                    new Color(GameBootstrap.WaveColor.r, GameBootstrap.WaveColor.g,
                        GameBootstrap.WaveColor.b, 0.6f - idx * 0.15f), idx * 2f));
            var wave = ProceduralSprites.CreateSpriteObject($"Wave_{i}", waveSprite,
                new Vector3(0, -0.1f - i * 0.15f, 0), wavesParent.transform, -85 + i);
            wave.transform.localScale = new Vector3(20f / 5.12f, 0.8f, 1);
        }
    }

    static void CreatePier(Transform parent)
    {
        var pierParent = new GameObject("Pier");
        pierParent.transform.SetParent(parent);
        pierParent.transform.localPosition = new Vector3(-0.5f, 0, 0);

        // Main platform
        var planks = GetOrCreateSprite("pier_platform",
            () => ProceduralSprites.CreateRoundedRect(200, 30, 4, GameBootstrap.PierWood));
        var platform = ProceduralSprites.CreateSpriteObject("Platform", planks,
            new Vector3(0, 0.1f, 0), pierParent.transform, -50);
        platform.transform.localScale = new Vector3(3.5f, 1.2f, 1);

        // Plank lines — single shared sprite
        var lineSprite = GetOrCreateSprite("pier_plankline",
            () => ProceduralSprites.CreateRect(2, 26, GameBootstrap.PierDark));
        for (int i = 0; i < 9; i++)
        {
            ProceduralSprites.CreateSpriteObject($"PlankLine_{i}", lineSprite,
                new Vector3(-1.4f + i * 0.35f, 0.1f, 0), pierParent.transform, -49);
        }

        // Support posts — single shared sprite
        var postSprite = GetOrCreateSprite("pier_post",
            () => ProceduralSprites.CreateRoundedRect(16, 80, 3, GameBootstrap.PierDark));
        for (int i = 0; i < 5; i++)
        {
            ProceduralSprites.CreateSpriteObject($"Post_{i}", postSprite,
                new Vector3(-1.2f + i * 0.6f, -0.35f, 0), pierParent.transform, -55);
        }

        // Railing
        var railSprite = GetOrCreateSprite("pier_rail",
            () => ProceduralSprites.CreateRect(4, 60, GameBootstrap.PierDark));
        ProceduralSprites.CreateSpriteObject("RailLeft", railSprite,
            new Vector3(-0.9f, 0.45f, 0), pierParent.transform, -48);
        ProceduralSprites.CreateSpriteObject("RailRight", railSprite,
            new Vector3(-0.5f, 0.45f, 0), pierParent.transform, -48);
        var railTopSprite = GetOrCreateSprite("pier_railtop",
            () => ProceduralSprites.CreateRect(50, 6, GameBootstrap.PierWood));
        ProceduralSprites.CreateSpriteObject("RailTop", railTopSprite,
            new Vector3(-0.7f, 0.7f, 0), pierParent.transform, -47);
    }

    static void CreateClouds(Transform parent)
    {
        var cloudSprite = GetOrCreateSprite("cloud",
            () => ProceduralSprites.CreateCloud(128, 64));

        var c1 = ProceduralSprites.CreateSpriteObject("Cloud1", cloudSprite,
            new Vector3(-5f, 3.8f, 0), parent, -95);
        c1.transform.localScale = new Vector3(1.5f, 1.5f, 1);
        c1.AddComponent<CloudDrift>();

        var c2 = ProceduralSprites.CreateSpriteObject("Cloud2", cloudSprite,
            new Vector3(2f, 4.2f, 0), parent, -95);
        c2.transform.localScale = new Vector3(1f, 1f, 1);
        c2.AddComponent<CloudDrift>();

        var c3 = ProceduralSprites.CreateSpriteObject("Cloud3", cloudSprite,
            new Vector3(6f, 3.5f, 0), parent, -95);
        c3.transform.localScale = new Vector3(1.2f, 1.2f, 1);
        c3.AddComponent<CloudDrift>();
    }

    static void CreateFishSpawner(Transform parent, int layer)
    {
        var spawnerGO = new GameObject("FishSpawner");
        spawnerGO.transform.SetParent(parent);
        spawnerGO.transform.localPosition = Vector3.zero;
        var fishPool = spawnerGO.AddComponent<FishPool>();
        fishPool.PanelLayer = layer;
    }
}
