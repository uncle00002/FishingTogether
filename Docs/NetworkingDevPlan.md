# FishingTogether 联机系统开发计划

## 迭代总览

| 迭代 | 主题 | Story 数 | 核心交付 |
|------|------|---------|---------|
| Sprint 1 | 面板基础架构 | 7 | 单面板独立场景替代共享世界 |
| Sprint 2 | 多面板联机 | 8 | 2-4人独立面板并排显示 |
| Sprint 3 | 桌面覆盖窗口 | 6 | 无边框透明置顶窗口 |
| Sprint 4 | 全局输入与社交打磨 | 6 | 全局钩子 + 面板名牌 + 过渡动画 |
| Sprint 5 | 测试与发布准备 | 6 | 全量测试 + 性能优化 + Steam 上架 |

---

## Sprint 1: 面板基础架构

**目标**: 用 PlayerPanel 独立面板替代当前共享世界，单人模式下单面板等效于现有体验。

### S1-1: 创建 PanelManager 单例

**描述**: 新建 `PanelManager` 类，负责面板的创建、销毁和布局管理。

**验收标准**:
- PanelManager 在 GameBootstrap.Awake 中创建
- 提供 `CreatePanel(int playerIndex, bool isLocal)` 和 `RemovePanel(int playerIndex)` 接口
- 提供 `Instance` 静态属性，`PanelCount` 和 `LocalPanel` 查询
- playerIndex 范围 [0,3]，重复创建抛异常

---

### S1-2: 创建 PlayerPanel 基础结构

**描述**: 新建 `PlayerPanel` 类，作为单个玩家的独立游戏视图容器。

**验收标准**:
- PlayerPanel 包含 `PanelIndex`、`PanelCamera`、`Character`、`FishingSystem`、`IsLocal` 属性
- 提供 `Initialize(int index, int totalPanels, bool isLocal)` 方法
- 为每个面板创建独立的 Camera (正交)
- Camera 使用 Viewport Rect 控制在屏幕上的显示区域
- Camera.cullingMask 只渲染自己 Layer 的内容

---

### S1-3: 创建 PanelEnvironmentFactory

**描述**: 将 GameBootstrap 中的环境创建逻辑 (天空/海洋/码头/波浪/云/鱼) 提取为工厂方法，为每个面板独立创建完整环境。

**验收标准**:
- 提取 `CreatePanelEnvironment(Transform parent, int layer)` 方法
- 环境对象包含: 天空渐变、海洋渐变、3层波浪、码头(平台+木板线+柱子+栏杆)、3朵云、鱼群
- 所有对象挂载在面板 Transform 下
- 所有 SpriteRenderer 设置到面板专属 Layer
- 环境对象的排序层级 (Sorting Order) 沿用附录C定义

---

### S1-4: 面板内创建角色和钓鱼系统

**描述**: PlayerPanel.Initialize 中创建 FishingCharacter 和 FishingSystem，角色固定在面板场景的码头位置。

**验收标准**:
- 角色精灵树完整 (头/身体/四肢/帽子/眼睛/嘴巴) 且全部在面板 Layer
- FishingSystem 挂载到面板内并绑定角色
- isLocal=true 时 FishingSystem 响应本地输入
- isLocal=false 时 FishingSystem 等待远程状态输入
- 鱼竿/鱼线/浮漂也在面板 Layer 内渲染

---

### S1-5: 修改 GameBootstrap 接入面板系统

**描述**: GameBootstrap.Awake 不再创建全局环境对象，改为创建 PanelManager。单人模式通过 PanelManager.CreatePanel 创建面板。

**验收标准**:
- GameBootstrap.Awake 中: SetupCamera → CreatePanelManager → CreateNetworkSetup
- 不再调用 CreateSky/CreateOcean/CreatePier/CreateFishSpawner/CreateClouds
- StartSinglePlayer 改为调用 `PanelManager.Instance.CreatePanel(0, isLocal: true)`
- 主相机 backgroundColor 设为深色 (面板间背景色)
- 单人模式下视觉体验等效于旧版

---

### S1-6: Layer 分配方案实现

**描述**: 为每个面板分配独立的 Unity Layer，保证面板间渲染隔离。

**验收标准**:
- 面板 0 使用 Layer 8, 面板 1 使用 Layer 9, 面板 2 使用 Layer 10, 面板 3 使用 Layer 11
- `SetLayerRecursive(GameObject go, int layer)` 工具方法递归设置所有子对象
- 每个面板 Camera.cullingMask 只包含自己的 Layer
- 面板内新动态创建的对象 (浮漂、捕获物展示) 也需设为正确 Layer

---

### S1-7: Sprint 1 验收测试

**描述**: 验证单人模式下新面板系统等效旧版体验。

**验收标准**:
- 单人模式启动后，面板内可见完整场景 (天空+云+海+波浪+码头+角色+鱼群)
- 钓鱼完整循环正常: Casting → Waiting → 按键5次 → Reeling → ShowCatch/ShowNothing → 循环
- 鱼群游动、波浪动画、云朵漂移正常
- 无报错、无内存泄漏
- 帧率 ≥ 60fps

---

## Sprint 2: 多面板联机

**目标**: 联机时每个玩家拥有独立面板，并排显示，各自独立运行。

### S2-1: 修改 NetworkPlayer 接入面板系统

**描述**: NetworkPlayer.OnNetworkSpawn 改用 PanelManager 创建面板，OnNetworkDespawn 移除面板。

**验收标准**:
- OnNetworkSpawn: 计算 playerIndex → `PanelManager.Instance.CreatePanel(playerIndex, IsOwner)`
- 获取返回的 PlayerPanel，绑定 Character 和 FishingSystem 引用
- OnNetworkDespawn: `PanelManager.Instance.RemovePanel(panelIndex)`
- Host 上: 本地面板 isLocal=true，其他玩家面板 isLocal=false
- Client 上: 自己的面板 isLocal=true，其他所有人面板 isLocal=false

---

### S2-2: Viewport Rect 动态分割

**描述**: PanelManager 根据当前面板数量，重新计算每个面板的 Camera.Viewport Rect 实现水平等宽分割。

**验收标准**:
- 1面板: rect = (0, 0, 1, 1) 全屏
- 2面板: rect = (0, 0, 0.5, 1) 和 (0.5, 0, 0.5, 1)
- 3面板: 等宽三分
- 4面板: 等宽四分
- 面板数变化时 `RecalculateViewports()` 自动调用
- 面板间预留 2px 间隔 (通过 Viewport Rect 缩小实现)

---

### S2-3: NetworkVariable 同步接入面板

**描述**: NetworkPlayer.SyncStateOut 和 ApplyRemoteState 绑定到面板内的 FishingSystem 和 FishingCharacter。

**验收标准**:
- 本地面板: HandleInput → UpdateState → SyncStateOut (写 10 个 NetworkVariable)
- 远程面板: NetworkVariable 变化 → ApplyRemoteState → 驱动角色动画和钓鱼视觉
- 远程面板角色状态 (兴奋/收线/庆祝/失望) 与本地端一致
- 远程面板浮漂位置与本地端近似同步 (容忍 200ms 延迟)
- 远程面板捕获物展示 (ShowCatch) 正确显示鱼/靴/宝图标

---

### S2-4: 玩家加入时面板动态添加

**描述**: 新玩家加入房间时，所有客户端创建新面板并重新布局。

**验收标准**:
- 新玩家 NetworkPlayer spawn → 所有客户端 OnNetworkSpawn → CreatePanel
- 所有已有面板 Viewport Rect 重新计算 (RecalculateViewports)
- 新面板内环境+角色+钓鱼系统完整创建
- 新面板内的鱼群/波浪/云独立运行（与其他面板不同步，这是正确的）

---

### S2-5: 玩家离开时面板动态移除

**描述**: 玩家断开时，所有客户端移除对应面板并重新布局。

**验收标准**:
- 客户端断线 → Host 端 OnClientDisconnected → NGO 自动销毁该 NetworkPlayer
- 所有客户端 OnNetworkDespawn → PanelManager.RemovePanel
- 该面板 GameObject 销毁 (Camera + 环境 + 角色 + 钓鱼系统全部清理)
- Layer 编号回收可被新玩家复用
- 剩余面板 Viewport Rect 重新排列
- 无"幽灵面板"残留

---

### S2-6: 捕获物展示修复

**描述**: FishingSystem 中 caughtItemDisplay 需要在面板内正确渲染 (正确 Layer + 正确 Sorting Order + 正确 Parent)。

**验收标准**:
- caughtItemDisplay 创建时 parent 设为角色 Transform (而非 null)
- SpriteRenderer 的 Layer 设为面板专属 Layer
- Sorting Order = 20 + 面板偏移 (确保在角色上方)
- 捕获物在面板内正确显示，不跑到其他面板

---

### S2-7: 运行时预制体注册

**描述**: Netcode 要求 PlayerPrefab 注册，当前 Zero-Scene-Setup 需要运行时创建并注册预制体。

**验收标准**:
- GameBootstrap 或 NetworkSetup 中运行时创建 NetworkPlayer 预制体
- 预制体注册到 `NetworkManager.AddNetworkPrefab()`
- 实现 `INetworkPrefabInstanceHandler` 确保 Spawn 时对象正确激活
- 多次创建/销毁房间不报错

---

### S2-8: Sprint 2 验收测试

**描述**: 验证 2-4 人联机面板功能完整。

**验收标准**:
- 2人联机: 两个面板并排，各自独立钓鱼，远程动画同步
- 3人联机: 三面板布局正确
- 4人联机: 四面板布局正确，帧率 ≥ 60fps
- 玩家中途加入: 新面板正确出现，已有面板重新排列
- 玩家中途退出: 面板正确消失，剩余面板重新排列
- Host 断开: 所有客户端返回大厅
- 远程面板钓鱼全循环视觉正确 (抛竿→等待→兴奋→收线→展示)

---

## Sprint 3: 桌面覆盖窗口

**目标**: 实现无边框透明置顶窗口，游戏内容浮在桌面上方，透明区域可穿透点击。

### S3-1: 创建 DesktopOverlayWindow (Win32 透明窗口)

**描述**: 新建 `DesktopOverlayWindow` 类，使用 Win32 P/Invoke 设置窗口为无边框、透明、始终置顶。

**验收标准**:
- 窗口样式: `WS_POPUP | WS_VISIBLE` (无标题栏无边框)
- 扩展样式: `WS_EX_LAYERED | WS_EX_TOPMOST` (分层+置顶)
- 使用 `SetLayeredWindowAttributes` 设置 ColorKey 透明 (黑色 0x000000 透明)
- 相机 backgroundColor 设为 Color.black 对应 ColorKey
- 面板内容可见，面板外区域完全透明可看到桌面
- `#if UNITY_STANDALONE_WIN && !UNITY_EDITOR` 条件编译

---

### S3-2: 窗口尺寸随面板数动态调整

**描述**: 窗口宽度根据面板数量自动计算: 1人=400px，2-4人=N×300+(N-1)×4 px。高度固定 400px。

**验收标准**:
- `CalculateWindowWidth(int panelCount)` 方法
- 面板数变化时调用 `SetWindowPos` 更新窗口尺寸
- 窗口不超过屏幕宽度 - 100px，超出时等比缩放所有面板
- 窗口默认定位: 屏幕底部水平居中，任务栏上方 48px

---

### S3-3: 点击穿透 (Click-Through)

**描述**: 窗口透明区域的鼠标事件穿透到下方桌面/应用，非透明区域 (面板内) 仍然接收输入。

**验收标准**:
- 透明区域鼠标点击穿透到桌面
- 面板区域鼠标点击正常被 Unity 接收
- 穿透使用 `WS_EX_TRANSPARENT` 或 per-pixel hit test
- 不影响钓鱼输入 (键盘输入不受穿透影响)

---

### S3-4: 窗口拖拽

**描述**: 用户可以拖拽窗口改变桌面位置。位置通过 PlayerPrefs 持久化。

**验收标准**:
- 在面板区域按住鼠标左键并拖动可移动窗口
- 拖动阈值 4px (避免误触)
- 拖动期间 `IsDraggingWindow = true`，FishingSystem 不处理输入
- 窗口释放后位置保存到 PlayerPrefs (`WindowPosX`, `WindowPosY`)
- 下次启动恢复上次位置

---

### S3-5: SpriteCache 纹理共享

**描述**: 多个面板共享相同的程序化精灵 (如天空、海洋纹理)，避免重复生成浪费内存。

**验收标准**:
- SpriteCache 静态类，提供 `GetOrCreate(string key, Func<Sprite> factory)` 方法
- 相同参数的精灵只生成一次，后续复用
- 4面板满房时纹理内存 < 0.5MB (共享后)
- 面板销毁时不释放共享纹理 (由 Cache 管理生命周期)

---

### S3-6: Sprint 3 验收测试

**描述**: 验证桌面覆盖模式功能完整。

**验收标准**:
- Build 后窗口无边框、透明背景、始终置顶
- 透明区域可看到桌面壁纸/其他应用
- 透明区域鼠标可点击桌面图标/其他应用
- 面板区域显示完整钓鱼场景
- 窗口可拖拽到桌面任意位置
- 窗口位置关闭后重启保持
- 联机时窗口宽度随玩家数正确调整
- Win10 和 Win11 下透明渲染一致

---

## Sprint 4: 全局输入与社交打磨

**目标**: 桌面覆盖模式下捕获全局键盘/鼠标输入，添加面板名牌和过渡动画。

### S4-1: 全局输入钩子 (GlobalInputHook)

**描述**: 使用 Win32 低级钩子 (`WH_KEYBOARD_LL`, `WH_MOUSE_LL`) 捕获窗口外的键盘/鼠标输入。

**验收标准**:
- `SetWindowsHookEx` 注册键盘和鼠标低级钩子
- 钩子回调仅触发"有按键/有点击"事件，**不记录具体按键内容**（安全要求）
- 事件通过 `FishingSystem.OnExternalInput()` 推进钓鱼进度
- 仅 isLocal 面板响应全局输入
- 程序退出时 `UnhookWindowsHookEx` 清理钩子
- 提供用户开关 (可禁用全局钩子)
- `#if UNITY_STANDALONE_WIN && !UNITY_EDITOR` 条件编译

---

### S4-2: InputMode 切换

**描述**: 支持两种输入模式: 全局钩子 (桌面覆盖) 和 Unity InputSystem (传统窗口)。

**验收标准**:
- 桌面覆盖模式: 自动启用全局钩子，关闭 Unity InputSystem 输入
- 传统窗口模式 (全屏/窗口): 使用 Unity InputSystem，不注册钩子
- 全局钩子注册失败时自动降级到 Unity InputSystem
- FishingSystem 通过 InputMode 判断输入来源
- 模式切换不中断正在进行的钓鱼循环

---

### S4-3: 面板名牌 (PanelNameplate)

**描述**: 每个面板底部显示玩家标识 (如 "玩家 1"、"玩家 2")。

**验收标准**:
- 名牌高度 18px，位于面板底部
- 显示文字: "玩家 {N}" (N = playerIndex + 1)
- 本地玩家名牌有特殊高亮色 (如黄色)
- 远程玩家名牌为白色/灰色
- 名牌不遮挡面板内容 (Viewport Rect 预留空间)

---

### S4-4: 面板分隔线 (PanelSeparators)

**描述**: 相邻面板之间绘制半透明分隔线，增强独立感。

**验收标准**:
- 分隔线宽度 2-4px，颜色为半透明白色或深色
- 仅在多面板 (≥2) 时绘制
- 分隔线随面板布局自动调整位置
- 桌面覆盖模式下分隔线不影响透明穿透

---

### S4-5: 面板增删过渡动画

**描述**: 新面板加入时从右侧滑入，面板移除时向右滑出，已有面板平滑地重新排列。

**验收标准**:
- 新面板滑入动画时长 0.3s (从右侧屏幕外→目标位置)
- 面板移除滑出动画时长 0.3s (当前位置→右侧屏幕外)
- 已有面板重排时平滑过渡 (Viewport Rect 线性插值 0.3s)
- 窗口宽度变化时平滑动画 (SetWindowPos 分多帧调整)
- 动画期间钓鱼系统正常运行不中断

---

### S4-6: Sprint 4 验收测试

**描述**: 验证全局输入和社交打磨功能完整。

**验收标准**:
- 桌面覆盖模式下在其他应用打字/点击可推进钓鱼
- 全局钩子被杀软拦截时自动降级，不影响游戏运行
- 面板名牌显示正确，本地高亮
- 面板分隔线显示正常
- 玩家加入/离开时过渡动画流畅
- 联机 + 桌面覆盖 + 全局输入三者协同正常

---

## Sprint 5: 测试与发布准备

**目标**: 全量测试、性能优化、Steam 上架准备。

### S5-1: 多人稳定性压测

**描述**: 4人满房长时间运行，验证无崩溃、无内存泄漏。

**验收标准**:
- 4人房间连续运行 10 分钟无崩溃
- 多次创建/加入/离开房间循环 20 次无报错
- 内存增长 < 10MB/小时 (无泄漏)
- Host 断线后所有客户端正确返回大厅
- 客户端断线后面板正确清理

---

### S5-2: 性能优化达标

**描述**: 确保 4 面板满房时性能指标在预算内。

**验收标准**:
- 帧率 ≥ 60fps (GTX 1050 级别硬件)
- Draw Call < 150 (4面板)
- 内存 < 200MB (4面板峰值)
- 网络带宽 < 5 KB/s (每客户端)
- 启动到首帧可交互 < 3s

---

### S5-3: 平台兼容性测试

**描述**: 在不同 Windows 环境下验证桌面覆盖功能。

**验收标准**:
- Win10 22H2 + Win11 23H2: 透明渲染一致
- DPI 缩放 100%/125%/150%: 窗口尺寸正确
- 多显示器: 窗口不越界，可拖拽到副屏
- 有杀毒软件环境: 全局钩子不被拦截 (或优雅降级)
- 无 Steam 客户端: Relay 模式正常工作

---

### S5-4: 异常场景测试

**描述**: 测试各种异常和边界情况。

**验收标准**:
- 启动无网络: 显示错误信息，单人模式可用
- 联机中断网: 自动断开返回大厅
- 最小化后恢复: 渲染正常
- 系统休眠唤醒后: 网络状态正确
- 房间已满 (4/4) 时加入: 显示"房间已满"错误
- 无效房间号加入: 显示"房间号无效"错误

---

### S5-5: 显示模式与桌面覆盖模式整合

**描述**: 将现有显示模式 (全屏/窗口大/中/小) 与桌面覆盖模式整合为统一的模式选择。

**验收标准**:
- 显示模式选项: 桌面覆盖 / 全屏 / 窗口(大) / 窗口(中) / 窗口(小)
- 桌面覆盖模式: 使用 DesktopOverlayWindow (透明+置顶+全局输入)
- 其他模式: 使用 DesktopPetWindow 逻辑 (传统窗口 + Unity InputSystem)
- LobbyUI 中显示模式切换按钮正确反映当前模式
- 选择持久化到 PlayerPrefs
- 模式切换时面板系统不受影响

---

### S5-6: Steam 上架准备

**描述**: 完成 Steam 上架所需的技术准备。

**验收标准**:
- steam_appid.txt 替换为正式 App ID (当前为测试用 480)
- Steam Build 编译通过 (`#if STEAM_BUILD` 路径无报错)
- Steam 好友邀请流程畅通: 创建房间 → 邀请好友 → 好友接受 → 加入成功
- Steam Overlay 不与桌面覆盖窗口冲突
- Steamworks DLL 打包正确
