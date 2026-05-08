using UnityEngine;

/// <summary>
/// Simple UI for score display and game hints.
/// </summary>
public class GameUI : MonoBehaviour
{
    int fishCount;
    int bootCount;
    int treasureCount;
    GUIStyle scoreStyle;
    GUIStyle hintStyle;
    GUIStyle shadowStyle;
    GUIStyle progressStyle;
    string currentHint = "按任意键开始钓鱼!";

    FishingSystem fishingSystem;

    void Start()
    {
        fishingSystem = Object.FindFirstObjectByType<FishingSystem>();
    }

    void OnGUI()
    {
        InitStyles();

        // Score display (top-right) - show counts per type
        string scoreText = $"鱼×{fishCount} 靴×{bootCount} 宝×{treasureCount}";
        var scoreRect = new Rect(Screen.width - 210, 8, 200, 30);
        var shadowRect = new Rect(scoreRect.x + 1, scoreRect.y + 1, scoreRect.width, scoreRect.height);
        GUI.Label(shadowRect, scoreText, shadowStyle);
        GUI.Label(scoreRect, scoreText, scoreStyle);

        // Title (top-left)
        var titleRect = new Rect(10, 8, 200, 30);
        GUI.Label(new Rect(11, 9, 200, 30), "钓鱼乐", shadowStyle);
        GUI.Label(titleRect, "钓鱼乐", scoreStyle);

        // Input progress bar (when waiting)
        if (fishingSystem != null && fishingSystem.GetState() == FishingSystem.FishingState.Waiting)
        {
            int count = fishingSystem.GetInputCount();
            int total = fishingSystem.GetInputsRequired();
            string progress = "";
            for (int i = 0; i < total; i++)
                progress += i < count ? "●" : "○";
            float barWidth = 150;
            var barRect = new Rect((Screen.width - barWidth) / 2, Screen.height - 65, barWidth, 30);
            GUI.Label(barRect, progress, progressStyle);
        }

        // Hint (bottom-center)
        UpdateHint();
        if (!string.IsNullOrEmpty(currentHint))
        {
            float hintWidth = 380;
            var hintRect = new Rect((Screen.width - hintWidth) / 2, Screen.height - 38, hintWidth, 30);
            GUI.Label(hintRect, currentHint, hintStyle);
        }
    }

    void InitStyles()
    {
        if (scoreStyle != null) return;

        scoreStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight
        };
        scoreStyle.normal.textColor = Color.white;

        shadowStyle = new GUIStyle(scoreStyle);
        shadowStyle.normal.textColor = new Color(0, 0, 0, 0.5f);

        hintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        hintStyle.normal.textColor = new Color(1, 1, 1, 0.9f);

        progressStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            alignment = TextAnchor.MiddleCenter
        };
        progressStyle.normal.textColor = new Color(1, 1, 0.3f);
    }

    void UpdateHint()
    {
        if (fishingSystem == null) return;

        switch (fishingSystem.GetState())
        {
            case FishingSystem.FishingState.Casting:
                currentHint = "";
                break;
            case FishingSystem.FishingState.Waiting:
                int remaining = fishingSystem.GetInputsRequired() - fishingSystem.GetInputCount();
                currentHint = $"按任意键收竿! 还需 {remaining} 次";
                break;
            case FishingSystem.FishingState.Reeling:
                currentHint = "收竿中...";
                break;
            case FishingSystem.FishingState.ShowCatch:
                string itemName = fishingSystem.GetLastCatch() switch
                {
                    FishingSystem.CatchType.Fish => "一条鱼",
                    FishingSystem.CatchType.Boot => "一只靴子",
                    FishingSystem.CatchType.Treasure => "宝箱",
                    _ => "???"
                };
                currentHint = $"钓到了 {itemName}!";
                break;
            case FishingSystem.FishingState.ShowNothing:
                currentHint = "什么也没钓到...";
                break;
        }
    }

    public void AddCatch(FishingSystem.CatchType type)
    {
        switch (type)
        {
            case FishingSystem.CatchType.Fish: fishCount++; break;
            case FishingSystem.CatchType.Boot: bootCount++; break;
            case FishingSystem.CatchType.Treasure: treasureCount++; break;
        }
    }
}
