using UnityEngine;

/// <summary>
/// OnGUI-based lobby screen with dual-mode support:
/// - Relay mode: Create room (Join Code) / Join room by code
/// - Steam mode: Create lobby / Invite Steam friends / Accept invites
/// </summary>
public class LobbyUI : MonoBehaviour
{
    string joinCode = "";
    bool isVisible = true;

    GUIStyle titleStyle;
    GUIStyle buttonStyle;
    GUIStyle buttonSteamStyle;
    GUIStyle labelStyle;
    GUIStyle inputStyle;
    GUIStyle codeStyle;
    GUIStyle infoStyle;
    GUIStyle infoButtonStyle;
    bool stylesInit;

    void OnGUI()
    {
        if (!isVisible) return;

        InitStyles();

        var setup = NetworkSetup.Instance;
        if (setup == null) return;

        float w = Screen.width;
        float h = Screen.height;
        float panelW = 300;
        float panelH = 380;
        float x = (w - panelW) / 2;
        float y = (h - panelH) / 2;

        // Background overlay
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Panel background
        GUI.color = new Color(0.15f, 0.25f, 0.4f, 0.95f);
        GUI.DrawTexture(new Rect(x - 10, y - 10, panelW + 20, panelH + 20), Texture2D.whiteTexture);
        GUI.color = Color.white;

        switch (setup.State)
        {
            case NetworkSetup.ConnectionState.Initializing:
                GUI.Label(new Rect(x, y + 50, panelW, 30), "正在初始化...", labelStyle);
                break;

            case NetworkSetup.ConnectionState.Ready:
                DrawReadyScreen(x, y, panelW, setup);
                break;

            case NetworkSetup.ConnectionState.Creating:
                GUI.Label(new Rect(x, y + 50, panelW, 30), "正在创建房间...", labelStyle);
                break;

            case NetworkSetup.ConnectionState.Joining:
                GUI.Label(new Rect(x, y + 50, panelW, 30), "正在加入房间...", labelStyle);
                break;

            case NetworkSetup.ConnectionState.Connected:
                if (setup.IsMultiplayer)
                    DrawConnectedScreen(x, y, panelW, setup);
                else
                    isVisible = false;
                break;

            case NetworkSetup.ConnectionState.Error:
                DrawErrorScreen(x, y, panelW, setup);
                break;
        }
    }

    void DrawReadyScreen(float x, float y, float w, NetworkSetup setup)
    {
        GUI.Label(new Rect(x, y, w, 40), "钓鱼乐", titleStyle);

        float btnW = 220;
        float btnH = 36;
        float btnX = x + (w - btnW) / 2;
        float curY = y + 50;

        // Single player
        if (GUI.Button(new Rect(btnX, curY, btnW, btnH), "单人游戏", buttonStyle))
            setup.StartSinglePlayer();
        curY += 50;

        // --- Steam mode ---
#if STEAM_BUILD
        if (setup.IsSteamAvailable)
        {
            GUI.Label(new Rect(x, curY, w, 20), "── Steam 联机 ──", labelStyle);
            curY += 25;

            if (GUI.Button(new Rect(btnX, curY, btnW, btnH), "创建房间 (Steam)", buttonSteamStyle))
                setup.CreateSteamLobby();
            curY += 50;
        }
#endif

        // --- Relay mode (always available) ---
        string relayLabel = setup.IsSteamAvailable ? "── 房间号联机 ──" : "── 多人联机 ──";
        GUI.Label(new Rect(x, curY, w, 20), relayLabel, labelStyle);
        curY += 25;

        if (GUI.Button(new Rect(btnX, curY, btnW, btnH), "创建房间 (房间号)", buttonStyle))
            setup.CreateRoom();
        curY += 45;

        // Join room by code
        GUI.Label(new Rect(x, curY, w, 20), "输入房间号:", labelStyle);
        curY += 22;
        float inputW = btnW - 55;
        joinCode = GUI.TextField(new Rect(btnX, curY, inputW, 28), joinCode, 8, inputStyle);
        joinCode = joinCode.ToUpper().Trim();
        if (GUI.Button(new Rect(btnX + inputW + 5, curY, 50, 28), "粘贴", buttonStyle))
        {
            string clip = GUIUtility.systemCopyBuffer;
            if (!string.IsNullOrEmpty(clip))
                joinCode = clip.ToUpper().Trim();
        }
        curY += 33;

        if (GUI.Button(new Rect(btnX, curY, btnW, btnH), "加入房间", buttonStyle))
        {
            if (!string.IsNullOrEmpty(joinCode))
                setup.JoinRoom(joinCode);
        }

        // Mode indicator
        string modeText = setup.IsSteamAvailable ? "Steam 已连接" : "开发模式 (Relay)";
        GUI.Label(new Rect(x, y + panelHeight() - 30, w, 20), modeText, infoStyle);

        // Display mode button (bottom-right corner of panel)
        string dispLabel = "显示: " + DesktopPetWindow.GetModeLabel();
        if (GUI.Button(new Rect(x + w - 130, y + panelHeight() - 55, 130, 22), dispLabel, infoButtonStyle))
            DesktopPetWindow.CycleMode();
    }

    void DrawConnectedScreen(float x, float y, float w, NetworkSetup setup)
    {
        GUI.Label(new Rect(x, y, w, 40), "已连接!", titleStyle);
        float btnW = 220;
        float btnX = x + (w - btnW) / 2;
        float curY = y + 50;

        // Show join code for Relay host
        if (!string.IsNullOrEmpty(setup.JoinCode))
        {
            GUI.Label(new Rect(x, curY, w, 20), "房间号 (分享给朋友):", labelStyle);
            curY += 25;
            GUI.Label(new Rect(x, curY, w - 60, 35), setup.JoinCode, codeStyle);
            if (GUI.Button(new Rect(x + w - 55, curY + 2, 50, 30), "复制", buttonStyle))
                GUIUtility.systemCopyBuffer = setup.JoinCode;
            curY += 40;
        }

        // Player count
        GUI.Label(new Rect(x, curY, w, 20),
            $"玩家数: {setup.ConnectedPlayers}", labelStyle);
        curY += 30;

        // Steam invite button
#if STEAM_BUILD
        if (setup.IsSteamAvailable && setup.ActiveTransport == NetworkSetup.TransportMode.Steam)
        {
            if (GUI.Button(new Rect(btnX, curY, btnW, 36), "邀请Steam好友", buttonSteamStyle))
                setup.InviteSteamFriend();
            curY += 45;
        }
#endif

        // Start game
        if (GUI.Button(new Rect(btnX, curY, btnW, 40), "开始钓鱼!", buttonStyle))
            isVisible = false;
        curY += 50;

        // Return
        if (GUI.Button(new Rect(btnX, curY, btnW, 30), "返回", buttonStyle))
            setup.ReturnToLobby();
    }

    void DrawErrorScreen(float x, float y, float w, NetworkSetup setup)
    {
        GUI.Label(new Rect(x, y, w, 40), "出错了", titleStyle);
        GUI.Label(new Rect(x, y + 50, w, 40), setup.ErrorMessage, labelStyle);

        float btnW = 220;
        float btnX = x + (w - btnW) / 2;
        if (GUI.Button(new Rect(btnX, y + 110, btnW, 40), "返回", buttonStyle))
            setup.ReturnToLobby();
    }

    float panelHeight() => 380;

    void InitStyles()
    {
        if (stylesInit) return;
        stylesInit = true;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = Color.white;

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold
        };

        buttonSteamStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold
        };
        buttonSteamStyle.normal.textColor = new Color(0.7f, 1f, 0.7f);

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleCenter
        };
        labelStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);

        inputStyle = new GUIStyle(GUI.skin.textField)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };

        codeStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        codeStyle.normal.textColor = new Color(1f, 1f, 0.3f);

        infoStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleCenter
        };
        infoStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);

        infoButtonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleCenter
        };
        infoButtonStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
    }

    public void Show() => isVisible = true;
    public void Hide() => isVisible = false;
}
