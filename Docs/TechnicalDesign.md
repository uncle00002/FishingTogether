# 钓鱼乐 (FishingTogether) — 技术设计文档

## 元信息

| 字段 | 值 |
|------|-----|
| **版本** | 4.0 |
| **日期** | 2025-07-25 |
| **作者** | Terry |
| **状态** | 已批准 (Approved) |
| **变更摘要** | v4.0: 深度整合 Bongo Cat 联机系统详细设计 (7.6节)，强化背景论证 (2.1节)，新增玩家上限备选分析 (8.6节) |
| **引擎** | Unity 6000.0.74f1 |
| **目标平台** | Windows (Steam) |

### 变更历史

| 版本 | 日期 | 变更内容 |
|------|------|---------|
| 1.0 | 2026-05-16 | 初始版本: 完整系统技术设计 |
| 2.0 | 2026-05-16 | 新增第19章 Bongo Cat 式联机架构 (目标方案) |
| 3.0 | 2026-05-16 | 按规范重写: 补充决策动机、备选方案、横切关注点、迁移计划、测试策略 |

---

## 目录

1. [概述](#1-概述)
2. [背景与动机](#2-背景与动机)
3. [目标与非目标](#3-目标与非目标)
4. [术语表](#4-术语表)
5. [现状分析](#5-现状分析)
6. [系统架构](#6-系统架构)
7. [详细设计](#7-详细设计)
8. [备选方案](#8-备选方案)
9. [横切关注点](#9-横切关注点)
10. [依赖分析](#10-依赖分析)
11. [迁移与上线方案](#11-迁移与上线方案)
12. [测试策略](#12-测试策略)
13. [开放问题](#13-开放问题)
14. [里程碑](#14-里程碑)
15. [参考资料](#15-参考资料)
16. [附录](#16-附录)

---

## 1. 概述

FishingTogether 是一款 2-4 人联机桌面钓鱼游戏，以 **Bongo Cat 式独立面板** 呈现每个玩家的完整钓鱼场景，支持作为桌面覆盖层 (Desktop Overlay) 常驻运行。

核心技术路线: **Zero-Scene-Setup + 程序化精灵 + 多相机独立面板 + Netcode for GameObjects 状态同步 + Win32 P/Invoke 桌面覆盖**。

当前处于从 "共享世界单窗口" 向 "Bongo Cat 式独立面板" 的架构演进中。

---

## 2. 背景与动机

### 2.1 项目起因

市面上桌面宠物类应用 (Bongo Cat、Desktop Goose 等) 证明了"小窗挂机+简单交互"模式的用户吸引力。FishingTogether 结合此模式与多人联机，目标是让用户在工作/学习时可以看到朋友也在旁边钓鱼的场景。

**Bongo Cat 的市场验证数据**:
- Steam 评价: 100,000+ 条, 96% 好评率 ("Overwhelmingly Positive")
- 定价: Free-to-Play (帽子 DLC 变现)
- Steam 标签: "Massively Multiplayer", "Casual", "Cute"
- 核心验证: 证明"桌面宠物 + 联机 + 轻社交"组合有极强市场吸引力
- 用户画像: 工作/学习中想要陪伴感的人群

**该模式成功的关键因素**:
1. 零学习成本 (正常使用电脑即产生互动)
2. 零注意力成本 (不干扰正常工作)
3. 社交满足感 (知道朋友在就够了)
4. 个性化表达 (帽子/外观展示)

### 2.2 当前痛点

| 痛点 | 影响 |
|------|------|
| 当前共享世界模式下，所有玩家站在同一码头，视觉上与 Bongo Cat 的独立面板体验差异大 | 产品定位模糊 |
| 没有桌面覆盖层能力，用户必须切换到游戏窗口才能看到 | 无法实现"挂机陪伴"核心体验 |
| 全局输入无法捕获 (仅窗口内有效) | 桌面宠物模式下无法响应用户操作 |

### 2.3 什么触发了本次设计

参考 Bongo Cat (Steam AppID 3419430) 的联机架构分析后，确认"独立面板 + 桌面覆盖"是目标产品形态。需要从架构层面重新设计渲染和窗口系统。

### 2.4 如果不做会怎样

- 产品仅为普通联机钓鱼小游戏，缺乏差异化
- 无法实现"桌面挂机陪伴"核心卖点
- 无法与 Bongo Cat 等已验证产品形态对齐

---

## 3. 目标与非目标

### 3.1 目标

| # | 目标 | 验收标准 |
|---|------|---------|
| G1 | 支持 1-4 人同时在线 | 4人房间稳定运行不崩溃 |
| G2 | 每个玩家拥有独立的完整面板 (天空+海面+码头+角色) | 面板间视觉完全隔离 |
| G3 | 支持桌面覆盖模式 (无边框/透明/置顶) | 透明区域可看到桌面，非透明区域显示游戏 |
| G4 | 窗口大小随玩家数量动态调整 | 1人→4人窗口平滑扩展 |
| G5 | 网络延迟 < 200ms 可玩 | 远程玩家动画流畅无明显卡顿 |
| G6 | 内存占用 < 200MB (4人满房) | 通过 SpriteCache 共享纹理 |
| G7 | 60fps 稳定运行 | 4面板 Draw Call < 150 |
| G8 | 支持全局输入捕获 (桌面覆盖模式) | 在其他应用中打字也能触发钓鱼动画 |
| G9 | 支持 Steam 好友邀请 + Relay 两种联机方式 | 无 Steam 时可通过房间号联机 |
| G10 | 所有视觉素材程序化生成，零外部资源依赖 | 无 Texture/Prefab 文件 |

### 3.2 非目标

| # | 非目标 | 原因 |
|---|--------|------|
| NG1 | 移动端 (iOS/Android) | 目标平台仅 Windows PC，桌面覆盖层依赖 Win32 API |
| NG2 | 超过 4 人的大厅 | 屏幕宽度限制，4 面板是合理上限 |
| NG3 | 语音聊天 | 复杂度高，可后续迭代 |
| NG4 | 高精度美术资源 | 定位为像素风程序化生成，不需要美术管线 |
| NG5 | 服务端权威 (Server Authority) | 钓鱼结果本地判定即可，无竞技性需求 |
| NG6 | 断线重连 | 短时休闲游戏，断线后重新加入即可 |
| NG7 | 跨平台联机 (Linux/Mac) | 仅 Steam Windows 版本 |
| NG8 | 自定义角色外观 | 通过玩家索引自动分配配色 |

---

## 4. 术语表

| 术语 | 定义 | 备注 |
|------|------|------|
| **Panel (面板)** | 单个玩家的独立游戏视图区域，包含完整环境+角色 | 类似 Bongo Cat 中每只猫的独立方块 |
| **Viewport Rect** | Unity Camera 的视口矩形 (0-1 比例坐标) | 决定面板在屏幕上的位置和大小 |
| **Desktop Overlay** | 无边框透明置顶窗口模式 | 游戏内容浮在桌面上方 |
| **Zero-Scene-Setup** | 场景文件为空，所有对象运行时代码创建 | 本项目核心架构模式 |
| **NGO** | Netcode for GameObjects | Unity 官方网络框架 |
| **NetworkVariable** | NGO 的自动同步变量 | 带权限控制 (Owner-Write/Everyone-Read) |
| **Owner-Write** | 只有对象拥有者 (客户端) 可修改的网络变量写权限 | 防止其他客户端篡改 |
| **URP** | Universal Render Pipeline | Unity 通用渲染管线 |
| **Relay** | Unity Relay 中继服务 | 不需要公网 IP 即可联机 |
| **P/Invoke** | Platform Invocation Services | .NET 调用原生 DLL 的机制 |
| **Global Hook** | Windows 低级键盘/鼠标钩子 (WH_KEYBOARD_LL/WH_MOUSE_LL) | 捕获全局输入 |
| **Click-Through** | 窗口透明区域的鼠标事件穿透到下层桌面 | WS_EX_TRANSPARENT 样式 |

---

## 5. 现状分析

### 5.1 当前架构概述

当前已实现 "共享世界" 模式的完整联机功能:

```
┌─────────────────────────────────────────────────────────────────┐
│                    当前运行时架构                                  │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│  [RuntimeInitializeOnLoadMethod]                                 │
│           │                                                      │
│           ▼                                                      │
│  ┌─────────────────┐                                            │
│  │  GameBootstrap   │ ← 创建全局唯一环境                         │
│  │  (Sky/Ocean/     │   (所有玩家共享)                           │
│  │   Pier/Fish)     │                                            │
│  └────────┬────────┘                                            │
│           │                                                      │
│     ┌─────┴─────┐                                               │
│     ▼           ▼                                                │
│  单人模式    多人模式                                             │
│  (本地创建)  (NetworkPlayer                                      │
│              为每个玩家创建                                       │
│              独立角色+钓鱼系统)                                   │
│                                                                  │
│  相机: 单一正交相机                                              │
│  窗口: 传统窗口/全屏                                             │
│  输入: 仅窗口内有效                                              │
└─────────────────────────────────────────────────────────────────┘
```

### 5.2 已实现的能力

| 能力 | 状态 | 说明 |
|------|------|------|
| 程序化精灵生成 | ✅ 完成 | ProceduralSprites 静态工具类，所有视觉素材运行时生成 |
| 5 阶段钓鱼状态机 | ✅ 完成 | Casting→Waiting→Reeling→ShowCatch/ShowNothing |
| 7 状态角色动画 | ✅ 完成 | 纯 Transform 操作，无 Animator |
| Netcode 联机 | ✅ 完成 | NetworkVariable Owner-Write 模型，10 个同步变量/玩家 |
| Unity Relay | ✅ 完成 | 房间号方式连接 |
| Steam 集成 | ✅ 完成 | 大厅创建/加入/好友邀请 (条件编译) |
| 显示模式切换 | ✅ 完成 | 4种模式 (全屏/大窗/中窗/小窗) |
| IMGUI 界面 | ✅ 完成 | 大厅UI + 游戏HUD |

### 5.3 当前方案的缺陷

| 缺陷 | 严重度 | 说明 |
|------|--------|------|
| 无独立面板 | 高 | 所有玩家在同一视觉空间，不符合 Bongo Cat 产品形态 |
| 无桌面覆盖 | 高 | 不支持无边框透明置顶，无法作为桌面宠物使用 |
| 无全局输入 | 中 | 仅窗口获得焦点时响应输入 |
| 无点击穿透 | 中 | 窗口覆盖桌面时无法操作下方应用 |
| 单相机限制 | 中 | 无法为每个面板提供独立的视觉空间 |

### 5.4 可复用的资产

以下模块设计良好，目标方案中可直接复用:

- `ProceduralSprites` — 纯静态工具类，无状态耦合
- `FishingCharacter` — 角色动画逻辑自包含
- `FishingSystem` — 钓鱼状态机，支持 Local/Remote 双模式
- `SwimmingFish` / `OceanWaves` / `CloudDrift` — 个体行为独立
- `NetworkSetup` — 网络基础设施层可复用
- `SteamManager` / `SteamLobbyManager` — Steam 集成不变

---

## 6. 系统架构

### 6.1 系统上下文图

```
┌─────────────────────────────────────────────────────────────────────┐
│                         外部系统                                      │
├───────────────┬───────────────┬───────────────┬─────────────────────┤
│               │               │               │                     │
│  Steam Client │  Unity Relay  │  Windows OS   │  其他桌面应用        │
│  (认证/好友/  │  (中继服务)   │  (Win32 API)  │  (全局输入来源)      │
│   P2P传输)    │               │               │                     │
└───────┬───────┴───────┬───────┴───────┬───────┴─────────┬───────────┘
        │               │               │                 │
        ▼               ▼               ▼                 ▼
┌─────────────────────────────────────────────────────────────────────┐
│                    FishingTogether 应用                               │
│                                                                      │
│  ┌──────────────────────────────────────────────────────────────┐   │
│  │                   核心系统层                                    │   │
│  │                                                                │   │
│  │  PanelManager ─── PlayerPanel[] ─── Camera + Environment     │   │
│  │       │                │                                       │   │
│  │       │                ├── FishingCharacter                    │   │
│  │       │                ├── FishingSystem                       │   │
│  │       │                └── FishPool                            │   │
│  │       │                                                        │   │
│  │  NetworkSetup ─── NetworkPlayer[] ─── NetworkVariable (×10)   │   │
│  │       │                                                        │   │
│  │  DesktopOverlayWindow ─── NativeWindow (P/Invoke)             │   │
│  │       │                                                        │   │
│  │  GlobalInputHook ─── Win32 低级钩子                            │   │
│  └──────────────────────────────────────────────────────────────┘   │
│                                                                      │
│  ┌─────────────────────────┐  ┌─────────────────────────────────┐   │
│  │   基础设施层             │  │   表现层                          │   │
│  │                          │  │                                   │   │
│  │  ProceduralSprites      │  │  GameUI (IMGUI)                  │   │
│  │  SpriteCache            │  │  LobbyUI (IMGUI)                 │   │
│  │  SteamManager           │  │  PanelNameplate                  │   │
│  │  SteamLobbyManager      │  │  PanelSeparators                 │   │
│  └─────────────────────────┘  └─────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────┘
```

### 6.2 组件图

```
┌───────────────────────────────────────────────────────────────┐
│                     初始化链                                     │
│                                                                │
│  [BeforeSceneLoad]          [AfterSceneLoad]                   │
│  SteamManager.AutoInit()    GameBootstrap.AutoInit()            │
│  (仅 STEAM_BUILD)           DesktopOverlayWindow.Init()        │
│                                    │                           │
│                                    ▼                           │
│                    ┌─────── PanelManager ──────┐              │
│                    │       (面板生命周期)         │              │
│                    │              │              │              │
│                    ▼              ▼              ▼              │
│            PlayerPanel_0   PlayerPanel_1  PlayerPanel_N        │
│            (本地面板)      (远程面板)     (远程面板)            │
│              │                   │              │              │
│              ▼                   ▼              ▼              │
│          [Camera_P0]       [Camera_P1]    [Camera_PN]         │
│          [Env_P0]          [Env_P1]       [Env_PN]            │
│          [Character_P0]    [Character_P1] [Character_PN]      │
│          [Fishing_P0]      [Fishing_P1]   [Fishing_PN]        │
│                                                                │
└───────────────────────────────────────────────────────────────┘

┌───────────────────────────────────────────────────────────────┐
│                     数据流                                       │
│                                                                │
│  本地输入 ─→ FishingSystem(Local) ─→ NetworkPlayer.SyncOut()  │
│                                        │                       │
│                             NetworkVariable 复制               │
│                                        │                       │
│                                        ▼                       │
│              NetworkPlayer.ApplyRemote() ─→ FishingSystem(Remote)│
│                                            ─→ FishingCharacter  │
└───────────────────────────────────────────────────────────────┘
```

### 6.3 部署拓扑

```
┌──── 玩家A (Host) ────┐              ┌──── 玩家B (Client) ────┐
│                       │              │                         │
│  Unity Application    │              │  Unity Application      │
│  + NGO Server Logic   │              │  + NGO Client Logic     │
│  + NGO Client Logic   │              │                         │
│                       │              │                         │
└───────────┬───────────┘              └───────────┬─────────────┘
            │                                      │
            │         ┌────────────────┐           │
            └────────▶│  Unity Relay   │◀──────────┘
              DTLS     │  (中继服务器)  │   DTLS
                       └────────────────┘
                              或
            ┌──────────────────────────────────────┐
            │       Steam P2P (SteamNetworking)    │
            └──────────────────────────────────────┘
```

**决策**: 采用 Listen Server (Host 模式) 而非 Dedicated Server。

**原因**:
1. 最多 4 人小房间，不需要独立服务器
2. Unity Relay 解决了 NAT 穿透问题
3. 无竞技需求，不需要服务端权威
4. 降低运维成本 (无需托管服务器)

---

## 7. 详细设计

### 7.1 数据模型

#### 7.1.1 核心实体

```
┌─────────────────────────────────────────────────────────────┐
│                    实体关系                                    │
│                                                              │
│  Room (1) ──── has ────── (N) NetworkPlayer (1≤N≤4)         │
│    │                              │                          │
│    │                              │ owns                     │
│    │                              ▼                          │
│    │                       PlayerPanel (1:1)                 │
│    │                         │      │                        │
│    │                    has  │      │ has                    │
│    │                         ▼      ▼                        │
│    │               FishingSystem  FishingCharacter           │
│    │                                                         │
│    └──── contains ────── (N) SwimmingFish (per panel)       │
└─────────────────────────────────────────────────────────────┘
```

#### 7.1.2 网络同步数据 (per NetworkPlayer)

| 变量名 | 类型 | 写权限 | 用途 |
|--------|------|--------|------|
| `NetFishingState` | int (enum) | Owner | 钓鱼状态机当前状态 (5种) |
| `NetCharacterState` | int (enum) | Owner | 角色动画状态 (7种) |
| `NetInputCount` | int | Owner | 当前输入计数 (0-5) |
| `NetBobberPos` | Vector3 | Owner | 浮漂当前位置 |
| `NetBobberTarget` | Vector3 | Owner | 浮漂目标位置 |
| `NetDidCatch` | bool | Owner | 本次是否钓到 |
| `NetCatchType` | int (enum) | Owner | 捕获物类型 (鱼/靴/宝) |
| `NetFishScore` | int | Owner | 累计钓鱼数 |
| `NetBootScore` | int | Owner | 累计靴子数 |
| `NetTreasureScore` | int | Owner | 累计宝箱数 |

**决策**: 使用 Owner-Write 而非 Server-Write。

**原因**:
1. 非竞技游戏，不需要服务端验证钓鱼结果
2. Owner-Write 减少一次网络往返 (无需 Server RPC → 再广播)
3. 新玩家加入时 NetworkVariable 自动同步最新值，无需额外状态快照

#### 7.1.3 本地状态 (不同步)

| 数据 | 所在模块 | 原因不同步 |
|------|----------|-----------|
| 鱼群位置/行为 | FishPool / SwimmingFish | 纯装饰，各客户端独立 |
| 波浪相位 | OceanWaves | 视觉效果，无需一致 |
| 云朵位置 | CloudDrift | 视觉效果 |
| 眨眼计时器 | FishingCharacter | 微观动画 |
| 窗口位置 | DesktopOverlayWindow | 各用户桌面布局不同 |
| 显示模式 | DesktopPetWindow | 个人偏好 |

#### 7.1.4 持久化数据

| Key | 类型 | 存储方式 | 用途 |
|-----|------|---------|------|
| `DisplayMode` | int (0-3) | PlayerPrefs | 窗口显示模式 |
| `WindowPosX` | int | PlayerPrefs | 窗口位置X (目标方案) |
| `WindowPosY` | int | PlayerPrefs | 窗口位置Y (目标方案) |

### 7.2 接口/API 设计

#### 7.2.1 模块间公共接口

**PanelManager (面板管理器)**

```csharp
public class PanelManager : MonoBehaviour
{
    public static PanelManager Instance { get; }
    public int PanelCount { get; }
    public PlayerPanel LocalPanel { get; }
    
    // 面板生命周期
    public PlayerPanel CreatePanel(int playerIndex, bool isLocal);
    public void RemovePanel(int playerIndex);
    
    // 约束: CreatePanel 必须在 OnNetworkSpawn 中调用
    // 约束: playerIndex ∈ [0, 3]
    // 约束: 同一 playerIndex 不可重复创建
}
```

**PlayerPanel (玩家面板)**

```csharp
public class PlayerPanel : MonoBehaviour
{
    public int PanelIndex { get; }
    public Camera PanelCamera { get; }
    public FishingCharacter Character { get; }
    public FishingSystem FishingSystem { get; }
    public bool IsLocal { get; }
    
    // 初始化
    public void Initialize(int index, int totalPanels, bool isLocal);
    
    // 布局更新
    public void UpdateViewport(int totalPanels);
    
    // 约束: Initialize 仅可调用一次
    // 约束: UpdateViewport 在面板数变化时由 PanelManager 调用
}
```

**FishingSystem (钓鱼系统)**

```csharp
public class FishingSystem : MonoBehaviour
{
    public bool IsLocal { get; }
    
    // 状态查询
    public FishingState GetState();
    public int GetInputCount();
    public int GetInputsRequired();        // 常量 5
    public CatchType GetLastCatch();
    public bool GetDidCatch();
    public Vector3 GetBobberPosition();
    public Vector3 GetBobberTarget();
    
    // 初始化 (多人模式由 NetworkPlayer 调用)
    public void Initialize(FishingCharacter target, bool isLocal);
    
    // 远程状态应用 (仅 !IsLocal 时有效)
    public void ApplyNetworkState(FishingState, int, Vector3, bool, CatchType);
    public void SetRemoteBobberPosition(Vector3 pos);
    public void SetRemoteInputCount(int count);
    
    // 全局输入 (桌面覆盖模式)
    public void OnExternalInput();
    
    // 约束: OnExternalInput 仅 IsLocal 面板可调用
}
```

**NetworkSetup (网络设施)**

```csharp
public class NetworkSetup : MonoBehaviour
{
    public static NetworkSetup Instance { get; }
    
    public ConnectionState State { get; }
    public TransportMode ActiveTransport { get; }
    public string JoinCode { get; }
    public string ErrorMessage { get; }
    public bool IsMultiplayer { get; }
    public int ConnectedPlayers { get; }
    
    public async void CreateRoom();
    public async void JoinRoom(string code);
    public void StartSinglePlayer();
    public void ReturnToLobby();
    
    // 错误: CreateRoom/JoinRoom 失败时 State → Error, ErrorMessage 有值
    // 约束: State == Ready 时才可调用 CreateRoom/JoinRoom
}
```

#### 7.2.2 错误码定义

| 错误场景 | State | ErrorMessage 示例 |
|---------|-------|------------------|
| Relay 分配失败 | Error | "无法创建房间: Relay 服务不可用" |
| 房间号无效 | Error | "加入失败: 房间号无效或已过期" |
| 连接超时 | Error | "连接超时，请重试" |
| Steam 未初始化 | Error | "Steam 未运行" |
| 房间已满 | Error | "房间已满 (4/4)" |

### 7.3 核心算法与流程

#### 7.3.1 钓鱼状态机

```
                  ┌──────────────────────────────────────────────┐
                  │            钓鱼状态机 (FishingState)           │
                  ├──────────────────────────────────────────────┤
                  │                                              │
                  │  ┌────────┐  0.5s   ┌─────────┐             │
       启动 ─────▶│  │Casting │────────▶│ Waiting │             │
                  │  └────────┘         └────┬────┘             │
                  │                          │                   │
                  │               玩家按键 × 5次                 │
                  │                          │                   │
                  │                          ▼                   │
                  │                    ┌──────────┐             │
                  │                    │ Reeling  │ 0.8s        │
                  │                    └─────┬────┘             │
                  │                          │                   │
                  │              ┌───── 60%概率 ─────┐          │
                  │              ▼                    ▼          │
                  │      ┌───────────┐       ┌────────────┐     │
                  │      │ ShowCatch │       │ShowNothing │     │
                  │      │   2.5s    │       │   1.5s     │     │
                  │      └─────┬─────┘       └─────┬──────┘     │
                  │            │                    │            │
                  │            └────────┬───────────┘            │
                  │                     │                        │
                  │                     ▼                        │
                  │              回到 Casting                    │
                  └──────────────────────────────────────────────┘
```

**关键常量**:
- `InputsToReel = 5` — 等待阶段需要的按键次数
- `catchChance = 0.6f` — 钓到东西的概率
- `castDuration = 0.5f` — 抛竿动画时长
- `reelDuration = 0.8f` — 收线动画时长
- `showCatchTime = 2.5f` — 展示捕获物时长
- `showNothingTime = 1.5f` — 展示空钩时长

#### 7.3.2 角色状态与钓鱼状态映射

| FishingState | CharacterState | 视觉表现 |
|-------------|----------------|---------|
| Casting | Casting | 身体前倾，手臂甩动 |
| Waiting | Waiting (idle时) / Excited (有鱼来) | 放松站立 / 兴奋弹跳 |
| Reeling | Reeling | 手臂快速旋转拉杆 |
| ShowCatch | Celebrating | 身体弹跳，嘴巴张开，眼睛发光 |
| ShowNothing | Disappointed | 身体下沉，嘴巴缩小 |

#### 7.3.3 面板创建流程 (目标方案)

```
新玩家加入
    │
    ▼
OnClientConnected (服务端)
    │
    ▼
Spawn NetworkPlayer (NGO 自动)
    │
    ▼
OnNetworkSpawn (所有客户端)
    │
    ▼
PanelManager.CreatePanel(playerIndex, isOwner)
    │
    ├─→ new GameObject("Panel_P{n}")
    ├─→ AddComponent<PlayerPanel>()
    ├─→ Initialize():
    │     ├─→ CreatePanelCamera()       [Camera + Viewport Rect]
    │     ├─→ CreatePanelEnvironment()  [Sky + Ocean + Pier + Waves + Clouds + Fish]
    │     ├─→ CreatePanelCharacter()    [FishingCharacter 完整精灵树]
    │     └─→ CreatePanelFishingSystem() [FishingSystem]
    ├─→ SetLayerRecursive(go, 8 + playerIndex)
    │
    ▼
RecalculateViewports() (所有面板)
    │
    ├─→ 重新分配 Viewport Rect
    ├─→ 更新窗口宽度
    └─→ 播放滑入过渡动画 (0.3s)
```

#### 7.3.4 网络同步时序

```
Local Client                    Network                    Remote Client
     │                              │                           │
     │ HandleInput()                │                           │
     │ UpdateState()                │                           │
     │      │                       │                           │
     │      ▼                       │                           │
     │ SyncStateOut()               │                           │
     │ NetFishingState.Value = X    │                           │
     │ NetInputCount.Value = N      │                           │
     │ NetBobberPos.Value = ...     │                           │
     │      │                       │                           │
     │      │──── 15Hz tick ───────▶│──── Replicate ──────────▶│
     │                              │                           │ ApplyRemoteState()
     │                              │                           │ → FishingSystem
     │                              │                           │ → FishingCharacter
     │                              │                           │ → Update Visuals
     │                              │                           │
```

**同步频率**: 15 Hz (NetworkManager.TickRate = 15)

**决策**: 15Hz 而非 30Hz 或 60Hz。

**原因**: 钓鱼动画变化缓慢 (最快状态切换 0.5s)，15Hz 足够且节省 50-75% 带宽。Bongo Cat 同理——桌面宠物场景对延迟容忍度极高 (200ms+ 无感知)。

#### 7.3.5 程序化精灵生成

所有视觉素材运行时生成，核心算法:

| 算法 | 方法 | 原理 |
|------|------|------|
| 圆形 | `CreateCircle` | 像素距离 ≤ radius 判定 |
| 圆角矩形 | `CreateRoundedRect` | 四角使用圆形距离判定，中间填充 |
| 渐变矩形 | `CreateGradientRect` | Y 坐标线性插值两色 |
| 鱼形 | `CreateFishSprite` | 椭圆身体 + 三角尾巴 + 腹部渐变白 |
| 云形 | `CreateCloud` | 三个重叠圆形组合 |
| 浮漂 | `CreateBobber` | 椭圆体 (上红下白) + 顶部细棒 |
| 波浪条 | `CreateWaveStrip` | 顶部正弦曲线 + 半透明填充 |

**纹理统一配置**:
- `TextureFormat.RGBA32` (4字节/像素，支持透明)
- `FilterMode.Bilinear` (双线性过滤，边缘柔和)
- `mipChain = false` (2D 像素风不需要 Mipmap)
- `Pixels Per Unit = 100`
- `Pivot = (0.5, 0.5)` (中心锚点)

#### 7.3.6 运行时预制体注册

**问题**: Netcode for GameObjects 要求预制体在注册时处于 Active 状态以扫描 NetworkBehaviours，但 Active 的预制体会被场景同步系统意外发现。

**解决方案**:

```
1. 创建预制体 (Active) → NetworkObject.Awake() 扫描组件
2. 注册到 NetworkManager.AddNetworkPrefab()
3. SetActive(false) → 避免场景同步发现
4. 注册 INetworkPrefabInstanceHandler → 实例化时重新激活
```

```csharp
public class PlayerPrefabInstanceHandler : INetworkPrefabInstanceHandler
{
    public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
    {
        var go = Object.Instantiate(prefab);
        go.SetActive(true);  // 关键: 重新激活
        SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
        return go.GetComponent<NetworkObject>();
    }
}
```

### 7.4 状态管理

#### 7.4.1 全局状态

| 状态 | 所有者 | 用途 |
|------|--------|------|
| `ConnectionState` | NetworkSetup | 网络连接阶段 |
| `DisplayMode` | DesktopPetWindow | 窗口模式 |
| `WindowStyle` | DesktopOverlayWindow | 桌面覆盖 vs 传统窗口 (目标方案) |
| `InputMode` | GlobalInputHook | Unity原生 vs 全局钩子 (目标方案) |

#### 7.4.2 ConnectionState 状态机

```
┌──────────────┐  初始化完成   ┌───────┐
│ Initializing │─────────────▶│ Ready │◀────────────────┐
└──────────────┘              └───┬───┘                 │
                                  │                     │
                    ┌─────────────┼─────────────┐       │
                    │ CreateRoom  │ JoinRoom    │       │ ReturnToLobby
                    ▼             ▼             │       │
              ┌──────────┐ ┌──────────┐        │       │
              │ Creating │ │ Joining  │        │       │
              └─────┬────┘ └─────┬────┘        │       │
                    │            │              │       │
                    └─────┬──────┘              │       │
                    成功  │   失败              │       │
                          ▼                     ▼       │
              ┌──────────────┐          ┌───────────┐  │
              │  Connected   │──────────│   Error   │──┘
              └──────────────┘  重置    └───────────┘
```

#### 7.4.3 面板内状态隔离

每个 PlayerPanel 拥有完全独立的状态:

```
Panel_P0:                    Panel_P1:
├─ FishingState: Waiting     ├─ FishingState: Reeling
├─ CharacterState: Idle      ├─ CharacterState: Reeling
├─ InputCount: 3             ├─ InputCount: 5
├─ BobberPos: (1.2, -1.5)   ├─ BobberPos: (0.8, -1.2)
├─ FishPool: 6 fish          ├─ FishPool: 4 fish
└─ WavePhase: [...]          └─ WavePhase: [...]
```

**设计原则**: 面板间零共享状态，所有数据独立，唯一交互通过网络同步。

### 7.5 错误处理

#### 7.5.1 错误场景与策略

| 场景 | 检测方式 | 处理策略 | 用户表现 |
|------|---------|---------|---------|
| Relay 服务不可用 | CreateAllocationAsync 异常 | State → Error, 显示错误信息 | "网络服务不可用" |
| 房间号无效 | JoinAllocationAsync 异常 | State → Error | "房间号无效" |
| Host 断开 | OnClientDisconnected 回调 | 自动返回大厅 | "主机断开连接" |
| 客户端断开 | OnClientDisconnected 回调 | 移除面板, 重新布局 | 面板消失动画 |
| Steam 未运行 | SteamAPI.Init() 返回 false | 回退到 Relay 模式 | 隐藏 Steam 按钮 |
| Win32 API 失败 | SetWindowLong 返回 0 | 回退到传统窗口模式 | 正常窗口运行 |
| 全局钩子注册失败 | SetWindowsHookEx 返回 NULL | 回退到窗口内输入 | 仅窗口焦点时响应 |

#### 7.5.2 降级策略

```
桌面覆盖模式失败
    │
    ▼
自动降级到传统窗口模式 (有边框, 不透明)
    │
    └─→ 面板功能不受影响, 仅窗口样式不同

全局输入钩子失败
    │
    ▼
自动降级到 Unity InputSystem (仅窗口内)
    │
    └─→ 钓鱼功能完全正常, 仅需窗口焦点

Steam P2P 失败
    │
    ▼
自动回退到 Unity Relay
    │
    └─→ 联机功能正常, 仅传输方式不同
```

### 7.6 联机系统详细设计 (Bongo Cat 对标)

> 本节基于 [Bongo Cat 联机分析文档](./BongoCat_Multiplayer_Analysis.md) 的逆向分析，将 Bongo Cat 的联机功能逐项映射到 FishingTogether 的技术实现。

#### 7.6.1 Bongo Cat 联机功能对标映射

| Bongo Cat 功能 | Bongo Cat 实现 | FishingTogether 对标实现 | 差异说明 |
|---------------|---------------|------------------------|---------|
| **在线房间** | 创建房间→生成邀请码→分享→加入 | 创建房间→Relay JoinCode→分享→加入 | 完全对标 |
| **Steam 好友邀请** | Steam Overlay 邀请好友 | `SteamFriends.ActivateGameOverlayInviteDialog` | 完全对标 |
| **独立面板展示** | 每只猫有独立小展示区 | 每个玩家有独立 PlayerPanel (Camera+Env+Character) | 完全对标 |
| **并排布局** | 左到右水平排列 | Viewport Rect 水平分割 (等宽) | 完全对标 |
| **实时动画同步** | 远程猫拍打动画与其主人输入同步 | 远程面板角色动画与 NetworkVariable 同步 | 完全对标 |
| **全局输入响应** | 任何键盘/鼠标操作 → 猫拍打 | 任何键盘/鼠标操作 → 钓鱼进度推进 | 完全对标 |
| **个性化外观** | 帽子系统 (收集+装备) | 玩家索引 → 帽子/衬衫颜色自动分配 | 简化版 (无收集) |
| **桌面覆盖** | 无边框透明置顶小窗 | Win32 P/Invoke 无边框透明置顶 | 完全对标 |
| **窗口定位** | 屏幕底部任务栏区域 | 屏幕底部居中，任务栏上方 48px | 完全对标 |
| **可拖拽** | 玩家可拖动窗口位置 | WindowDragger + 位置持久化 | 完全对标 |
| **自适应缩放** | 玩家多时面板缩小 | CalculateWindowWidth 超屏幕时缩放 | 完全对标 |
| **积分系统** | 每次输入累积积分 | FishScore/BootScore/TreasureScore | 钓鱼版积分 |
| **物品掉落** | 帽子掉落 (概率系统) | 捕获物类型 (鱼60%/靴30%/宝10%) | 简化版 |
| **大规模联机** | "Massively Multiplayer" 标签 | 最多 4 人 | **差异**: 限制人数 |
| **跨平台** | Windows + Mac + Steam Deck | 仅 Windows | **差异**: 平台限制 |
| **挂机属性** | 可在工作时挂着运行 | 桌面覆盖模式下可挂机 | 完全对标 |

#### 7.6.2 在线房间系统详细流程

**Bongo Cat 的房间系统核心**:
- 玩家创建房间 → 系统生成房间号 → 分享给朋友 → 朋友输入房间号加入
- 或通过 Steam 好友系统直接邀请

**FishingTogether 的完整房间流程**:

```
┌─────────────────────────────────────────────────────────────────────────┐
│                    在线房间完整生命周期                                     │
├─────────────────────────────────────────────────────────────────────────┤
│                                                                          │
│  ┌─── 阶段1: 初始化 ───────────────────────────────────────────────┐   │
│  │                                                                    │   │
│  │  启动游戏                                                          │   │
│  │    │                                                               │   │
│  │    ├─→ SteamManager.AutoInit() [STEAM_BUILD]                      │   │
│  │    │     └─→ SteamAPI.Init() + RunCallbacks 循环                  │   │
│  │    │                                                               │   │
│  │    ├─→ GameBootstrap.AutoInit()                                    │   │
│  │    │     └─→ 创建 PanelManager (空, 无面板)                       │   │
│  │    │     └─→ 创建 NetworkSetup → InitializeRelayServices()        │   │
│  │    │     └─→ 创建 LobbyUI                                         │   │
│  │    │                                                               │   │
│  │    └─→ DesktopOverlayWindow.Init()                                │   │
│  │          └─→ 应用窗口样式 (透明/置顶/无边框)                        │   │
│  │                                                                    │   │
│  │  状态: ConnectionState.Ready                                       │   │
│  │  视觉: 仅显示 LobbyUI (半透明大厅界面)                             │   │
│  └────────────────────────────────────────────────────────────────────┘   │
│                                                                          │
│  ┌─── 阶段2: 房间创建 (Host 路径) ────────────────────────────────┐   │
│  │                                                                    │   │
│  │  用户点击 "创建房间"                                               │   │
│  │    │                                                               │   │
│  │    ├─→ [Relay模式]                                                │   │
│  │    │     ├─→ UnityServices.InitializeAsync()                      │   │
│  │    │     ├─→ AuthenticationService.SignInAnonymouslyAsync()        │   │
│  │    │     ├─→ RelayService.CreateAllocationAsync(maxPlayers: 3)    │   │
│  │    │     ├─→ RelayService.GetJoinCodeAsync() → 获得 JoinCode      │   │
│  │    │     ├─→ UnityTransport.SetRelayServerData(allocation, "dtls")│   │
│  │    │     └─→ NetworkManager.StartHost()                           │   │
│  │    │                                                               │   │
│  │    ├─→ [Steam模式]                                                │   │
│  │    │     ├─→ SteamMatchmaking.CreateLobby(FriendsOnly, maxPlayers)│   │
│  │    │     ├─→ OnLobbyCreated 回调 → 设置大厅元数据                 │   │
│  │    │     │     ├─→ "HostAddress" = SteamUser.GetSteamID()         │   │
│  │    │     │     ├─→ "FishingTogether" = "1"                        │   │
│  │    │     │     └─→ "name" = "{玩家名}的钓鱼房间"                   │   │
│  │    │     └─→ NetworkManager.StartHost() (Steam Transport)         │   │
│  │    │                                                               │   │
│  │    └─→ OnClientConnected(hostClientId)                            │   │
│  │          └─→ Spawn Host's NetworkPlayer                           │   │
│  │          └─→ OnNetworkSpawn():                                    │   │
│  │                └─→ PanelManager.CreatePanel(0, isLocal: true)     │   │
│  │                └─→ 本地面板立即可见 (已在钓鱼)                     │   │
│  │                                                                    │   │
│  │  状态: ConnectionState.Connected                                   │   │
│  │  视觉: 单面板显示 (本地玩家在钓鱼) + JoinCode 显示在 UI 上        │   │
│  └────────────────────────────────────────────────────────────────────┘   │
│                                                                          │
│  ┌─── 阶段3: 房间加入 (Client 路径) ─────────────────────────────┐   │
│  │                                                                    │   │
│  │  用户输入房间号 / 接受 Steam 邀请                                  │   │
│  │    │                                                               │   │
│  │    ├─→ [Relay模式]                                                │   │
│  │    │     ├─→ RelayService.JoinAllocationAsync(joinCode)           │   │
│  │    │     ├─→ UnityTransport.SetRelayServerData(joinAlloc, "dtls") │   │
│  │    │     └─→ NetworkManager.StartClient()                         │   │
│  │    │                                                               │   │
│  │    ├─→ [Steam模式]                                                │   │
│  │    │     ├─→ SteamMatchmaking.JoinLobby(lobbyId)                  │   │
│  │    │     ├─→ OnLobbyEntered 回调 → 获取 HostAddress               │   │
│  │    │     └─→ NetworkManager.StartClient() (Steam Transport)       │   │
│  │    │                                                               │   │
│  │    └─→ 连接成功:                                                  │   │
│  │          ├─→ Host 端: OnClientConnected(newClientId)              │   │
│  │          │     └─→ Spawn NetworkPlayer for new client             │   │
│  │          │                                                         │   │
│  │          └─→ 所有客户端: OnNetworkSpawn()                         │   │
│  │                ├─→ 新玩家面板从右侧滑入                            │   │
│  │                ├─→ 所有现有面板 Viewport 重新计算                   │   │
│  │                └─→ 窗口宽度动态扩展 (动画 0.3s)                    │   │
│  │                                                                    │   │
│  │  状态: ConnectionState.Connected (所有客户端)                      │   │
│  │  视觉: N 个面板并排显示, 各自独立运行                              │   │
│  └────────────────────────────────────────────────────────────────────┘   │
│                                                                          │
│  ┌─── 阶段4: 运行中 ─────────────────────────────────────────────┐   │
│  │                                                                    │   │
│  │  所有面板独立运行各自的钓鱼逻辑:                                   │   │
│  │                                                                    │   │
│  │  本地面板:                                                         │   │
│  │    全局输入(或窗口输入) → FishingSystem → 状态推进 → SyncStateOut  │   │
│  │                                                                    │   │
│  │  远程面板:                                                         │   │
│  │    NetworkVariable 接收 → ApplyRemoteState → 动画播放              │   │
│  │                                                                    │   │
│  │  核心体验: "轻社交桌面伴侣"                                       │   │
│  │    ├─ 看到朋友的面板在旁边活跃 (动画实时同步)                      │   │
│  │    ├─ 无需主动操作,正常使用电脑就有互动                            │   │
│  │    ├─ 无竞争性, 纯陪伴感                                          │   │
│  │    └─ 可以看到朋友钓到了什么 (ShowCatch 动画)                      │   │
│  └────────────────────────────────────────────────────────────────────┘   │
│                                                                          │
│  ┌─── 阶段5: 玩家离开 / 房间关闭 ────────────────────────────────┐   │
│  │                                                                    │   │
│  │  玩家主动退出:                                                     │   │
│  │    └─→ ReturnToLobby() → NetworkManager.Shutdown()                │   │
│  │    └─→ 其他客户端: 该玩家面板播放滑出动画 → 销毁 → 重新布局       │   │
│  │                                                                    │   │
│  │  Host 断开:                                                        │   │
│  │    └─→ 所有客户端: OnTransportFailure / OnClientDisconnected      │   │
│  │    └─→ 所有面板清除, 返回大厅                                      │   │
│  │                                                                    │   │
│  │  客户端断线:                                                       │   │
│  │    └─→ Host: OnClientDisconnected(clientId)                       │   │
│  │    └─→ Destroy(NetworkPlayer) → NGO 自动通知所有客户端             │   │
│  │    └─→ 其他客户端: OnNetworkDespawn → RemovePanel → 重新布局      │   │
│  └────────────────────────────────────────────────────────────────────┘   │
│                                                                          │
└─────────────────────────────────────────────────────────────────────────┘
```

#### 7.6.3 房间码生命周期与安全

| 阶段 | 房间码状态 | 说明 |
|------|-----------|------|
| 创建前 | 不存在 | — |
| Host CreateRoom 成功 | **有效** | Relay: 6位字母大写码; Steam: 64位大厅ID |
| 传播中 | **有效** | 通过聊天/语音分享给朋友 |
| Client JoinRoom 成功 | **有效** (可继续加入) | 直到房间满 |
| 房间满 (4/4) | **有效但拒绝** | 新加入请求返回错误 "房间已满" |
| Host 断开/关闭 | **失效** | Relay allocation 释放; Steam 大厅关闭 |
| Relay TTL 超时 | **失效** | Unity Relay allocation 默认 10 分钟超时 |

**安全考虑**:
- Relay JoinCode 为随机 6 位字母，碰撞概率极低 (26^6 = 3亿+)
- Steam 大厅默认 `FriendsOnly`，非好友无法搜索到
- 无 Server Authority，恶意客户端仅能修改自己的 NetworkVariable (不影响他人)

#### 7.6.4 玩家加入完整时序 (逐帧级别)

```
         Host                    Network                  New Client
          │                         │                         │
  Frame 0 │                         │    StartClient()        │
          │                         │◀────────────────────────│
          │                         │                         │
  Frame 1 │  OnClientConnected(id)  │                         │
          │◀────────────────────────│                         │
          │                         │                         │
  Frame 2 │  var go = Instantiate(playerPrefab)               │
          │  go.SetActive(true)     │                         │
          │  go.SpawnAsPlayerObject(id)                        │
          │  ──────────────────────▶│                         │
          │                         │                         │
  Frame 3 │  [Host] OnNetworkSpawn()│  [Client] OnNetworkSpawn()
          │    │                    │    │                    │
          │    ▼                    │    ▼                    │
          │  PanelManager           │  PanelManager           │
          │  .CreatePanel(          │  .CreatePanel(          │
          │    idx, remote)         │    idx, local)          │
          │                         │                         │
  Frame 4 │  CreatePanel内部:       │  CreatePanel内部:       │
          │    Camera_P{n}          │    Camera_P{n}          │
          │    Layer = 8+n          │    Layer = 8+n          │
          │    Sky+Ocean+Pier       │    Sky+Ocean+Pier       │
          │    Character+Fishing    │    Character+Fishing    │
          │                         │                         │
  Frame 5 │  RecalculateViewports() │  RecalculateViewports() │
          │    全部面板 Rect 更新    │    全部面板 Rect 更新    │
          │    窗口宽度调整          │    窗口宽度调整          │
          │                         │                         │
  Frame 6 │  AnimateLayoutTransition│  AnimateLayoutTransition│
   ~+0.3s │    面板滑入动画         │    面板滑入动画         │
          │                         │                         │
  Frame 7+│  [运行态]               │  [运行态]               │
          │  远程面板接收 NetVar     │  本地面板产出输入       │
          │  播放远程动画            │  驱动本地钓鱼循环       │
          │                         │                         │
```

**关键约束**:
- `SpawnAsPlayerObject` 必须在 Host 端调用 (Server-only API)
- `OnNetworkSpawn` 在**所有客户端**都会触发 (包括 Host 自己)
- Host 上看到新玩家面板 = "远程面板"; 新玩家自己看到 = "本地面板"
- 每个客户端为**所有玩家** (包括自己) 都创建一个 Panel

#### 7.6.5 玩家离开与面板回收

```csharp
// Host 端检测到客户端断线
void OnClientDisconnected(ulong clientId) {
    // NGO 自动销毁该客户端的 PlayerObject
    // → 触发所有客户端上对应 NetworkPlayer 的 OnNetworkDespawn()
}

// 所有客户端 (包括 Host) 上触发:
public override void OnNetworkDespawn() {
    // 1. 移除面板
    if (panel != null)
        PanelManager.Instance.RemovePanel(panel.PanelIndex);
    
    // 2. PanelManager.RemovePanel 内部:
    //    a. 播放面板滑出动画 (0.3s)
    //    b. 销毁面板 GameObject (相机+环境+角色+钓鱼系统)
    //    c. 释放 Layer (8+index 回收)
    //    d. RecalculateViewports() → 剩余面板重新排列
    //    e. 窗口宽度缩小 (动画 0.3s)
    
    // 3. 清理静态引用
    if (IsOwner && LocalPlayer == this)
        LocalPlayer = null;
}
```

**面板回收保证**:
- 不存在"幽灵面板" (面板对象一定随 NetworkPlayer 销毁)
- Layer 编号回收后可被新玩家复用
- 窗口宽度严格 = 当前面板数 × 单面板宽度 + 间隔

#### 7.6.6 输入→动画响应链 (核心循环)

**Bongo Cat 核心循环**: 用户按键/点击 → 猫拍打任务栏动画 + 积分增加

**FishingTogether 对标实现**:

```
┌─── 核心循环 (Bongo Cat 对标) ───────────────────────────────────────┐
│                                                                       │
│  [输入源]                                                             │
│     │                                                                 │
│     ├── 桌面覆盖模式: GlobalInputHook (WH_KEYBOARD_LL / WH_MOUSE_LL)│
│     │     └─ 任何应用中的键盘/鼠标按下事件                             │
│     │                                                                 │
│     └── 传统窗口模式: Keyboard.current / Mouse.current               │
│           └─ 仅窗口获得焦点时的输入                                    │
│                                                                       │
│  [本地处理]                                                           │
│     │                                                                 │
│     ▼                                                                 │
│  FishingSystem.HandleInput() / OnExternalInput()                      │
│     │                                                                 │
│     ├── state == Waiting ?                                            │
│     │     ├── YES: inputCount++ (max 5)                               │
│     │     │     └─ FishingCharacter.SetState(Excited) 兴奋弹跳        │
│     │     │                                                           │
│     │     └── inputCount >= InputsToReel ?                            │
│     │           └── YES: state → Reeling (开始收线)                   │
│     │                                                                 │
│     └── state != Waiting ?                                            │
│           └── 忽略输入 (等待当前动画完成)                              │
│                                                                       │
│  [网络同步]                                                           │
│     │                                                                 │
│     ▼                                                                 │
│  NetworkPlayer.SyncStateOut() (每 tick, 15Hz)                         │
│     ├─ NetFishingState.Value = currentState                           │
│     ├─ NetCharacterState.Value = characterState                       │
│     ├─ NetInputCount.Value = inputCount                               │
│     └─ NetBobberPos.Value = bobberPosition                            │
│                                                                       │
│  [远程展示]                                                           │
│     │                                                                 │
│     ▼                                                                 │
│  其他客户端的 NetworkPlayer.ApplyRemoteState()                         │
│     ├─ FishingSystem.ApplyNetworkState(newState, ...)                 │
│     │    └─ 触发本地视觉效果 (浮漂/鱼线/捕获物)                       │
│     └─ FishingCharacter.SetState(newCharState)                        │
│          └─ 驱动角色动画 (弹跳/前倾/旋转/庆祝)                        │
│                                                                       │
│  [视觉结果]                                                           │
│     └─ 远程面板上可看到: 角色兴奋弹跳 → 收线 → 展示捕获物            │
│        = Bongo Cat 中看到朋友的猫在拍打桌面的等效体验                  │
│                                                                       │
└───────────────────────────────────────────────────────────────────────┘
```

**与 Bongo Cat 的核心对照**:

| 环节 | Bongo Cat | FishingTogether |
|------|-----------|-----------------|
| 输入触发 | 任何键盘/鼠标操作 | 任何键盘/鼠标操作 (相同) |
| 本地反馈 | 猫立即拍打动画 | 角色立即兴奋弹跳 + inputCount++ |
| 积累机制 | 每次操作 +1 积分 | 每 5 次操作完成一轮钓鱼 |
| 网络同步 | 动画状态 + 帽子外观 | 钓鱼状态 + 角色状态 + 分数 |
| 远程表现 | 看到朋友的猫在拍打 | 看到朋友的角色在兴奋/收线/庆祝 |
| 延迟容忍 | 200ms+ 无感知 (桌面宠物) | 200ms+ 无感知 (同类场景) |
| 核心体验 | "朋友的猫在旁边活跃" | "朋友在旁边钓鱼" |

#### 7.6.7 面板视觉规格 (Bongo Cat 对标)

**Bongo Cat 视觉参考**:
- 每只猫占据约 80×120 像素的独立区域
- 猫咪下方是"任务栏"区域 (拍打区)
- 各猫之间有微小间隔 (2-4px)
- 每只猫可展示帽子 (头顶装饰)

**FishingTogether 面板视觉规格**:

```
┌─────── 单个面板内容 (300×400px) ───────┐
│                                          │
│  ┌─ 天空区域 (上 40%) ────────────────┐ │
│  │  ☁ 云朵漂移                        │ │
│  │                                     │ │
│  │  渐变: SkyTop → SkyBottom          │ │
│  └─────────────────────────────────────┘ │
│                                          │
│  ┌─ 码头区域 (中 20%) ────────────────┐ │
│  │  ┌──┐  🧑‍🎣 角色 + 鱼竿            │ │
│  │  │柱│  [站在码头上]                 │ │
│  │  └──┘  栏杆 ══════                  │ │
│  └─────────────────────────────────────┘ │
│                                          │
│  ┌─ 海面区域 (下 40%) ────────────────┐ │
│  │  ～～ 波浪动画 ～～                 │ │
│  │                                     │ │
│  │  🐟 鱼群游动                        │ │
│  │                                     │ │
│  │  渐变: OceanSurface → OceanDeep    │ │
│  └─────────────────────────────────────┘ │
│                                          │
│  [玩家名牌] (底部 18px)                  │
│                                          │
└──────────────────────────────────────────┘
```

**面板间布局规格**:

| 参数 | 值 | 说明 |
|------|-----|------|
| 单面板宽度 | 300px (基准) | 1 人时可更宽 (400px) |
| 单面板高度 | 400px (固定) | 竖向布局 |
| 面板间隔 | 4px | 半透明分隔线 |
| 名牌高度 | 18px | 面板底部玩家名 |
| 最大窗口宽度 | 屏幕宽度 - 100px | 留出桌面边距 |
| 超宽时缩放 | 等比缩小所有面板 | 保持宽高比 |

**面板数 → 窗口尺寸**:

| 玩家数 | 窗口宽度 | 窗口高度 | 单面板宽度 |
|--------|---------|---------|-----------|
| 1 | 400px | 400px | 400px |
| 2 | 604px | 400px | 300px |
| 3 | 908px | 400px | 300px |
| 4 | 1212px | 400px | 300px |

#### 7.6.8 窗口尺寸与定位规格

**Bongo Cat 窗口特征**:
- 小尺寸 (~400×350px)
- 无边框无标题栏
- 透明背景 (仅猫咪可见)
- 始终置顶 (Always on Top)
- 定位在任务栏区域 (屏幕最底部)
- 支持拖拽重定位

**FishingTogether 窗口规格**:

```csharp
// 窗口属性 (Desktop Overlay 模式)
public static class WindowSpec
{
    // 窗口样式
    const uint STYLE = WS_POPUP | WS_VISIBLE;            // 无边框
    const uint EX_STYLE = WS_EX_LAYERED | WS_EX_TOPMOST; // 分层+置顶
    
    // 尺寸计算
    public static int Width(int panelCount) {
        int panelW = panelCount == 1 ? 400 : 300;
        int gap = 4;
        return panelCount * panelW + (panelCount - 1) * gap;
    }
    const int HEIGHT = 400;
    
    // 定位 (默认: 屏幕底部居中, 任务栏上方)
    public static (int x, int y) DefaultPosition(int windowW) {
        int screenW = Screen.currentResolution.width;
        int screenH = Screen.currentResolution.height;
        int x = (screenW - windowW) / 2;
        int y = screenH - HEIGHT - 48;  // 48 = 任务栏高度
        return (x, y);
    }
    
    // 透明: 黑色 (0x000000) 作为透明色
    const uint TRANSPARENT_COLOR = 0x00000000;
}
```

**窗口定位策略**:

```
┌─────────────────── 桌面 (1920×1080) ──────────────────┐
│                                                        │
│                                                        │
│                                                        │
│                                                        │
│                                                        │
│                                                        │
│                                                        │
│              ┌──── 游戏窗口 ────┐                      │
│              │  [P0] [P1] [P2]  │  ← y = 1080-400-48  │
│              │                   │       = 632px       │
│              └───────────────────┘                      │
│  ▲ 48px (任务栏)                                       │
├────────────── 任务栏 ──────────────────────────────────┤
└────────────────────────────────────────────────────────┘
```

#### 7.6.9 网络同步精度与延迟容忍度

**Bongo Cat 的同步需求分析**:
- 桌面宠物场景对延迟容忍度极高
- 用户不期望"精确帧同步"，只期望"看到朋友的猫在动"
- 200-500ms 延迟在此场景下完全不可感知

**FishingTogether 同步精度设计**:

| 数据 | 同步频率 | 延迟容忍 | 精度要求 |
|------|---------|---------|---------|
| FishingState (枚举) | 状态变化时 (15Hz采样) | 300ms+ | 状态正确即可 |
| CharacterState (枚举) | 状态变化时 | 300ms+ | 状态正确即可 |
| InputCount (int) | 每次变化 | 500ms | 最终一致即可 |
| BobberPos (Vector3) | 每 tick | 200ms | 粗略位置 (±0.1) |
| DidCatch (bool) | 事件触发时 | 500ms | 最终一致 |
| Scores (int×3) | 事件触发时 | 1000ms | 最终一致 |

**决策**: 不实现延迟补偿、预测或回滚。

**原因**:
1. Bongo Cat 验证了桌面宠物场景不需要任何延迟补偿
2. 钓鱼动画本身持续 0.5-2.5 秒，200ms 延迟在视觉上不可察觉
3. 没有竞技/对抗元素，玩家不关心精确时机
4. 减少实现复杂度，降低 bug 风险

#### 7.6.10 社交设计原则 (Bongo Cat 对标)

**Bongo Cat 的社交哲学** (引自分析文档):
> "轻社交桌面伴侣"——不强调竞争或合作，而是让朋友的猫咪安静地陪伴在你的猫咪旁边。

**FishingTogether 对标的社交设计原则**:

| 原则 | Bongo Cat 表现 | FishingTogether 表现 |
|------|---------------|---------------------|
| **零压力** | 无排名、无输赢 | 无排名、分数仅自我记录 |
| **被动社交** | 不需要主动互动，正常用电脑就有 | 不需要主动互动，正常打字就推进钓鱼 |
| **视觉陪伴** | 看到朋友的猫在旁边拍打 | 看到朋友在旁边钓鱼 |
| **轻信息量** | 只需知道"朋友在" | 只需知道"朋友在钓鱼/钓到了" |
| **个性表达** | 帽子展示 | 帽子颜色+捕获物展示 |
| **低门槛加入** | 输入房间号即可 | 输入房间号/Steam邀请即可 |
| **随时离开** | 关闭窗口即退出 | 关闭窗口/点击返回即退出 |

**技术实现对社交体验的支撑**:

```
社交需求                       技术映射
─────────────────────────────────────────────────────
"看到朋友在"            →    独立面板实时显示
"朋友在做什么"          →    CharacterState 动画同步
"朋友钓到了什么"        →    ShowCatch + CatchType 展示
"不打扰我的工作"        →    桌面覆盖 + 点击穿透
"随时加入/离开"         →    面板动态增删 + 无复杂状态
"无需学习成本"          →    自动钓鱼循环, 仅需按键
```

#### 7.6.11 与 Bongo Cat 的关键设计差异及原因

| 差异点 | Bongo Cat | FishingTogether | 差异原因 |
|--------|-----------|-----------------|---------|
| 人数上限 | 无明确上限 ("Massively Multiplayer" 标签) | 最多 4 人 | 屏幕宽度限制 + 面板需要完整场景 (BC 仅需小图标) |
| 面板内容 | 仅猫咪动画 (简单) | 完整场景 (天空+海+码头+角色+鱼) | 内容复杂度高，4面板已是性能/视觉上限 |
| 动画复杂度 | 仅拍打/静止 两态 | 7种角色状态 + 5种钓鱼阶段 | 钓鱼有更丰富的状态机 |
| 同步数据量 | 极少 (动画状态+帽子ID) | 10 个 NetworkVariable | 钓鱼系统状态更复杂 |
| 服务端架构 | 推测: 专用服务器 (支持大规模) | Listen Server (Host 模式) | 4人规模不需要专用服务器 |
| 付费模型 | F2P + 帽子DLC | 一次性购买 | 商业决策差异 |

**决策**: 限制 4 人而非 Bongo Cat 的"Massively Multiplayer"。

**原因**:
1. 每个面板包含完整 3D 场景 (天空+海洋+码头+角色+鱼群)，内容远比 BC 的单个猫图标复杂
2. 4 面板 × 每面板 ~30 精灵 = 120 Draw Calls，是 2D 游戏的合理上限
3. 4 面板占 1212px 宽度，在 1920px 屏幕上已占 63%
4. 超过 4 人面板会过小 (<240px)，内容看不清
5. Listen Server 模式下 4 人是网络开销的甜蜜点

---

## 8. 备选方案

### 8.1 渲染架构: 多相机 vs 单相机

| 维度 | 方案A: 多相机 + Viewport Rect ✅ | 方案B: 单相机 + 世界偏移 |
|------|-------------------------------|------------------------|
| 面板隔离 | 物理隔离 (Layer + CullingMask) | 逻辑隔离 (坐标偏移) |
| 独立配置 | 每相机可独立 orthSize/position | 全部共享相机参数 |
| Draw Call | 每面板独立批处理 | 可跨面板合批 |
| 复杂度 | 中 (多相机管理) | 低 (单相机) |
| Bongo Cat 匹配度 | 高 (独立面板感) | 中 (拼接感) |

**选择方案A**。

**决策原因**: Bongo Cat 的每只猫是视觉上完全独立的"方块"，多相机 + Viewport Rect 可以自然实现面板间的视觉分割和独立缩放，且便于后续为每个面板添加独立后处理效果。

**方案B 排除原因**: 世界坐标偏移 20 单位会导致 orthographicSize 需要极大以覆盖所有面板，精灵渲染范围和坐标精度都会受影响。

### 8.2 窗口透明: ColorKey vs DWM

| 维度 | 方案A: SetLayeredWindowAttributes (ColorKey) ✅ | 方案B: DwmExtendFrameIntoClientArea |
|------|------------------------------------------|-------------------------------------|
| 原理 | 指定颜色 (黑色) 被视为透明 | DWM 扩展玻璃边框到整个客户区 |
| 兼容性 | Win7+ | Win7+ (Vista 引入) |
| 精度 | 颜色精确匹配 (可能误透) | 像素 alpha 通道 |
| URP 兼容 | 好 (clear color = black) | 需要额外配置 |
| 性能 | 低开销 | 极低开销 |

**选择方案A (ColorKey)**，保留方案B作为备选。

**决策原因**: ColorKey 方式与 Unity 相机的 `backgroundColor = Color.black` 配合直接，无需修改 URP 管线。若出现误透问题 (黑色精灵被透过)，可切换到 DWM 方案。

### 8.3 网络同步: NetworkVariable vs RPC

| 维度 | 方案A: NetworkVariable ✅ | 方案B: RPC (ClientRpc/ServerRpc) |
|------|--------------------------|----------------------------------|
| 自动同步 | ✅ 值变化时自动广播 | ❌ 需要手动调用 |
| 新玩家加入 | ✅ 自动获取最新值 | ❌ 需要额外状态快照 |
| 带宽 | 中 (每 tick 检查所有变量) | 低 (仅变化时发送) |
| 代码复杂度 | 低 | 中 (需要处理乱序/丢失) |
| 适用场景 | 持续变化的状态 | 一次性事件 |

**选择方案A**。

**决策原因**:
1. 钓鱼游戏有 10 个持续变化的状态需要同步，NetworkVariable 的声明式方式更简洁
2. 新玩家加入时自动获取所有其他玩家的最新状态，无需实现状态快照机制
3. 15Hz tick rate 下 10 个小变量的带宽消耗完全可接受 (约 200 bytes/tick/player)

### 8.4 UI 系统: IMGUI vs UGUI vs UI Toolkit

| 维度 | 方案A: IMGUI ✅ | 方案B: UGUI (Canvas) | 方案C: UI Toolkit |
|------|----------------|---------------------|-------------------|
| 场景依赖 | 无 (代码即 UI) | 需要 Canvas + EventSystem | 需要 UIDocument |
| Zero-Scene-Setup 兼容 | 完美 | 需要运行时创建 Canvas | 需要运行时创建 |
| 迭代速度 | 快 (改代码即生效) | 中 (需要调布局) | 中 |
| 性能 | 中 (每帧重绘) | 好 (脏标记) | 好 |
| 复杂布局 | 差 (手动计算) | 好 (Layout Group) | 好 (Flexbox) |

**选择方案A (IMGUI)**。

**决策原因**: 项目 UI 极其简单 (大厅按钮 + 分数文字 + 面板名牌)，IMGUI 与 Zero-Scene-Setup 完美配合，无需任何资源文件。性能在此复杂度下不是问题。

**缺点承认**: 如果后续 UI 变复杂 (设置面板、自定义界面)，IMGUI 会力不从心，届时需要迁移到 UI Toolkit。

### 8.5 输入模式: 全局钩子 vs RAW Input vs Polling

| 维度 | 方案A: Win32 全局钩子 ✅ | 方案B: Raw Input | 方案C: Unity InputSystem |
|------|------------------------|-----------------|------------------------|
| 窗口外捕获 | ✅ | 仅窗口注册后 | ❌ 仅窗口焦点时 |
| 非焦点捕获 | ✅ | 部分支持 | ❌ |
| 系统负载 | 低 (低级钩子高效) | 极低 | 极低 |
| 安全隐患 | 中 (杀软可能拦截) | 低 | 无 |
| 实现复杂度 | 中 (P/Invoke) | 高 | 低 |

**选择方案A (全局钩子)** 用于桌面覆盖模式，**方案C** 用于传统窗口模式。

**决策原因**: 桌面覆盖模式的核心需求是响应用户在其他应用中的操作 (如打字触发钓鱼)，只有全局钩子可以实现。传统窗口模式下无此需求，使用 Unity InputSystem 更简洁安全。

### 8.6 玩家上限: 4 人 vs 大规模 (Bongo Cat 对比)

| 维度 | 方案A: 最多 4 人 ✅ | 方案B: 大规模 (Bongo Cat 风格 8-20+) |
|------|---------------------|--------------------------------------|
| 面板最小可用宽度 | 300px (内容清晰可见) | < 200px (内容模糊/不可辨) |
| 屏幕占比 (1920px) | 63% (1212px) | > 80% (遮挡桌面) |
| 性能 (Draw Call) | ~120 (可控) | 300+ (需要合批优化) |
| 网络架构 | Listen Server (Host = 玩家) | 需要 Dedicated Server |
| 面板内容复杂度 | 完整场景 (天+海+码头+角色+鱼) | 需简化为图标级别 |
| 实现复杂度 | 低 (直接 NGO 4人) | 高 (需优化、LOD、动态裁剪) |
| 社交体验 | 亲密小群 (朋友间) | 热闹广场 (陌生人) |
| 运营成本 | 0 (P2P + Relay) | 需要服务器成本 |

**选择方案A (4 人上限)**。

**决策原因**:
1. **面板内容差异**: Bongo Cat 每只猫是 ~80×120px 简单图标，FishingTogether 每面板包含完整多层场景 (天空渐变+云+码头+栏杆+角色+鱼竿+鱼线+浮漂+鱼群+波浪)，内容复杂度相差 10 倍
2. **视觉可读性**: 面板低于 240px 宽度时，鱼群/波浪/码头细节无法分辨，失去钓鱼游戏视觉体验
3. **架构简洁**: Listen Server + Relay 可以覆盖 4 人需求，无需引入 Dedicated Server 的运维复杂度
4. **产品定位**: FishingTogether 面向 2-4 好友的亲密社交，而非 Bongo Cat 的 "广场式" 大规模社交
5. **性能确定性**: 4 面板 = 120 Draw Call，在低端硬件 (GTX 1050) 上有确定性保障

**开放问题**: 如果用户强烈需要更多人数，可能的折中方案:
- "观众模式" (只显示 4 个面板 + 额外玩家列表)
- 简化远程面板 (仅角色+鱼竿，去掉背景) 以支持 6-8 人

---

## 9. 横切关注点

### 9.1 性能

#### 9.1.1 目标指标

| 指标 | 目标值 | 测量条件 |
|------|--------|---------|
| 帧率 | ≥ 60fps | 4 人满房, GTX 1050 |
| 启动时间 | < 3s | 到首帧可交互 |
| 内存 | < 200MB | 4 人满房峰值 |
| Draw Call | < 150 | 4 面板全部活跃 |
| 网络带宽 | < 5 KB/s | 每客户端 |

#### 9.1.2 性能预算 (按面板数)

| 指标 | 1人 | 2人 | 3人 | 4人 |
|------|-----|-----|-----|-----|
| 相机数 | 1 | 2 | 3 | 4 |
| Draw Call (估) | ~30 | ~60 | ~90 | ~120 |
| Texture 内存 | ~0.5MB | ~0.5MB | ~0.5MB | ~0.5MB |
| GameObject 数 | ~40 | ~80 | ~120 | ~160 |
| 鱼实例 | ≤8 | ≤16 | ≤24 | ≤32 |
| 波浪动画对象 | 3 | 6 | 9 | 12 |
| NetworkVar 同步 | 0 | 10/tick | 20/tick | 30/tick |

**结论**: 4 面板峰值约 120 Draw Call + 160 GO — 2D 精灵游戏完全在预算内。

#### 9.1.3 已知瓶颈与应对

| 瓶颈 | 现状 | 优化方案 |
|------|------|---------|
| 启动时 Texture2D 生成 | ~20 个小纹理一次性生成 | SpriteCache 避免重复生成 |
| FishPool 计数 | FindObjectsByType 每 3-5s | 改为计数器变量 |
| IMGUI 每帧重绘 | OnGUI 有额外开销 | 内容极简，开销可忽略 |
| 多相机渲染 | 4 相机 = 4 次渲染 | 每面板精灵 < 30 个，开销极低 |

### 9.2 安全

| 关注点 | 评估 | 措施 |
|--------|------|------|
| 反作弊 | **不适用** | 非竞技游戏，分数仅装饰意义 |
| 网络数据验证 | **低风险** | Owner-Write 模式，客户端只能修改自己的数据 |
| 全局钩子安全 | **中风险** | 仅用于桌面覆盖模式，不记录/传输按键内容，仅计数 |
| Steam 令牌 | **由 Steamworks.NET 处理** | 不直接操作认证令牌 |
| 内存安全 | **由 Unity 管理** | C# 托管内存，无 buffer overflow 风险 |

**全局钩子安全设计**:
- 键盘钩子仅记录"有按键按下"事件，**不记录按键内容** (KeyCode)
- 鼠标钩子仅记录"有点击"事件，不记录坐标
- 输入事件不通过网络传输 (仅驱动本地状态机)
- 提供用户开关 (可禁用全局钩子)

### 9.3 可靠性

| 场景 | 处理策略 |
|------|---------|
| Host 崩溃 | 所有客户端收到 disconnect，自动返回大厅，面板清除 |
| 客户端断线 | Host 端 OnClientDisconnected → 销毁该玩家对象 → 其他客户端面板移除 |
| Unity Relay 不可用 | 创建房间失败，显示错误信息，用户可切换到 Steam 模式 |
| Steam 未运行 | 自动回退到 Relay 模式，隐藏 Steam 相关 UI |
| 全局钩子失效 (杀软拦截) | 自动降级到窗口内输入，不影响核心功能 |
| Win32 窗口操作失败 | 保持 Unity 默认窗口模式运行 |

**设计原则**: 所有平台相关功能 (Win32、全局钩子、Steam) 采用"尝试 → 失败时降级"模式，核心钓鱼功能不受影响。

### 9.4 可观测性

| 维度 | 方案 |
|------|------|
| 日志 | `Debug.Log` + 条件编译 `#if UNITY_EDITOR` 详细日志 |
| 网络状态 | GameUI 右上角显示 ConnectionState + 延迟 |
| 面板状态 | Editor 模式下 Inspector 可查看每个面板状态 |
| 性能 | Unity Profiler (Editor) / 帧率显示 (Build) |
| 错误提示 | LobbyUI 显示 ErrorMessage，3 秒后自动清除 |

### 9.5 可扩展性

| 扩展方向 | 设计预留 | 实现难度 |
|---------|---------|---------|
| 更多面板 (>4) | PanelManager.MAX_PANELS 常量，Layer 可用 8-15 | 低 |
| 新鱼种/捕获物 | CatchType 枚举 + CreateXxxSprite() 方法 | 低 |
| 新角色动画 | CharacterState 枚举扩展 | 中 |
| 天气/昼夜系统 | PanelEnvironmentFactory 可扩展 | 中 |
| 聊天系统 | 新 NetworkVariable 或 RPC | 中 |
| 自定义角色 | NetworkVariable<int> 外观配置 | 中 |

### 9.6 兼容性

| 维度 | 策略 |
|------|------|
| Windows 版本 | 最低 Windows 10 (Win32 API 全兼容) |
| 分辨率 | 窗口尺寸自适应屏幕 (CalculateWindowWidth 限制不超屏幕) |
| 多显示器 | 窗口默认在主显示器，支持拖拽到其他显示器 |
| 网络版本 | NetworkVariable 向前兼容 (新增变量不影响旧客户端) |
| Steam API | Steamworks.NET 稳定版本，向后兼容 |
| DPI 缩放 | 使用 Screen.currentResolution 获取实际像素尺寸 |

### 9.7 可维护性

| 设计决策 | 可维护性收益 |
|---------|-------------|
| Zero-Scene-Setup | 无场景文件合并冲突，代码即真相 |
| 单目录 14 文件 | 文件少，依赖关系清晰 |
| 静态工具类 (ProceduralSprites) | 无状态，可独立测试 |
| 面板隔离 | 修改单面板逻辑不影响其他面板 |
| 条件编译隔离 Steam | 无 Steam 时代码仍可编译运行 |

---

## 10. 依赖分析

### 10.1 上游依赖 (本系统依赖的)

| 依赖 | 版本 | 可替代性 | 不可用时策略 |
|------|------|---------|-------------|
| Unity Engine | 6000.0.74f1 | 不可替代 | — |
| URP | 17.0.4 | 可切换 Built-in RP | 渲染功能降级 |
| Netcode for GameObjects | 2.2.0 | 可替换 Mirror/Fusion | 需重写网络层 |
| Unity Transport | 2.4.0 | NGO 绑定 | — |
| Unity Relay | 1.1.1 | 可用 Steam P2P 替代 | 仅 Steam 联机 |
| Unity Authentication | 3.3.1 | Relay 前置依赖 | 仅 Steam 联机 |
| Input System | 1.19.0 | 可回退 old Input Manager | API 变更 |
| Steamworks.NET | — | Steam 联机必需 | 仅 Relay 联机 |
| Windows OS | 10+ | 桌面覆盖依赖 Win32 | 传统窗口模式 |

### 10.2 下游影响

无 — 本项目是终端产品，不被其他系统依赖。

### 10.3 外部服务依赖

| 服务 | 提供商 | SLA | 不可用影响 |
|------|--------|-----|-----------|
| Unity Relay | Unity Technologies | 99.9% | 无法创建/加入 Relay 房间 |
| Unity Authentication | Unity Technologies | 99.9% | 无法使用 Relay |
| Steam Network | Valve | 99.99% | 无法使用 Steam 联机/好友邀请 |

### 10.4 版本约束

- Unity 6000.x 要求 .NET Standard 2.1+
- NGO 2.2.0 要求 Unity Transport 2.x
- Steamworks.NET 要求 Steam SDK 对应版本 DLL
- URP 17 随 Unity 6000.0 发行

---

## 11. 迁移与上线方案

### 11.1 从"共享世界"到"独立面板"的迁移路径

```
Phase 1: 面板基础架构
    │
    ├─ 新增 PanelManager + PlayerPanel
    ├─ 新增 PanelEnvironmentFactory
    ├─ 修改 GameBootstrap: 不再创建全局环境
    ├─ 修改 NetworkPlayer: OnNetworkSpawn 改用 PanelManager
    │
    ├─ 验收: 单人模式下单面板正常运行
    │
Phase 2: 多面板联机
    │
    ├─ 实现 Viewport Rect 动态分割
    ├─ 实现 Layer 隔离
    ├─ 实现面板增删动画
    ├─ 修改 GameUI: 面板内 UI
    │
    ├─ 验收: 2-4人联机，各面板独立运行
    │
Phase 3: 桌面覆盖
    │
    ├─ 新增 DesktopOverlayWindow (Win32 P/Invoke)
    ├─ 新增 ClickThroughManager
    ├─ 新增 WindowDragger
    ├─ 新增 SpriteCache
    │
    ├─ 验收: 无边框透明窗口，透明区域穿透
    │
Phase 4: 全局输入 + 打磨
    │
    ├─ 新增 GlobalInputHook
    ├─ 新增 PanelNameplate
    ├─ 新增 PanelSeparators
    ├─ 实现 InputMode 切换
    │
    ├─ 验收: 全功能联机 + 桌面覆盖 + 全局输入
    │
```

### 11.2 向后兼容

- Phase 1 期间 **不删除** 现有共享世界代码，通过配置开关选择模式
- Phase 2 完成后验证无回归，再删除旧代码路径
- NetworkVariable 结构不变，无需数据迁移

### 11.3 回滚方案

| 阶段 | 回滚方式 | 代价 |
|------|---------|------|
| Phase 1 | Git revert，恢复 GameBootstrap 旧逻辑 | 低 |
| Phase 2 | 禁用 PanelManager，启用旧路径 | 低 |
| Phase 3 | 禁用 DesktopOverlayWindow，使用传统窗口 | 低 (功能降级) |
| Phase 4 | 禁用 GlobalInputHook，使用窗口内输入 | 低 (功能降级) |

**关键**: 所有新功能采用渐进式添加，通过开关切换，不破坏现有工作代码。

### 11.4 发布前检查清单

- [ ] 4 人房间稳定运行 10 分钟无崩溃
- [ ] 桌面覆盖模式透明渲染正确
- [ ] 玩家加入/离开面板动画流畅
- [ ] 全局钩子正常工作且不影响其他应用
- [ ] Steam 好友邀请流程畅通
- [ ] 无 Steam 时 Relay 模式正常
- [ ] 窗口拖拽/定位正确
- [ ] 显示模式持久化有效
- [ ] 内存无泄漏 (多次加入/离开房间)
- [ ] 杀毒软件不误报

---

## 12. 测试策略

### 12.1 测试金字塔

```
            /  集成测试  \
           / (联机场景)   \
          ──────────────────
         /   功能测试        \
        / (单面板完整流程)    \
       ──────────────────────
      /     单元测试           \
     / (ProceduralSprites,     \
    /   PanelLayout, 状态机)    \
   ──────────────────────────────
```

### 12.2 单元测试

| 模块 | 测试内容 | 方法 |
|------|---------|------|
| ProceduralSprites | 纹理尺寸/像素正确性 | EditMode Test |
| PanelLayout | Viewport 计算准确性 | EditMode Test |
| FishingSystem 状态机 | 状态转换合法性 | PlayMode Test |
| ConnectionState 转换 | 状态机完整性 | EditMode Test |
| SpriteCache | 缓存命中/未命中 | EditMode Test |

### 12.3 集成测试

| 场景 | 验证内容 | 方法 |
|------|---------|------|
| 2 人联机 | 面板创建+同步+移除 | 双 Editor 实例 (ParrelSync) |
| 4 人满房 | 性能/内存在预算内 | 4 客户端压测 |
| 玩家中途退出 | 面板正确移除+重新布局 | 手动断开测试 |
| Host 迁移 | Host 断开后行为 | 强制关闭 Host |

### 12.4 平台测试

| 测试项 | 环境 | 验证 |
|--------|------|------|
| 桌面覆盖 | Win10 + Win11 | 透明渲染一致 |
| 全局钩子 | 有杀软环境 | 钩子不被拦截 |
| DPI 缩放 | 100%/125%/150% | 窗口尺寸正确 |
| 多显示器 | 双屏 | 窗口不越界 |
| Steam 未运行 | 无 Steam 进程 | 正常降级到 Relay |

### 12.5 异常场景测试

| 场景 | 预期行为 |
|------|---------|
| 启动时无网络 | 显示"网络不可用"，单人模式可用 |
| 联机中断网 | 自动断开，返回大厅 |
| 快速创建/销毁面板 | 无内存泄漏 |
| 最小化窗口 | 暂停渲染，恢复后正常 |
| Sleep 后唤醒 | 网络重连或提示断开 |

---

## 13. 开放问题

| # | 问题 | 影响范围 | 截止日期 | 状态 |
|---|------|---------|---------|------|
| 1 | ColorKey 透明是否会导致黑色精灵被误透？ | 桌面覆盖模式 | Phase 3 启动前 | 待验证 |
| 2 | URP 下 Camera.backgroundColor = clear 是否生效？ | 透明窗口 | Phase 3 | 需要 PoC |
| 3 | 全局钩子是否影响游戏 (如网游反作弊检测)？ | 用户体验 | Phase 4 | 待调研 |
| 4 | 杀毒软件对全局钩子的误报率？ | 发布 | 发布前 | 待测试 |
| 5 | 是否需要支持 Host 迁移 (Host 断开后自动切换新 Host)？ | 网络可靠性 | 未定 | 讨论中 |
| 6 | SpriteCache 是否需要 LRU 淘汰策略？ | 内存 | Phase 3 | 待评估 |
| 7 | 面板最大数量是否需要支持配置？(而非固定 4) | 扩展性 | 未来迭代 | 低优先级 |

---

## 14. 里程碑

| 阶段 | 内容 | 交付物 | 验收标准 |
|------|------|--------|---------|
| **M0** (当前) | 共享世界联机 | 现有代码 | 2-4人共享场景联机可用 ✅ |
| **M1** | 面板基础架构 | PanelManager + PlayerPanel + PanelEnvironmentFactory | 单人单面板等效现有体验 |
| **M2** | 多面板联机 | Viewport 分割 + Layer 隔离 + 面板动画 | 4 人各面板独立运行 |
| **M3** | 桌面覆盖模式 | DesktopOverlayWindow + ClickThrough + SpriteCache | 透明无边框置顶窗口 |
| **M4** | 全局输入 + 打磨 | GlobalInputHook + Nameplate + 过渡动画 | 全功能可用 |
| **M5** | 发布准备 | 测试 + 性能优化 + Steam 上架 | 通过所有测试项 |

---

## 15. 参考资料

| 资料 | 说明 |
|------|------|
| [Bongo Cat 联机分析](./BongoCat_Multiplayer_Analysis.md) | Bongo Cat 联机架构逆向分析 |
| [功能设计文档](./FunctionalDesign.md) | 产品功能需求定义 |
| [Unity Netcode for GameObjects 文档](https://docs-multiplayer.unity3d.com/) | NGO 官方文档 |
| [Unity Relay 文档](https://docs.unity.com/relay/) | Relay 服务文档 |
| [Steamworks.NET 文档](https://steamworks.github.io/) | Steam API 封装 |
| [Win32 SetWindowLong](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowlongw) | 窗口样式 API |
| [Win32 SetWindowsHookEx](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowshookexw) | 全局钩子 API |

---

## 16. 附录

### 附录A: 技术栈完整版本表

| 组件 | 版本 | 用途 |
|------|------|------|
| Unity Editor | 6000.0.74f1 | 引擎 |
| URP | 17.0.4 | 渲染管线 |
| Netcode for GameObjects | 2.2.0 | 网络框架 |
| Unity Transport | 2.4.0 | 底层传输 |
| Unity Relay | 1.1.1 | NAT 穿透中继 |
| Unity Authentication | 3.3.1 | UGS 身份验证 |
| Input System | 1.19.0 | 输入处理 |
| Multiplayer Center | 1.0.0 | 多人开发中心 |
| Steamworks.NET | — | Steam API |
| Steam App ID | 480 (测试) | 平台标识 |

### 附录B: 文件职责索引

| 文件 | 行数估 | 核心职责 | 设计模式 |
|------|--------|---------|---------|
| `GameBootstrap.cs` | ~200 | 场景引导，创建所有环境对象 | Singleton + Bootstrap |
| `FishingSystem.cs` | ~400 | 钓鱼玩法逻辑，状态机驱动 | State Machine |
| `FishingCharacter.cs` | ~250 | 角色动画，Transform 操作 | State Machine |
| `NetworkSetup.cs` | ~350 | 网络基础设施，Relay/Steam 连接 | Singleton |
| `NetworkPlayer.cs` | ~300 | 网络同步桥接，10 个 NetworkVariable | Component |
| `SteamManager.cs` | ~100 | Steam API 生命周期 | Singleton |
| `SteamLobbyManager.cs` | ~200 | Steam 大厅操作 | Singleton |
| `DesktopPetWindow.cs` | ~80 | 显示模式切换 | Static Utility |
| `GameUI.cs` | ~150 | 游戏 HUD (IMGUI) | — |
| `LobbyUI.cs` | ~250 | 大厅界面 (IMGUI) | — |
| `FishPool.cs` | ~80 | 鱼群生成管理 | Object Pool (简化) |
| `SwimmingFish.cs` | ~120 | 鱼个体 AI | State Machine |
| `OceanWaves.cs` | ~60 | 波浪动画 | — |
| `ProceduralSprites.cs` | ~300 | 精灵生成工具 | Static Utility |

### 附录C: Sorting Order 分配表

| Order 范围 | 内容 | 说明 |
|-----------|------|------|
| -100 | 天空背景 | 最远 |
| -95 | 云朵 | 天空装饰 |
| -90 | 海洋 | 水面 |
| -85 ~ -83 | 波浪层 (3层) | 深度区分 |
| -80 | 水下鱼群 | 海面以下 |
| -55 | 码头支撑柱 | 结构最后方 |
| -50 | 码头平台 | 站立面 |
| -49 | 木板纹理线 | 码头细节 |
| -48 ~ -47 | 栏杆 | 码头前景 |
| 4 ~ 9 | 角色身体部件 | 躯干/腿 |
| 10 ~ 13 | 角色头部/帽子 | 面部 |
| 14 ~ 16 | 鱼竿/鱼线 | 手持物 |
| 12 | 浮漂 | 水面 |
| 20 | 捕获物品展示 | 最前方 |

### 附录D: 网络数据流时序图

```
Client A (Host)              Server Logic              Client B
     │                           │                        │
     │  StartHost()              │                        │
     │──────────────────────────▶│                        │
     │                           │                        │
     │  OnNetworkSpawn()         │                        │
     │  CreatePanel(0, local)    │                        │
     │                           │                        │
     │                           │         StartClient()  │
     │                           │◀───────────────────────│
     │                           │                        │
     │                           │  OnClientConnected(B)  │
     │                           │  Spawn PlayerObject(B) │
     │                           │───────────────────────▶│
     │                           │                        │
     │  OnNetworkSpawn() [B]     │   OnNetworkSpawn()     │
     │  CreatePanel(1, remote)   │   CreatePanel(1, local)│
     │                           │   CreatePanel(0, remote)│
     │                           │                        │
     │  [Game Loop - 15Hz]       │                        │
     │  SyncStateOut()           │                        │
     │  Write NetVars ──────────▶│──── Replicate ────────▶│
     │                           │                        │  ApplyRemoteState()
     │                           │                        │
     │                           │◀── Write NetVars ──────│  SyncStateOut()
     │  ApplyRemoteState() ◀────│                        │
     │                           │                        │
```

### 附录E: 关键常量表

| 常量 | 值 | 所在模块 | 决策原因 |
|------|-----|---------|---------|
| MaxPlayers | 4 | NetworkSetup | 屏幕宽度限制 |
| InputsToReel | 5 | FishingSystem | 平衡节奏感 |
| catchChance | 0.6f | FishingSystem | 60% 正反馈率 |
| castDuration | 0.5f | FishingSystem | 抛竿动画舒适时长 |
| reelDuration | 0.8f | FishingSystem | 收线动画舒适时长 |
| showCatchTime | 2.5s | FishingSystem | 展示+庆祝够看清 |
| showNothingTime | 1.5s | FishingSystem | 失望情绪表达 |
| TickRate | 15 | NetworkSetup | 钓鱼不需要高频同步 |
| maxFish | 8 | FishPool | 每面板视觉上限 |
| blinkDuration | 0.15f | FishingCharacter | 自然眨眼速度 |
| PANEL_WORLD_OFFSET | 20f | PlayerPanel | 面板间不可见 |
| MAX_PANELS | 4 | PanelManager | 对应 MaxPlayers |
| SteamAppId | 480 | SteamManager | Spacewar 测试用 |
| TASKBAR_HEIGHT | 48 | WindowPositioning | Win 默认任务栏 |
| cam.orthographicSize | 4.0f | PlayerPanel | 适合面板比例 |
| PPU | 100 | ProceduralSprites | Unity 标准值 |

### 附录F: 条件编译配置

| 符号 | 用途 | 影响文件 |
|------|------|----------|
| `STEAM_BUILD` | 启用 Steam 集成 | SteamManager, SteamLobbyManager, NetworkSetup, LobbyUI, GameBootstrap |

| 构建配置 | STEAM_BUILD | 传输方式 | 场景 |
|---------|-------------|---------|------|
| Editor 开发 | 未定义 | Unity Relay | 日常开发调试 |
| Steam 测试 | 定义 (Steam 未运行) | Unity Relay (回退) | Steam 功能测试 |
| 正式发布 | 定义 | Steam P2P | 用户使用 |

---

*本文档是活文档，随项目演进持续更新。下次重大更新: M1 完成后。*
