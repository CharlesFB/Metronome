# FB Metronome 详细使用教程

适用版本：当前项目 `0.1.0`，Unity `2022.3.62f2`。  
更新日期：2026-11-19。本文按当前源码说明实际行为；未实现的功能会明确标出。

这份教程从运行示例开始，随后完成“创建音乐资源 → 编写事件 → 场景播放 → 订阅回调”，最后介绍音乐游戏、玩家 DIY、JSON 存档和外部音频接入。

## 目录

1. [安装与目录](#1-安装与目录)
2. [先运行已有示例](#2-先运行已有示例)
3. [理解四个核心对象](#3-理解四个核心对象)
4. [从零创建一首歌的谱面](#4-从零创建一首歌的谱面)
5. [编谱窗口逐项操作](#5-编谱窗口逐项操作)
6. [配置场景播放器](#6-配置场景播放器)
7. [完整的事件接入脚本](#7-完整的事件接入脚本)
8. [播放状态时间与分发规则](#8-播放状态时间与分发规则)
9. [接入音乐游戏与延迟校准](#9-接入音乐游戏与延迟校准)
10. [玩家 DIY 与 JSON 存档](#10-玩家-diy-与-json-存档)
11. [从本地路径加载音乐](#11-从本地路径加载音乐)
12. [故障排查与当前边界](#12-故障排查与当前边界)
13. [API 与源码索引](#13-api-与源码索引)

## 1. 安装与目录

### 1.1 在当前项目中使用

当前项目已经安装了 embedded package，直接打开项目即可。**不要再次导入 Dist 中的 unitypackage。**

| 路径 | 用途 |
| --- | --- |
| `Packages/com.fb.metronome/Runtime` | 数据、时钟、事件分发、分析、存档及音频加载 |
| `Packages/com.fb.metronome/Editor` | 编谱窗口、Inspector、编辑器试听 |
| `Packages/com.fb.metronome/Tests` | EditMode / PlayMode 测试 |
| `Packages/com.fb.metronome/Samples~` | 供 Package Manager 导入的示例源码 |
| `Assets/MetronomeDemo/MinimalRhythm.unity` | 当前项目可直接打开的示例场景 |
| `Assets/Samples/FB Metronome/0.1.0/Minimal Rhythm + DIY` | 当前项目已导入的示例脚本 |
| `Assets/Examples/LegacyMusic` | 保留下来的旧音乐资源和旧演示脚本 |
| `Dist` | UPM 压缩包和 unitypackage |
| `Docs/imgs` | 本教程使用的 Unity 截图 |

`Samples~` 不会直接作为项目脚本编译；先通过 Package Manager 导入，或使用当前工程已导入的副本。

### 1.2 在另一个 Unity 项目中安装

选择一种方式即可：

| 方式 | 操作 |
| --- | --- |
| UPM 源码目录 | Package Manager → `+` → **Add package from disk** → 选择 `Packages/com.fb.metronome/package.json` |
| UPM 压缩包 | Package Manager → `+` → **Add package from tarball** → 选择 `Dist/com.fb.metronome-0.1.0.tgz` |
| unitypackage | Assets → Import Package → Custom Package → 选择 `Dist/FB.Metronome-0.1.0.unitypackage` |

unitypackage 的导入位置为 `Assets/FB.Metronome`，带 Runtime、Editor、示例和文档；测试源码位于 UPM 版本中。

两种版本使用相同的脚本 GUID 和程序集名称，不能同时安装。当前工具不要求 UniTask，也不会自动接入 Addressables。

## 2. 先运行已有示例

### 2.1 当前工程

1. 打开 `Assets/MetronomeDemo/MinimalRhythm.unity`。
2. 点击 Unity 顶部 **Play**，进入运行模式。
3. 在 Game 视图中点击示例自己的 **Play / Resume**。
4. 音符向判定线移动时按 **Space**。先点击 Game 视图，使其获得键盘焦点。
5. 观察 Score、Miss 和判定线闪光。

这里有两个“Play”：Unity 的 Play 启动场景；示例界面的 Play 才启动 Conductor 播放音乐。

### 2.2 新安装的项目

UPM：在 Package Manager 的 FB Metronome 页面导入 **Minimal Rhythm + DIY** 示例，然后打开导入目录里的 `MinimalRhythm.unity`。

也可以选择 **Tools → Metronome → Create Sample Scene**，生成 `Assets/MetronomeDemo/MinimalRhythm.unity`。该菜单要求示例脚本已导入；有未保存场景时会先询问保存。

unitypackage：直接打开 `Assets/FB.Metronome/Samples/MinimalRhythm/MinimalRhythm.unity`。

### 2.3 示例里各项操作的含义

| 控件 | 行为 |
| --- | --- |
| Play / Resume | 开始或恢复播放 |
| Pause | 暂停，保留歌曲位置 |
| Stop | 停止并回到起点，清除示例判定状态 |
| 第一条滑条 | Seek；示例同时清理旧音符并重建后续显示 |
| 校准滑条 | 设置额外校准残差，单位毫秒；保存到示例自己的 PlayerPrefs |
| DIY mode | 显示编谱与存档控件；此模式不执行 Space 命中判定 |
| Add snapped note | 在当前位置向音符轨添加吸附后的事件 |
| Remove last note | 删除音符轨按时间排序后的最后一条事件，不是删除最近点击的 marker |
| Save JSON / Load JSON | 保存或恢复示例运行时谱面 |
| 路径输入框 + Load local audio | 用绝对文件路径加载本地音乐 |
| Cancel | 取消当前音频加载 |

示例默认生成一首 24 秒、120 BPM 的音乐，因此不依赖 MusicTest.wav。`notes` Lane 负责音符，`effects` Lane 负责闪光。

存档位置为 `Application.persistentDataPath` 下的 `MetronomeDemo.json`。界面保存成功后会显示路径。退出 Play Mode 后再运行，可用 **Load JSON** 恢复；示例没有实现启动时自动恢复存档。

## 3. 理解四个核心对象

| 对象 | 类型 | 负责什么 | 不负责什么 |
| --- | --- | --- | --- |
| MetroSource | ScriptableObject 资源 | 音频引用、BPM、偏移、拍号、时长元数据 | 不保存 Lane 列表，不保存游戏回调 |
| EventLane | ScriptableObject 资源 | 一条分类轨、其事件列表、细分设置；引用 Source | 不播放声音 |
| MetroEvent | 可序列化数据对象 | 时间、事件 ID、稳定 ID、显示序号、字符串 payload | 不直接保存 C# 委托 |
| MetroConductor | 场景 MonoBehaviour | AudioSource 播放、DSP 时钟、激活 Lane、事件分发 | 不实现具体音符玩法或编辑器 UI |

典型关系：

```text
Tutorial_Source（音乐 + 时间参数）
├─ Tutorial_Notes   → source 指向 Tutorial_Source
└─ Tutorial_Effects → source 指向 Tutorial_Source

场景 MusicPlayer
├─ AudioSource
└─ MetroConductor
   ├─ Source = Tutorial_Source
   ├─ Lanes = [Tutorial_Notes, Tutorial_Effects]
   └─ Audio Source = 本物体的 AudioSource

游戏脚本 → 订阅 Conductor → 执行自己的逻辑
```

**窗口里显示哪些 Lane，与 Conductor 播放哪些 Lane，是两份独立配置。** 窗口里拖入一条 Lane，并不会把它自动加入场景里的 Conductor。

## 4. 从零创建一首歌的谱面

以下采用同一组命名：Source 为 `Tutorial_Source`，两条 Lane 的 ID 分别为 `notes`、`effects`，事件 ID 分别使用 `tap`、`pulse`。

### 4.1 准备 AudioClip

1. 将音乐文件拖进 Unity 的 Project 资源窗口，完成导入。
2. 确认导入后是可引用的 AudioClip。
3. 如果需要在编谱窗口读取波形和估算 BPM，建议先使用 **Decompress On Load**，并让音频数据完成加载。

这里的拖入是 Unity 编辑器的资源导入。游戏内从桌面拖入任意音频文件，目前没有内置的拖放桥接；游戏需要取得文件路径，再调用加载 API。

### 4.2 创建 MetroSource

在 Project 中右键 → **Create → Metronome → Metro Source**，命名为 `Tutorial_Source`。

![MetroSource 的 Unity Inspector](imgs/02-source-inspector.png)

图中音频为截图专用的 120 BPM 演示片段，可替换成自己的音乐。

| Inspector 字段 | 如何填写 |
| --- | --- |
| Clip | 拖入刚导入的 AudioClip |
| Clip Address | 当前为预留字段，填写后不会自动进行 Addressables 加载 |
| Clip Path | 可记录外部文件路径；只填写路径不会自动加载音频 |
| Bpm | 已知 BPM 可直接填写；也可进入窗口后点击 Analyze BPM |
| Beat Offset | 第一条拍网格相对音乐起点的秒数偏移 |
| Duration | 时长元数据；有 Clip 时，播放和窗口优先使用 Clip 实际长度 |
| Beats Per Measure | 每小节拍数，例如 4/4 的分子是 4 |
| Beat Unit | 拍号分母，例如 4/4 的分母是 4 |

当前 Source **没有** Lane 数组。Lane 在各自资源中引用 Source，再由窗口或 Conductor 分别装载。

### 4.3 创建两条 EventLane

创建 **Create → Metronome → Event Lane**，命名为 `Tutorial_Notes`：

- Source：`Tutorial_Source`。
- Lane Id：`notes`。
- Snap Subdivision：`4`。

再创建 `Tutorial_Effects`，Source 相同，Lane Id 填 `effects`。

![EventLane 的 Unity Inspector](imgs/03-lane-inspector.png)

`laneId` 用于分类订阅。同一个 Conductor 中不能装载两条相同 laneId 的 Lane，也不能重复装载同一个 Lane。仅更改资源文件名不会更改 laneId。

事件通常在编谱窗口中编辑。直接改 Inspector 的 events 列表时，也必须保证事件 ID 非空、时间合法、时间不超过歌曲长度。

### 4.4 打开编谱窗口

可用任意一种入口：

- Source Inspector → **Open Metronome Grapher**：进入窗口后拖入需要编辑的 Lane。
- Lane Inspector → **Open Metronome Grapher**：自动带入该 Lane 的 Source 并选择该 Lane；Lane 未指定 Source 时按钮不可用。
- **Tools → Metronome → Timeline**：打开独立窗口；未锁定时可在 ObjectField 选择 Source。若窗口沿用了之前锁定的上下文，请从另一份资源的 Inspector 切换歌曲。

通过资源 Inspector 打开时，Source ObjectField 会锁定。这是为了保持当前上下文；切换歌曲可从另一份 Source/Lane 的 Inspector 再打开。

## 5. 编谱窗口逐项操作

![Metronome 编谱窗口总览](imgs/01-timeline.png)

### 5.1 四个区域

| 区域 | 用途 |
| --- | --- |
| 01 / SOURCE | 当前 Source、已加载 Lane、BPM、Offset、时长 |
| 02 / EVENT DETAILS | 选中事件的 Index、Event ID、Time、Payload；Apply / Delete |
| 03 / LANE EVENTS | 当前 Lane 的事件卡片；与 marker 同步选择 |
| 04 / TIMELINE | 工具栏、波形包络、网格、marker、播放头和 Position |

当前蓝色图形是**音频振幅包络**，便于看起音与强弱；不是频率随时间变化的 FFT 热力图。为了使用当前编谱功能，不需要先接入 GetClipPcmFFT。

### 5.2 装载、选择和移除 Lane

1. 将 `Tutorial_Notes` 拖入左侧空的 ObjectField。
2. 校验通过后，这一行引用会变灰锁定，并出现 Remove 按钮。
3. 窗口在末尾保留一个空行，供继续拖入 `Tutorial_Effects`。
4. 点击某一行，事件卡片和谱面 marker 切换到该 Lane。

拖入失败时检查：Lane 的 Source 是否正是当前 Source，以及是否已经加载同一个 Lane。

**Remove 仅从本窗口的显示列表移除 Lane**，不会删除资源文件、清空事件，也不会修改场景 Conductor 的 Lanes。

### 5.3 BPM、拍号、Offset 与吸附

以 `BPM = 120` 为例，一拍为 `60 / 120 = 0.5` 秒：

| 每拍细分 | 网格间隔 | 用途示例 |
| --- | --- | --- |
| 1 | 0.5 秒 | 一拍一个点 |
| 2 | 0.25 秒 | 半拍 |
| 3 | 约 0.166667 秒 | 一拍三等分／三连音 |
| 4 | 0.125 秒 | 四等分 |

- **吸附开关**：关闭后可自由放置；打开后，新增、拖动、修改事件时间会按当前细分吸附。
- **拍号**：窗口提供 2/2、3/4、4/4、6/8。分子控制每小节多少拍，影响小节线。
- **Beat Offset**：移动整套拍网格，不是给事件或声音统一增加延迟。
- **Analyze BPM**：估算 BPM，可手动修正。它不是可靠的自动谱面生成器；静音或分析失败时保留原 BPM。

本版的 BPM 按“拍号分母对应的音符”为一拍计算。例如相同 BPM 下，改成 2/2 不会自动把每拍时长翻倍；6/8 按六个八分音符拍处理，不自动转换成两个附点四分音符拍。

**修改 BPM、Offset、拍号或细分，不会自动移动已有事件。** 已有事件保存的是秒数。需要调整时，逐个移动或修改 Time。

### 5.4 添加第一条事件

1. 选择 `notes` Lane。
2. 在波形空白位置点击，或在 **Position · s** 输入 `1` 并提交。
3. 点击 **+ Add event**。
4. Event ID 默认取 laneId，因此此时默认值是 `notes`。
5. 将 Event ID 改成 `tap`，Payload 可填 `left`，点击 **Apply changes**。

这一步的 Event ID 修改非常重要：游戏订阅 `tap`，但事件仍叫 `notes` 时，回调不会匹配。

Position 是窗口试听/编辑游标；事件的 Time 是事件发生位置。修改 Position 不会自动修改已选事件的 Time。

### 5.5 选中与修改事件

点击 marker 或事件卡片都会选中事件；marker 与卡片的高亮同步，详情区显示其内容。

| 字段 | 含义与编辑规则 |
| --- | --- |
| Index | 当前 Lane 排序后的显示序号，从 0 开始；只读，增删或排序后可能改变 |
| Event ID | 订阅匹配的字符串，例如 `tap`；不能为空 |
| Time · s | 事件的谱面秒数；有效输入经过边界限制，开启吸附时会吸附 |
| Payload | 自定义字符串，例如 `left`、`heavy`；工具不解释其含义 |
| stableId | 底层持久身份；不在当前详情面板中编辑，用于运行时关联和 JSON 保存 |

输入详情后，点击 **Apply changes** 才提交。只修改 Event ID 或 Payload 时，不会重新吸附原有的自由时间。

无关资源刷新会保留当前未 Apply 的草稿；切换事件、切换歌曲或 Undo 等操作不等于提交草稿。离开当前事件前先 Apply。

### 5.6 拖动、删除、复制粘贴与撤销

- 拖动顶部菱形 marker 修改时间；遵循吸附和歌曲边界，一次拖动形成一次 Undo。
- 点击 Delete 删除选中事件；非文本输入焦点下，也可按 Delete / Backspace。
- Windows/Linux 使用 Ctrl+C / Ctrl+V；macOS 使用 ⌘C / ⌘V。
- 先复制选中事件，再移动 Position，再粘贴：复制 Event ID 和 Payload，在当前 Position 创建新事件，获得新 stableId。
- 复制缓冲仅供当前窗口操作，不是系统文本剪贴板导出格式。
- 使用 Unity 的 Edit → Undo / Redo 撤销与重做。

若光标位于 TextField 内，删除和复制粘贴会优先编辑文本，不会操作谱面事件。

同一时间可放多个事件。重叠 marker 可通过重复点击轮选。当前不支持多选框选和批量移动。

### 5.7 缩放与试听

- 使用 **缩放** 调整横向时间比例；用底部横向滚动条查看后面的歌曲。
- 时间刻度、marker 命中和播放头共用时间/像素换算。
- **Play / Resume** 从当前 Position 试听；**Pause** 保留位置；**Stop** 停止并把 Position 设为 0。
- 到片尾后再次试听会从头开始。
- 编辑器试听只用于编谱，不触发 Conductor 订阅回调，也不会自动运行场景玩法。
- 进入 Unity Play Mode 时窗口停止试听；运行时音频由场景播放器负责。

## 6. 配置场景播放器

### 6.1 手动配置

1. 在场景中新建空物体 `MusicPlayer`。
2. 添加 **Audio Source**。
3. 添加 **Metro Conductor**。
4. 给 Conductor 的 **Audio Source** 拖入同物体的 AudioSource。
5. **Source** 填 `Tutorial_Source`。
6. **Lanes** 数组加入 `Tutorial_Notes` 和 `Tutorial_Effects`。
7. 确认场景有可用的 AudioListener，例如主相机上的 AudioListener。

![Conductor 的实际 Inspector 内容](imgs/04-conductor-inspector.png)

此图在 Unity 截图辅助窗口中显示实际组件 Inspector，展开 Lanes 方便对照；字段与场景组件一致。

AudioSource 的 Clip 会在 Conductor 播放时由 Source.clip 填入；不要把“AudioSource 此刻没有 Clip”误认为 Source 已丢失。

本版由 Conductor 控制播放，播放时会设置 `playOnAwake = false`、`pitch = 1`、`loop = false`。不要同时让其他脚本直接调用该 AudioSource 的 Play/Stop/改音高。

**仅挂组件并填好资源不会自动播放。** 需要脚本调用 `conductor.Play()`，或把公开控制方法接到游戏自己的按钮。

### 6.2 Inspector 中的运行参数

| 字段 | 单位 | 当前作用 |
| --- | --- | --- |
| Ahead | 秒 | DSP 预约播放的准备时间，默认 0.2；不是音符预生成时长，也不是校准值 |
| Latency Tolerance | 采样 | 保留的旧参数；当前 ClockCheck 只报告偏差，不使用它进行自动回拉 |
| Clock Check Interval | 秒 | 对表诊断间隔；更新时最小取 0.05 秒 |
| Calibration Ms | 毫秒 | 游戏提供的额外校准残差 |

`LookAheadSeconds` 是公开 C# 属性，默认 2 秒，不会作为普通序列化字段显示在 Inspector；通过代码配置。

## 7. 完整的事件接入脚本

新建 `TutorialMusicController.cs`，放在自己的游戏代码目录。下面的脚本拥有播放器的启停生命周期；关闭该脚本会停止音乐并退订。

```csharp
using FB.Metronome.Conductor;
using FB.Metronome.Data;
using UnityEngine;

public sealed class TutorialMusicController : MonoBehaviour
{
    [SerializeField] private MetroConductor conductor;
    [SerializeField] private AudioSource output;
    [SerializeField] private MetroSource song;
    [SerializeField] private EventLane notes;
    [SerializeField] private EventLane effects;

    private void Awake()
    {
        // 两条 Lane 的 source 都必须指向 song；laneId 分别为 notes / effects。
        conductor.Configure(output, song, new[] { notes, effects });
        conductor.LookAheadSeconds = 2f;
    }

    private void OnEnable()
    {
        conductor.Subscribe("notes", "tap", OnTap);
        conductor.SubscribeLane("effects", OnEffect);
        conductor.EventApproaching += OnApproaching;
    }

    private void Start() => conductor.Play();

    private void OnDisable()
    {
        if (!conductor) return;
        conductor.Unsubscribe("notes", "tap", OnTap);
        conductor.UnsubscribeLane("effects", OnEffect);
        conductor.EventApproaching -= OnApproaching;
        conductor.Stop();
    }

    private void OnTap(EventLane lane, MetroEvent e)
    {
        Debug.Log($"到点：{lane.laneId}/{e.eventId}, time={e.time:F3}, payload={e.payload}");
    }

    private void OnEffect(EventLane lane, MetroEvent e)
    {
        if (e.eventId == "pulse")
            Debug.Log("播放一次闪光特效");
    }

    private void OnApproaching(EventLane lane, MetroEvent e)
    {
        if (lane.laneId != "notes") return;
        Debug.Log($"提前创建音符：{e.stableId}, target={e.time:F3}");
        // 在这里调用游戏自己的对象池，不要在这里判定玩家已命中。
    }

    // 可接到游戏 UI 按钮。
    public void PlayMusic() => conductor.Play();
    public void PauseMusic() => conductor.Pause();
    public void StopMusic() => conductor.Stop();
    public void SeekTo(float seconds) => conductor.Seek(seconds);
}
```

把脚本挂到场景物体，为六个序列化字段逐一赋值。事件回调名称不需要写进 Lane 资源；运行时订阅负责建立数据和方法之间的关系。

若自己的游戏代码使用 asmdef，添加对 **MetronomeRuntime** 的程序集引用。`FB.Metronome.Conductor` 是命名空间，不是 asmdef 名称。

### 7.1 三类订阅与对称退订

```csharp
// 所有激活 Lane 上 eventId 为 tap 的事件。
conductor.Subscribe("tap", OnTap);
conductor.Unsubscribe("tap", OnTap);

// 只监听 notes Lane 上的 tap。
conductor.Subscribe("notes", "tap", OnTap);
conductor.Unsubscribe("notes", "tap", OnTap);

// effects Lane 上的所有事件。
conductor.SubscribeLane("effects", OnEffect);
conductor.UnsubscribeLane("effects", OnEffect);
```

“激活”指 Conductor 当前配置的 Lanes，不是编谱窗口当前选中的 Lane。本版没有额外的每轨启用布尔开关；更换激活集合可重新 Configure，但 Configure 会停止当前音乐并归零。

handler 是公开委托 `MetroConductor.MetroEventHandler`，签名为：

```csharp
void Handler(EventLane lane, MetroEvent e)
```

同一方法同时登记在多种匹配规则下时，会按登记位置分别调用；重复 Subscribe 也不会自动去重。一个事件匹配三种表时，依次调用“全局 eventId → 整条 Lane → Lane + eventId”的订阅者。

退订应使用原方法引用。使用 lambda 时先保存委托变量；重新写一个看起来相同的 lambda，通常不是同一个委托。

### 7.2 Payload 和 stableId 的使用

Payload 当前是字符串，没有 Template、参数面板或自动类型转换。例如：

```csharp
if (e.payload == "left")
{
    // 交给左轨的玩法逻辑。
}
```

`eventId` 表达“事件类型/路由名称”，多个音符可以都叫 `tap`。`stableId` 才用于关联“具体是哪一个音符”。`index` 会随排序改变，不适合当存档主键。

到点回调中的 MetroEvent 来自播放快照的副本，不是 Lane 中原对象的引用。不能直接把回调参数传给原 Lane 的 RemoveEvent 并期待删除成功；应按 stableId 找到 Lane 中对应对象后编辑。

## 8. 播放状态、时间与分发规则

### 8.1 三种时间不要混用

| 属性 | 单位 | 含义 |
| --- | --- | --- |
| `SongTime` | 秒，double | 当前歌曲的谱面位置；暂停时冻结，没有自动扣减校准 |
| `SongTimeSamples` | 采样帧，long | 按当前 AudioSource.clip 采样率换算的歌曲位置；未装入 clip 时可能为 0 |
| `DspTime` | 秒，double | Unity 音频系统的全局时钟，不是歌曲内时间 |
| `ClockDriftSamples` | 采样帧，long | 最近一次对表记录的实际 timeSamples 与推算值之差 |

例如 44.1 kHz 音频的歌曲第 2 秒约对应 88,200 个采样帧。双声道不把 SongTimeSamples 再乘 2；声道数是 PCM 存储布局的一部分。

### 8.2 播放状态

| State | `IsPlaying` | 含义 |
| --- | --- | --- |
| Stopped | false | 停止；Stop 后位置为 0，也可先 Seek 到其他位置 |
| Scheduled | true | 已预约，等待 DSP 开声点 |
| Playing | true | 到达预约点后正常播放 |
| Paused | false | 暂停，保留歌曲位置 |
| Ended | false | 自然到达片尾，位置保持为歌曲长度 |

`IsPlaying == true` 包含预约等待期，不代表已经听到声音。要区分是否正在等待，查看 State。

- Play：重复调用不会叠加播放；Paused 时恢复；Ended 时直接 Play 会从头重新播放。
- Seek：输入有限秒数并钳制到歌曲范围；暂停时 Seek 后仍暂停，播放中 Seek 会重新预约。
- Ended 后先 Seek，再 Play：从 Seek 后的位置开始。
- Stop：立即停止，清零歌曲位置和分发游标。
- Disable / Destroy Conductor：也会停止并清零，不是暂停。
- Configure：先校验新配置，成功后停止旧播放、更换资源并建立快照；不会自动 Play。

### 8.3 零秒、Seek 和时间回退

```text
首次从头播放：零秒事件允许触发一次
正常前进：扫描尚未消费且 time ≤ 当前时间的事件
短暂的时钟回退：不会把已消费的事件再发一次
Seek(t)：跳过 time ≤ t 的事件，不补发跨越部分
向后 Seek：允许重新播放目标点之后的事件
到片尾：先处理片尾事件，再进入 Ended
```

例如在 1 秒有一个事件，`Seek(1)` 后播放不会触发这条事件；`Seek(0.9f)` 后继续播放越过 1 秒，则可以再次触发。

如果希望重放零秒事件，用 **Stop → Play**。不要把 **Seek(0)** 当作完全等价的重置操作；Seek 的目标点规则是“已经越过”。

这些规则描述已装载的播放快照。建议通过 Configure 初始化后再 Seek，避免混淆“首次建立快照”与“移动已有游标”。

### 8.4 快照刷新与事件顺序

播放使用复制、排序后的快照，避免外部列表改动破坏正在扫描的状态。

- 编辑原始 Lane 后，调用 `conductor.RefreshEvents()` 才更新快照。
- 播放中、暂停中或停止在非零位置刷新时，会跳过当前时间及以前的事件。
- **Stopped 且位置为 0** 时刷新，相当于建立新的从头播放快照，保留零秒事件。
- RefreshEvents 也刷新 LookAhead 游标，可能重新预告当前时间以后的音符；游戏显示层应按 stableId 去重或主动重建。
- 全局先按 time 排序；同刻事件按 Configure 传入的 Lane 顺序，再按 Lane 当时的事件列表顺序处理。
- 某个用户回调抛异常会被记录，其他订阅者继续处理；回调中 Pause/Stop/Seek 会中断后续旧扫描。同一事件已经取出的订阅者仍会继续得到通知。

Configure 不会清空订阅表。换歌、换玩法时，要由游戏主动退订不再需要的方法。

## 9. 接入音乐游戏与延迟校准

### 9.1 分开处理“提前显示”和“到点事件”

音符不能等播放到事件时间才创建，否则玩家没有预判时间。

```csharp
conductor.LookAheadSeconds = 2f;
conductor.EventApproaching += SpawnNote;       // 提前通知
conductor.Subscribe("notes", "tap", OnDue);  // 到点通知
```

`LookAheadSeconds` 的单位是**谱面秒**。本版固定 pitch=1，不涉及变速换算。开始播放后会一次预告窗口内的事件，因此 SpawnNote 应能处理同一帧多条通知。

到点回调可以用于效果或时序提示；命中/漏击判定应根据玩家输入时刻和目标时间计算，不应直接把“收到 tap 回调”当作玩家命中。

### 9.2 使用绝对歌曲时间更新音符位置

下面是计算原则，不绑定某一种 UI 或世界坐标：

```csharp
double clock = conductor.GetLatency().ToAudibleSongTime(conductor.SongTime);
double remaining = noteEvent.time - clock;
float progress = (float)(remaining / conductor.LookAheadSeconds);
// 按 progress 将音符放在判定线和生成点之间。
```

项目若将 LookAheadSeconds 设为 0，位置公式需要自己的保护或其他运动区间；默认示例采用 2 秒。

相较于每帧累加位置，这种做法能让暂停、帧率波动和 Seek 后的画面重新对齐时钟。可使用对象池回收音符，避免每次生成/销毁都产生额外开销。

### 9.3 输入判定的最小例子

```csharp
double inputSongTime = conductor.GetLatency().ToAudibleSongTime(conductor.SongTime);
double errorSeconds = inputSongTime - noteEvent.time;
bool hit = System.Math.Abs(errorSeconds) <= 0.150;
```

这表示 ±150 毫秒窗口。正误差表示输入晚于目标，负误差表示提前。选择哪一个候选音符、是否允许多键、长按如何判定，都由游戏实现。

Seek 时不仅要移动 Conductor，还要清理已显示音符、判定记录及过期特效，再按新位置重新建立画面。示例的 `Seek` 方法展示了这种配套处理。

### 9.4 延迟数值的符号和组合

```text
总偏移 TotalMs = 缓冲估算 OutputMs + 额外残差 CalibrationMs
用于示例听感判定的时间 = SongTime - TotalMs / 1000
```

例如 OutputMs 为 40 ms，用户额外残差为 20 ms：总偏移为 60 ms，判定时从 SongTime 减去 0.060 秒。

如果测量工具直接给出的是 **60 ms 总偏移**，不要再把 60 原样填入 calibrationMs，否则会重复计算缓冲部分：

```csharp
using FB.Metronome.Playback;

var current = conductor.GetLatency();
var calibrated = AudioLatency.FromMeasuredTotal(current.OutputMs, 60);
conductor.calibrationMs = calibrated.CalibrationMs; // 本例为 20 ms
```

`OutputMs` 来自 DSP 缓冲大小估算，不代表耳机、蓝牙链路、显示设备或输入设备的真实总延迟。`ClockDriftSamples == 0` 也不意味着端到端零延迟。

推荐由游戏负责校准界面、反复测量、异常样本处理和设置保存；Metronome 提供数值接口与换算。音频输出补偿与输入补偿如需分别建模，应在游戏层明确拆分，避免在多个位置重复减同一偏移。

本版事件回调位于主线程 Update，不承诺采样级到点执行。需要音频采样级调度时，应基于 DSP 预约安排声音，而不是依赖某一帧回调的执行时刻。

## 10. 玩家 DIY 与 JSON 存档

### 10.1 为什么先建立运行时副本

玩家编辑不应直接改开发者提供的 ScriptableObject 资产。

```text
开发者 Source / Lane 模板
          ↓ ChartSession.Clone
运行时 Source / Lane / Event 副本
          ↓ Add / Remove / 改时间
          ↓ Conductor.RefreshEvents
          ↓ ChartSession.ToJson
游戏存档文件
```

ChartSession 拥有其创建的 Source 和 Lane，对应 AudioClip 仍由调用方或加载器管理。**只要 Conductor 还在使用 session，就不能提前 Dispose。** 不要在一个短方法里 `using var session`，调用 Play 后就让 session 在方法结束时被释放。

### 10.2 一个可直接接 UI 的运行时谱面控制器

下面是独立示例，和第 7 节的播放器脚本二选一使用，避免两个脚本同时配置同一个 Conductor。它负责管理整个运行时 session 的寿命。

```csharp
using System;
using System.IO;
using FB.Metronome.Conductor;
using FB.Metronome.Data;
using FB.Metronome.Serialization;
using UnityEngine;

public sealed class PlayerChartController : MonoBehaviour
{
    [SerializeField] private MetroConductor conductor;
    [SerializeField] private AudioSource output;
    [SerializeField] private MetroSource templateSource;
    [SerializeField] private EventLane[] templateLanes;

    private ChartSession session;
    private string SavePath => Path.Combine(Application.persistentDataPath, "MyChart.json");

    private void Awake()
    {
        session = ChartSession.Clone(templateSource, templateLanes);
        conductor.Configure(output, session.Source, session.Lanes);
    }

    public void PlayMusic() => conductor.Play();
    public void PauseMusic() => conductor.Pause();

    public void AddTapAtCurrentPosition()
    {
        EventLane lane = session.Lanes.Find(x => x.laneId == "notes");
        if (lane == null) throw new InvalidOperationException("缺少 notes Lane");
        lane.AddEvent((float)conductor.SongTime, "tap", snap: true, payload: "left");
        conductor.RefreshEvents();
        // 同时通知自己的 DIY UI 刷新；播放中当前位置及以前不会补发。
    }

    public void SaveChart()
    {
        string json = ChartSession.ToJson(session.Source, session.Lanes);
        File.WriteAllText(SavePath, json);
        Debug.Log($"已保存：{SavePath}");
    }

    public void LoadChart()
    {
        // 示例假设仍然是模板那首歌；外部音乐需先解析存档的音频标识并加载。
        string json = File.ReadAllText(SavePath);
        ChartSession replacement = ChartSession.FromJson(json, templateSource.clip);
        try
        {
            conductor.Configure(output, replacement.Source, replacement.Lanes);
        }
        catch
        {
            replacement.Dispose();
            throw;
        }
        session.Dispose();
        session = replacement;
        // Configure 后是停止状态，由 UI 再调用 PlayMusic。
    }

    private void OnDisable()
    {
        if (conductor) conductor.Stop();
    }

    private void OnDestroy()
    {
        if (conductor) conductor.Stop();
        session?.Dispose();
    }
}
```

示例突出核心流程。产品 UI 应捕获文件不存在、读写权限、损坏 JSON、版本不支持和数据校验异常，向用户显示可恢复的错误；不要把存档成功提示放在实际写入之前。

### 10.3 按 stableId 修改或删除事件

以下代码假设 `lane` 是 session 中的 Lane：

```csharp
MetroEvent item = lane.events.Find(x => x.stableId == targetStableId);
if (item != null)
{
    item.time = MetroTime.EventTime(
        requestedSeconds,
        session.Source.clip ? session.Source.clip.length : session.Source.duration,
        session.Source,
        lane.snapSubdivision,
        snap: true);
    lane.Renumber();
    conductor.RefreshEvents();
}
```

删除时使用找到的原对象：

```csharp
MetroEvent item = lane.events.Find(x => x.stableId == targetStableId);
if (item != null && lane.RemoveEvent(item))
    conductor.RefreshEvents();
```

一次批量编辑完成后再刷新快照，不要每帧调用 RefreshEvents。Renumber 会整理顺序，并可能替换 events 列表；不要长期缓存旧列表来当作最新数据。

### 10.4 存档包含什么

当前 DTO 的顶层结构：

```json
{
  "version": 1,
  "audioPath": "",
  "bpm": 120.0,
  "beatOffset": 0.0,
  "duration": 16.0,
  "beatsPerMeasure": 4,
  "beatUnit": 4,
  "lanes": [
    {
      "laneId": "notes",
      "subdivision": 4,
      "events": [
        {
          "stableId": "bb5130c90493445ea27880914c40a372",
          "index": 0,
          "time": 1.0,
          "eventId": "tap",
          "payload": "left"
        }
      ]
    }
  ]
}
```

- 不包含音频二进制、AudioClip 对象、场景对象和委托。
- `audioPath` 只是路径元数据；FromJson 不会自动访问该文件。
- 版本目前为 1；不支持的版本会被拒绝，没有自动跨版本迁移器。
- 恢复时检查事件时间、空 ID、重复 Lane ID、重复稳定事件 ID 等；旧数据缺少稳定 ID 时会生成 ID。
- 传入 Clip 时，以实际 Clip 长度校验事件；事件超出长度会失败，不会静默丢弃。

跨设备分享时，本机绝对路径可能失效。游戏应自行实现音乐文件选择、复制到可管理目录，或建立稳定的歌曲 ID 映射。仅凭 BPM、时长或文件名不能保证找到了同一首音乐。

## 11. 从本地路径加载音乐

### 11.1 支持范围与所有权

`LocalAudioLoader` 当前支持已有 AudioClip，以及绝对路径指向的本地 `.wav`、`.ogg`、`.mp3`；解码能力仍取决于目标平台。

它不提供系统文件选择器、桌面拖放、网络 URL 下载、Addressables 或压缩包提取。游戏 UI 负责取得路径，加载器负责把文件交给 Unity 解码。

| 对象 | 谁释放 |
| --- | --- |
| `new LocalAudioLoader(existingClip)` 包装的 Clip | 仍由原持有者管理，loader.Dispose 不销毁它 |
| loader 从文件加载得到的 Clip | 由该 loader 管理，Dispose 时销毁 |
| ChartSession 的 Source / Lane | session.Dispose 释放 |
| ChartSession 引用的 Clip | 不由 session.Dispose 释放 |

使用 Unity API 的加载和释放应在 Unity 主线程进行。

### 11.2 协程加载的核心流程

下面是控制器内的方法片段；假设已有 `session`、`conductor`、`output`，并由控制器字段保存加载器，不让它在开始播放后立即离开作用域。

```csharp
// 添加 using System.Collections;
// 添加 using System.Threading;
// 添加 using FB.Metronome.Loading;

private LocalAudioLoader currentAudio;
private LocalAudioLoader pendingAudio;
private CancellationTokenSource loadCancellation;

private IEnumerator LoadLocalSong(string absolutePath)
{
    // 这个简化示例一次只允许一项加载。
    if (pendingAudio != null) yield break;

    var operation = new LocalAudioLoader();
    var cancellation = new CancellationTokenSource();
    pendingAudio = operation;
    loadCancellation = cancellation;

    yield return operation.Load(absolutePath, cancellation.Token);
    pendingAudio = null;
    loadCancellation = null;
    cancellation.Dispose();

    if (operation.State != AudioLoadState.Succeeded)
    {
        Debug.LogWarning(operation.Error ?? operation.State.ToString());
        operation.Dispose();
        yield break;
    }

    // 本例选择拒绝过短的新音乐，不擅自删除玩家事件。
    bool fits = true;
    foreach (var lane in session.Lanes)
        foreach (var e in lane.events)
            if (e.time > operation.Clip.length) fits = false;

    if (!fits)
    {
        Debug.LogWarning("新音乐太短，存在超出片尾的事件。请先处理谱面。");
        operation.Dispose();
        yield break;
    }

    // 先准备替代 session；校验失败时仍保留旧谱面和旧音频。
    ChartSession replacement = null;
    try
    {
        replacement = ChartSession.Clone(session.Source, session.Lanes);
        replacement.Source.clip = operation.Clip;
        replacement.Source.duration = operation.Clip.length;
        replacement.Source.clipPath = absolutePath;
        conductor.Configure(output, replacement.Source, replacement.Lanes);
    }
    catch (System.Exception ex)
    {
        replacement?.Dispose();
        replacement = null;
        operation.Dispose();
        Debug.LogException(ex);
    }
    if (replacement == null) yield break;

    // 新资源接管后才释放旧 session 与旧加载器的音频。
    session.Dispose();
    session = replacement;
    currentAudio?.Dispose();
    currentAudio = operation;
    conductor.Play();
}

public void CancelAudioLoading() => loadCancellation?.Cancel();
```

从按钮调用 `StartCoroutine(LoadLocalSong(path))`。成功后保持 `currentAudio` 存活；退出播放器时，先 Stop，再释放加载器和 session。

控制器销毁时也要处理未完成请求：先取消，释放 `pendingAudio`，停止本组件协程，再 Dispose CancellationTokenSource。游戏对异常输入、切歌失败的回滚和 UI 加载状态还需要自己的处理；以上片段不等同于完整文件浏览器。

内置示例也采用先验证后切换的策略：更短音乐若无法容纳全部事件，会拒绝切换并保留当前音乐和谱面。Load JSON 会先读取 audioPath 并加载本地音乐，再建立候选 Session；无路径时使用本次启动时的默认音乐。示例要求 notes 和 effects 两条 Lane 存在，但不依赖其列表顺序。

### 11.3 状态与取消

加载器状态为 `Idle → Loading → Succeeded / Canceled / Failed`。检查 State 再使用 Clip；失败信息从 Error 读取。

- 每个 loader 只发起一次 Load；失败或取消后重试，需要新建 loader。
- CancellationToken 取消会在协程推进时被检查，不应假设点击按钮的同一行代码之后状态已经改变。
- Dispose 可取消进行中的请求并释放其拥有的音频。
- 不要在工作线程直接创建 AudioClip 或 Configure Conductor。

加载状态和 Conductor 播放状态是独立的。可以一边保留旧音乐播放，一边加载新音乐，成功后再 Configure 切换。

## 12. 故障排查与当前边界

| 现象 | 检查顺序 |
| --- | --- |
| Lane 打开按钮不可用 | 先给 Lane 指定 Source |
| Lane 拖不进窗口 | Source 是否同一资源；该 Lane 是否已经装载 |
| Add event 灰色 | 是否选中了有效 Lane；歌曲时长是否大于 0 |
| 订阅回调不触发 | Conductor 是否在播放；Lane 是否在其 Lanes 中；laneId/eventId 是否精确匹配；默认新事件 ID 是否仍是 laneId；是否 Seek 跳过了目标 |
| 一个回调执行多次 | 是否重复 Subscribe；是否同时登记了全局和 Lane 规则；是否有多条同刻事件；是否向后 Seek 后再次播放 |
| 窗口试听有声音，但游戏事件没触发 | 编辑器试听不驱动 Conductor；需要在场景中调用 Play |
| Conductor 已配置但没有声音 | 是否调用 Play；Clip 是否存在；预约等待是否结束；AudioSource 音量/静音、AudioListener、系统输出是否正常 |
| 播放突然停止/暂停 | 是否有其他脚本修改 Clip、pitch、loop 或直接停止 AudioSource；组件是否被禁用 |
| 波形为空或 BPM 分析失败 | Clip PCM 是否加载完成；导入设置是否允许读取；是否为静音/短片段；查看窗口状态提示 |
| 修改 BPM 后音符没移动 | 这是预期行为：事件以秒存储，修改的是网格 |
| Time/Seek 输入后没生效 | 使用有限数值，推荐小数点格式；提交文本输入；事件详情需要 Apply |
| 修改 Lane 后播放仍用旧事件 | 调用 RefreshEvents 或重新 Configure；重新 Configure 会停止并清零 |
| 修改原事件失败或 RemoveEvent 返回 false | 回调中的事件是副本；按 stableId 找回 Lane.events 中的对象 |
| 保存后重新启动没有自动恢复 | 示例需要手动 Load JSON；自动恢复属于游戏流程 |
| 读入 JSON 后无音乐 | 核心 FromJson 不自动加载音频；内置示例 Load JSON 会加载 audioPath，文件失效则保留原谱面并显示错误 |
| 本地加载失败 | 是否绝对路径、文件存在、扩展名受支持、目标平台可解码；查看 Error |
| 找不到命名空间/程序集 | 是否只安装了一种版本；自定义 asmdef 是否引用 MetronomeRuntime；等待 Unity 编译结束 |
| 按 Space 没反应 | Game 视图是否有焦点；DIY mode 是否关闭；是否处于判定窗口 |
| 试听跳到别的位置或中断 | Inspector 等窗口可能抢占全局试听通道；避免同时试听多首歌 |

### 12.1 当前尚未提供的能力

- 自动谱面生成、自动识别变拍号、同一首歌的变 BPM/变速地图。
- 可变 pitch、自动音乐循环。
- 多选事件、框选、批量移动。
- Template 参数面板、可视化函数绑定列表、自动把委托序列化进存档。
- 完整游戏内编谱器、系统文件选择器、通用桌面音频拖放组件。
- 自动硬件延迟测量、跨设备校准方案、所有音频格式与平台的解码保证。

当前窗口的 marker 用来编辑事件数据，不是运行时音符 GameObject。游戏内 DIY UI 应调用 Runtime API，不应依赖或复用 EditorWindow。

Unity 2022 的 AudioUtil 没有公开当前试听 clip 身份；本版通过明显的进度跳变检测抢占，无法可靠识别“另一首歌恰好处于相近进度”的情况。这不影响 Runtime Conductor 的独立 AudioSource。

## 13. API 与源码索引

源码相对本项目根目录的位置如下。使用 unitypackage 时，将前缀 `Packages/com.fb.metronome` 换成 `Assets/FB.Metronome`。

| 任务 | API / 文件 |
| --- | --- |
| 音乐与网格参数 | `Runtime/Data/MetroSource.cs` |
| 添加/删除/整理事件 | `EventLane.AddEvent / RemoveEvent / Renumber` |
| 合法性检查 | `MetroValidation.Validate(source, lanes)` |
| 时间解析、边界、吸附 | `MetroTime.TrySeconds / Clamp / EventTime` |
| 配置播放资源 | `MetroConductor.Configure(output, source, lanes)` |
| 刷新播放快照 | `MetroConductor.RefreshEvents()` |
| 播放控制 | `Play / Pause / Stop / Seek` |
| 订阅 | `Subscribe / Unsubscribe / SubscribeLane / UnsubscribeLane` |
| 提前通知 | `EventApproaching`、`LookAheadSeconds` |
| 时钟与诊断 | `SongTime / SongTimeSamples / DspTime / ClockDriftSamples` |
| 延迟换算 | `GetLatency()`、`AudioLatency.FromMeasuredTotal / ToAudibleSongTime` |
| 运行时副本与存档 | `ChartSession.Clone / ToJson / FromJson / Dispose` |
| 本地加载 | `LocalAudioLoader.Load / State / Error / Clip / Dispose` |
| 编谱窗口 | `Editor/UI/MetronomeGrapherWindow/Scripts/MetronomeGrapherWindow.cs` 及 `.Events.cs` |
| 游戏/DIY 示例 | `Samples~/MinimalRhythm/MinimalRhythmGame.cs` |

接口所属命名空间：`FB.Metronome.Data`、`.Conductor`、`.Playback`、`.Serialization`、`.Loading`。Runtime 程序集名称仍为 `MetronomeRuntime`。

测试结果和未覆盖场景见 [Verification.md](Verification.md)；开发清单见 [DevelopmentPlan.md](DevelopmentPlan.md)；截图来源见 [imgs/README.md](imgs/README.md)。

本轮完整性修复与尚待完善事项见 [RemainingWorkPlan.md](RemainingWorkPlan.md)。创建示例场景会使用未占用的新路径，不覆盖已有场景。复制为新事件请用 `CopyAsNew()`；`Copy()` 保留 stableId，仅用于同一事件的快照。


### P0 收尾补充：安全存档与恢复音乐

内置示例现在通过 DemoChartStore 保存：先写同目录临时文件并校验，再替换主档，保留 `.bak`；主档损坏时 Load JSON 尝试备份。核心 ChartSession 仍只负责数据，不自动访问文件。

存档额外携带 audioId/audioHash。恢复时校验歌曲内容摘要和时长；移动文件后可在路径栏填新路径，点击 **Relocate saved music to path**，内容不一致会拒绝。旧存档没有身份时，必须点击 **Confirm music for legacy chart** 显式确认选择的音乐，再保存；空路径表示使用本次启动的默认音乐。Load local audio 表示主动更换音乐，不等同于定位旧音乐。自定义默认 Clip 必须可读取 PCM 以建立身份。

音乐播放结束后，示例仍保留补偿后的 150ms 迟判窗口；尾段 Pause/Resume 只控制结算时间。Stop、Seek、禁用组件会重置结算；重新启用不会自动播放。详细实现和验证边界见 [P0 收尾方案](RemainingWorkPlan.md)。
