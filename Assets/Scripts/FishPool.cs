using UnityEngine;

/// <summary>
/// Spawns and manages fish in the ocean.
/// </summary>
public class FishPool : MonoBehaviour
{
    /// <summary>
    /// Layer to assign to spawned fish. -1 means no layer override (legacy behavior).
    /// </summary>
    public int PanelLayer { get; set; } = -1;

    float spawnTimer;
    float spawnInterval = 3f;
    int maxFish = 8;
    int currentFishCount;

    static readonly Color[] FishColors = {
        new Color(1f, 0.55f, 0f),       // Orange
        new Color(0f, 0.81f, 0.82f),     // Cyan
        new Color(0.20f, 0.80f, 0.20f),  // Green
        new Color(1f, 0.41f, 0.71f),     // Pink
        new Color(1f, 0.84f, 0f),        // Gold
        new Color(0.55f, 0.27f, 0.07f),  // Brown
        new Color(0.58f, 0.44f, 0.86f),  // Purple
        new Color(1f, 0.39f, 0.28f),     // Coral
    };

    void Start()
    {
        // Spawn initial fish
        for (int i = 0; i < 4; i++)
        {
            SpawnFish();
        }
    }

    void Update()
    {
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0;
            spawnInterval = Random.Range(2f, 5f);

            if (currentFishCount < maxFish)
            {
                SpawnFish();
            }
        }
    }

    void SpawnFish()
    {
        var fishGO = new GameObject("Fish");
        fishGO.transform.SetParent(transform);
        var fish = fishGO.AddComponent<SwimmingFish>();

        Color color = FishColors[Random.Range(0, FishColors.Length)];
        float speed = Random.Range(0.3f, 1.0f);
        float direction = Random.value > 0.5f ? 1f : -1f;

        float spawnX = direction > 0 ? -9f : 9f;
        float spawnY = Random.Range(-4f, -1f);
        Vector3 startPos = new Vector3(spawnX, spawnY, 0);

        fish.Initialize(color, speed, startPos, direction);
        fish.SetOwnerPool(this);
        if (PanelLayer >= 0)
            PlayerPanel.SetLayerRecursive(fishGO, PanelLayer);
        currentFishCount++;
    }

    public void OnFishDestroyed()
    {
        currentFishCount--;
        if (currentFishCount < 0) currentFishCount = 0;
    }
}
