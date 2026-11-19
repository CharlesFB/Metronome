# 可变 Pitch 调整方案（脚本级设计）

日期：2026-11-19。状态：设计方案，尚未实现。基于当前本地源码；本次只增加文档，不修改播放行为。

目标：让 Conductor 支持播放前设置速度，以及播放中离散改变速度，同时保持音频、谱面时钟、事件游标和玩法判定一致。这里的 pitch 指 AudioSource 的变速变调倍率；不包含保持音高的时间伸缩、倒放、连续自动化曲线或硬件级采样精确调速。

## 1. 当前实现与范围

目前 MetroConductor.Play 固定 audioSource.pitch=1，Update 发现 pitch!=1 就停止；SongTime 按 DSP 秒直接累加。暂停、Seek 和片尾逻辑以原曲秒为单位。EventDispatcher 保存排序快照和独立游标，不需要重新编排谱面。

第一版建议支持 0.25～2.0，默认 1。该范围是本工具首版产品约束，不是 Unity 的最大能力声明。禁止 0、负数、NaN、Infinity；暂停继续使用 Pause。只允许通过 Conductor.SetPitch 修改速度，其他脚本直接改 AudioSource.pitch 仍视为播放器被外部接管。

保留以下语义：

- MetroEvent.time、Source.duration、beatOffset、BPM、事件 index/stableId 都是原谱面数据，变速不改写资源或 JSON。
- Seek 的入参始终是原曲秒，不能先除以 pitch。
- DspTime、ahead、clockCheckInterval、输出缓冲估计和用户校准仍是现实时间。
- SongTime 是当前遍历的原曲秒，SongTimeSamples 是原 Clip 的采样帧位置。
- 同一播放遍历中改速不重置事件游标；Seek/Stop 的跳转与重播语义保持现状。
- 初版仍不支持 AudioSource.loop。音频设备暂停/切换不在本次新增能力内。

## 2. 脚本变更总表

以下路径相对项目根目录。实现时以方法名定位，避免文档行号随代码变动失效。

| 脚本 | 具体增改 |
| --- | --- |
| `Packages/com.fb.metronome/Runtime/Playback/IMusicPlayer.cs` | 保持现有接口，避免强制所有外部实现新增方法 |
| 新增 `Runtime/Playback/IPlaybackRateControl.cs` | 声明只读 Pitch、SetPitch(float)，将速度控制作为独立能力 |
| `Runtime/Playback/IAudioClock.cs` | 保持现有三个属性与单位；不公开 _dspStart 这种内部实现字段 |
| 新增 `Runtime/Playback/PlaybackTimeline.cs` | 纯 C# 分段时间映射；支持速率段、冻结段、历史查询和单次遍历编号 |
| 新增 `Runtime/Playback/IAudioTimeline.cs` | 提供历史 DSP→谱面查询，避免玩法层复制一套时钟；推荐 Try 查询接口 |
| `Runtime/Conductor/MetroConductor.cs` | 新增受控 pitch、SetPitch；统一修改 Play/Pause/Seek/Stop/Update/校验/结束处理 |
| `Runtime/Playback/IAudioLatency.cs` | 保留旧 API；增加固定速率换算重载并标清适用范围；动态补偿走分段时钟 |
| `Runtime/Dispatch/EventDispatcher.cs` | 不改排序、时间和游标模型；复用 Invalidate 中断旧帧扫描 |
| `Runtime/Data/MetroEvent.cs`、`MetroSource.cs`、`Serialization/ChartDocument.cs` | 不为播放倍率修改事件时间/BPM，不新增强制存档字段 |
| `Samples~/MinimalRhythm/DemoJudgementClock.cs` | 删除“DSP 增量恒等于谱面秒”的假设；接入同源时钟和尾段倍率 |
| `Samples~/MinimalRhythm/MinimalRhythmGame.cs` | 可选速度滑条；统一更新判定、延迟、音符位置、Pause/Seek/Ended 处理 |
| `Samples~/MinimalRhythm/DemoChartStore.cs` | 不改歌曲摘要/身份，不因速度改变保存为另一首歌 |
| `Editor/Preview/MetroEditorPreview.cs` | 第一版仍保持 1x 试听，明确显示；不假设内部 AudioUtil 提供 pitch 控制 |
| `Editor/UI/MetronomeGrapherWindow/Scripts/MetronomeGrapherWindow.cs` | 需要时加“编辑器试听固定 1x”提示；不改波形、拍线或事件坐标 |
| `Tests/Editor`、`Tests/Runtime/MetronomeRuntime.Tests` | 新增纯时钟测试及 Conductor 集成测试；按第 10 节集中执行 |
| `Samples~/MinimalRhythm/Tests/Editor/P0ReliabilityTests.cs` | 保留现有 P0 用例，新增变速尾段/判定窗口回归 |

表中未带完整前缀的 Runtime/Editor/Tests 均位于 `Packages/com.fb.metronome/` 下。包内 Sample 更新后，同步 `Assets/Samples/FB Metronome/0.1.0/Minimal Rhythm + DIY/` 中的导入副本，保持已有 meta GUID。

## 3. 时钟模型：重建锚点，不乘整个历史

### 3.1 单个恒速区间

令 s0 为区间开始时的原曲位置，d0 为 DSP 起点，p 为该区间倍率：

```text
S(d) = s0 + (d - d0) × p
SongTime = clamp(S(nowDsp), 0, clipDuration)
SongTimeSamples = floor(SongTime × clip.frequency)
```

预约尚未开始时，S 冻结在 s0。暂停同样冻结。timeSamples 的单位是每声道采样帧，不乘声道数，也不再乘一次 pitch。EOF 可返回 clip.samples 作为逻辑位置；给 AudioSource.timeSamples 赋值仍限制到 samples-1。

例如播放到谱面 10 秒时从 1x 改为 2x：接下来的现实 0.5 秒推进到谱面 11 秒。不能把“从播放起点累计的所有 DSP 时间”直接乘以新的 2，否则过去的 10 秒也会被重新缩放。

### 3.2 动态改速

先读取一次 nowDsp，以旧区间计算当前原曲位置，再建立新速率段：

```csharp
// 示意代码；最终实现还需状态分支、参数检查和 EOF 处理。
double nowDsp = DspTime;
double songAtChange = EvaluateCurrentSegment(nowDsp); // 必须使用旧倍率
_clipOffset = songAtChange;
_dspStart = nowDsp;
_playbackPitch = requestedPitch;
audioSource.pitch = requestedPitch;
```

这一过程不得调用 Stop、Seek、PlayScheduled 或 RefreshEvents。否则会引入声音间隙、跳过当前事件或重置预告。只改变速率和时钟锚点。

这只是主线程的逻辑变速时刻：AudioSource 的实际音频处理在音频线程/缓冲中执行，不能宣称 setter 写入那一刻就是精确的硬件采样边界。ClockDriftSamples 保留诊断意义；不要根据块状 timeSamples 每帧强拉谱面时钟。若未来要求严格的采样级速率自动化，应另设专用音频后端。

### 3.3 为什么需要 PlaybackTimeline

只保留最后一个 _dspStart/_clipOffset，可以算“现在”，却不能准确处理跨越变速点的延迟补偿。建议新增纯 C# PlaybackTimeline，记录分段：

```text
Segment { dspStart, songStart, rate, kind }
kind = Advancing / Frozen
rate = 0 只允许内部冻结段，不作为用户 pitch
```

建议接口（实现细节可调整）：

```csharp
void BeginTraversal(double dsp, double song); // 清空旧遍历，编号增加
void AppendRate(double dsp, double song, double rate);
void Freeze(double dsp, double song);
bool TryGetSongTimeAtDsp(double dsp, out double songTime);
bool TryGetDspAtSongTime(double songTime, out double dsp);
```

规则：

1. 查询历史 DSP 时用二分找到所在区间，不能统一用当前倍率倒推。
2. 连续同速段合并；只在播放控制发生时分配，不每帧追加。
3. 初版保留当前遍历的完整区间，保证较大校准值仍能查询。后续再按已定义的保留窗口优化，不能静默丢历史并返回错误值。
4. 未来查询只按最近的已知速率外推，是预测，不保证未来不会改速。负校准会触发这类预测，应明确标记其局限。
5. Stop、Seek、Configure 开始新遍历或使旧遍历失效；Pause/Resume 保留同一遍历和冻结段。
6. 同一 DSP 时间的多次变速合并为最终有效段，避免零长度段及逆查询歧义。
7. 冻结段的逆查询可能不唯一。规定返回该谱面位置首次到达的有效时刻；尚未真正开始的预约起点采用预约开声时刻。不存在有效到达记录时 Try 返回 false。
8. 片尾记录精确的逻辑结束 DSP（由最后有效速率段反解），而不是 Update 发现结束的帧时间。公开 SongTime 仍钳制到 duration；玩法需要尾段时使用明确的末段速率外推。

PlaybackTimeline 作为唯一时间映射来源；原有两个锚点可暂时保留为适配层，但所有写入必须由同一个控制入口完成，不允许两套状态独立推进。

## 4. MetroConductor.cs 逐方法改动

### 字段与 API

- 实现 IPlaybackRateControl 和 IAudioTimeline。
- 新增序列化配置字段 `initialPitch=1f`，配置入口为受校验的运行时 `_playbackPitch`；避免 Inspector 直接写运行时字段导致绕过 SetPitch。
- `public float Pitch => _playbackPitch`；新增 `SetPitch(float value)`，建议抛 ArgumentOutOfRangeException 拒绝无效输入，而不是静默钳制。
- Awake 在播放前校验并初始化 initialPitch；SetPitch 在 Awake 之后使用。若需要非激活对象预配置，应单独设计配置入口，不能让后续 Awake 覆盖用户已经设定的值。
- Stop/Configure 默认保留当前用户选择的倍率；重置为 1 由用户显式调用 SetPitch(1)。Play 后从 Ended 重播亦保留倍率。
- 可新增 `PitchChanged(oldPitch, newPitch, songTime)`，只在成功应用后发一次，隔离监听异常。它用于更新 UI，不用于每帧驱动核心时钟。

### SetPitch 状态表

| 状态 | 锚点/音频处理 | 游标处理 |
| --- | --- | --- |
| Stopped | 更新倍率；原曲位置保持不变 | 不 Reset、不 Seek |
| Paused | 更新倍率；冻结位置保持不变；Resume 时新段使用新倍率 | 保留 |
| Scheduled 且 nowDsp < _dspStart | 保留预约开声 DSP 和 _clipOffset；更新预约段倍率及 AudioSource.pitch | 保留 |
| Scheduled 但已过开声点、Update 尚未运行 | 按已经开始播放处理，先用旧倍率算当前位置 | 保留 |
| Playing | 读取同一 nowDsp，旧段算位置，再重新锚定并写 AudioSource.pitch | Invalidate 当前扫描，不能 Reset |
| Ended | 只更新下次播放倍率，不回改已结束播放的历史；当前尾段使用结束时倍率 | 保留 |

相同倍率立即返回。所有参数校验在任何状态修改前完成。

改速如果发生在事件回调内：增加 controlVersion，并调用 dispatcher.Invalidate 与 lookAheadDispatcher.Invalidate。当前事件的订阅者按现有约定全部执行；剩余事件留待下一帧从现有 cursor 继续。Invalidate 不清空快照、不回退 waterline。

若读到原始位置已达 duration，先保留末段结束信息，不把超出 duration 的值写成新播放起点。到点事件和 Ended 由统一的帧更新结束路径处理，不能在 SetPitch 中 Stop 而丢片尾事件。

### Play

- 删除 `audioSource.pitch=1`，改为写入已验证的 Pitch。
- ahead 仍是现实秒：预约点为 `nowDsp + ahead`，不除以/乘以 pitch。
- `timeSamples = floor(_clipOffset * clip.frequency)` 不变。
- 在时间映射中保留预约前冻结段与预约开始的推进段；Resume 期间的调度等待也是冻结时间。
- 每次实际调度前校验配置与数据；Play/Resume 不改写 BPM 或事件时间。

### SongTime / SongTimeSamples

- SongTime 从统一时间映射求值并钳制；暂停和预约前保持冻结。
- 原来已注释的 `* audioSource.pitch` 代码不能简单取消注释：必须使用受控倍率和正确历史锚点。
- SongTimeSamples 保持按原采样率计算，避免重复缩放。

### Pause / Seek / Stop

- Pause：以同一个 nowDsp 采样位置，追加冻结段，再停音频；保持现有先取时间再停止的顺序。
- Seek：目标仍钳制在原曲范围；清除旧遍历历史及尾段映射，重定位两个游标；继续播放时重新预约，显式应用当前 Pitch。
- Stop：回到零、重置游标/时间历史与玩法遍历，保留用户选定倍率。
- Configure：先验证，再替换源；旧曲目的时间历史不能用于新曲目的延迟查询。

### Update / ClockCheck

- 将 `audioSource.pitch != 1` 改为与受控 Pitch 的容差比较（例如绝对差 > 1e-4）；外部直接改速度仍 Stop 并给出一次可解释的诊断。
- 每帧尽可能获取一个 nowDsp 和对应 songNow，分发与片尾判断使用同一快照；controlVersion 变化后终止本帧旧快照流程。
- 到片尾先分发包含 duration 的事件，再设 Ended 并停音频。保存结束 DSP 和最后速率供玩法查询。
- `_nextClockCheckDsp` 和 clockCheckInterval 不缩放；`timeSamples - SongTimeSamples` 仍是源采样帧误差。
- 本次不把诊断误差变成强制对表；音频线程延迟写入 pitch 的瞬态偏差先测量记录。

## 5. 延迟：固定倍率公式与动态历史必须分开

AudioLatency 中 OutputMs、CalibrationMs、TotalMs 的单位全部保持现实毫秒。缓冲估计不因 pitch 翻倍；改变的是同样现实延迟对应的原曲距离。

恒速且延迟区间未跨越速率变化时：

```text
audibleSongTime = songTime - TotalMs / 1000 × pitch
```

可在 IAudioLatency.cs 所在文件的 AudioLatency 结构体增加：

```csharp
public double ToAudibleSongTime(double songTime, double pitch);
```

保留旧单参版本为 1x 换算，注释明确不能用于动态变速。不要改成偷偷读取全局 Conductor 的当前速度。

动态播放应由 Conductor/IAudioTimeline 提供统一查询：

```text
queryDsp = nowDsp - latency.TotalMs / 1000
try timeline.TryGetSongTimeAtDsp(queryDsp, out audibleSongTime)
```

例：在 DSP 10.0 从 1x 改为 2x，当前 DSP=10.1，延迟=0.2 秒。需要查询 9.9 所在的旧速率段；不能从当前位置减去 0.2×2，因为这 0.2 秒跨了变速点。

Pause 时玩法冻结，不能随不断增长的 nowDsp 查询导致判定移动。Seek/Stop 后不允许拿旧遍历的音频残留时间判断新遍历；预约前与历史不足时 Try 返回 false 或按明确冻结策略显示，但不执行判定。负校准需要未来外推，界面/文档明确它是当前速率假设。

## 6. 事件预告与拍线

### 第一版保持 LookAheadSeconds 为谱面秒

现有注释和行为均是 `songNow + LookAheadSeconds`，建议保持，避免悄悄改变外部订阅的含义。2x 下预告 2 个谱面秒约等于提前 1 个现实秒，0.5x 下约等于提前 4 个现实秒。

EventDispatcher 本体无需乘 pitch；按新的 SongTime 过线即可。固定谱面预告不会因为单纯改速而突然缩短已扫描的谱面范围。

若后续增加“现实时间预告”，新增独立命名的属性或枚举，不复用现有字段。按当前速度预测时，减速可能使预告终点后退：已经预告的事件不能撤销或通过 Reset 重发；消费者必须重新计算位置与预计命中时刻。未知未来变速时无法承诺严格提前 N 个现实秒。

### BPM 与可视化

- 网格仍用 Source.bpm 与原曲秒绘制；缩放和吸附完全不变。
- 可选显示播放等效 BPM=`source.bpm × Pitch`，仅为 UI 派生值，不写回 Source。
- 不重算 PCM 波形或改变事件横坐标。播放头使用变速后的 SongTime 移动。
- 当前 AudioUtil 试听只提供现有反射方法，方案不假定可变速；第一版清晰显示试听为 1x。需要变速试听时另行设计并验收专用预览播放器。

## 7. MinimalRhythm 示例细节

### MinimalRhythmGame.cs

1. 可加 0.25～2.0 的速度控制，用户操作时调用 SetPitch；不要在 OnGUI 每次重绘时重复写入。
2. 将 Update 和 OnGUI 中所有 `ToAudibleSongTime(conductor.SongTime)` 替换为同一份可听时钟快照。
3. 使用固定谱面 LookAhead 时，音符位置可继续按“事件原曲秒 - 可听原曲秒”计算；播放变快时音符移动也会变快，这属于预期行为。
4. 命中窗口明确采用现实 ±150ms。恒速下可以用谱面误差 / pitch 换算；跨变速时必须用事件到达 DSP 的逆映射，不能除以当前倍率糊过去。
5. 推荐判定：输入时刻 `inputDsp - latencySeconds` 与当前遍历中该事件的到达 DSP 比较。已过事件用历史映射；尚未到达事件按已知速率预测。暂停/Seek 改变遍历有效性后丢弃旧预测。
6. Miss 在对应现实迟判截止后结算一次；不能只把现有 `.15` 改为 `.15*Pitch`，否则改速时窗口会突然变化。
7. 到点回调仍是谱面事件调度，不应直接当成高精度玩家输入判定时刻；输入采样精度仍受现有 Update 采集方式限制。
8. 存档不保存为变速后的新歌曲；如需记住用户选速，放在游戏设置中，不改 ChartDocument version。

### DemoJudgementClock.cs

当前 `anchorSong + (dsp-anchorDsp)` 与 `duration+.15` 都假设 1x，必须改。

建议让类接受统一时间映射/采样结果，不再独立重建整个播放历史。保留它对尾段暂停和 completed 的管理：

- 进入 Ended 时取得逻辑结束 DSP、末段倍率和遍历编号，而不是当前帧到达时间。
- 音乐结束后的延迟排空与迟判按现实 DSP 推进；映射到谱面坐标时使用结束时倍率。
- 修改“下次播放倍率”不能倒过来改变正在结算的尾段。
- PauseTail/ResumeTail 冻结并重新锚定现实尾段时钟；不重新启动音频。
- 必须允许送出最后一帧结算，使最后一个音符变成 Miss，不能一过截止点就直接 return false。
- Seek/Stop/Configure/禁用继续 Reset，恢复播放不重复旧音符。

## 8. 测试脚本具体安排

### 新增 Tests/Editor/PlaybackTimelineTests.cs

纯数值测试，使用手动 DSP 值，不依赖声卡：

- 0.5/1/2x 的基本映射与采样帧换算。
- 1→2、2→0.5、同一 DSP 连续变速，位置连续且不倒退。
- 预约未开始、预约已开始但尚未 Update、Pause/Resume 冻结区间。
- 历史查询跨变速点；上文 DSP 10.0 的延迟案例。
- 冻结段逆查询、起点/片尾边界、Seek 新遍历不混用旧历史。
- 参数非法值与有限值范围边界。

### 新增 Tests/Runtime/MetronomeRuntime.Tests/MetroConductorPitchTests.cs

以后允许运行 PlayMode 或 Player 时集中执行：

- AudioSource.pitch 与 Conductor.Pitch 一致，变速不 Stop、不重新调度音频。
- 单次变速前后事件各触发一次；同一时刻多个事件的回调内变速，不丢剩余事件。
- 暂停中调速、预约阶段调速、Seek 后调速、Ended 后设置下次倍率。
- 速度改变前后片尾事件仍触发，Ended 时机按原曲长度与实际速率计算。
- 外部直接写 AudioSource.pitch 仍触发播放器所有权保护。
- Configure 无效数据失败时保留原时钟、倍率和源。
- 记录 timeSamples 与逻辑时钟偏差及音频听感，区分缓冲级偏差与算法跳变；不能只断言某一帧 samples 完全相等。

### 扩充 Sample 的 Editor 测试

- 在 0.5/1/2x 下现实 150ms 窗口保持一致。
- 延迟区间跨变速点，末尾变速、正负校准、尾段暂停/恢复。
- Ended 后更改下一次倍率不改变当前尾段。
- 保存/恢复前后事件 time、stableId、audioHash 和 BPM 不变。

保留现有全部 P0 用例。核心纯时钟、接口和示例完成后集中验证一次；失败只定点修正复测。按当前用户约束，不擅自启动 PlayMode 测试，运行时验证留待授权或手动场景验收。

## 9. 实现顺序与提交建议

1. **时间单位与纯时钟**：新增两个能力接口和 PlaybackTimeline，先完成数值映射与历史查询。
2. **Conductor 接入**：统一所有控制入口，加入受控 pitch、状态分支和游标失效处理。
3. **延迟和玩法**：增加兼容重载，改造示例判定与尾段，避免只有播放器变快而游戏仍按 1x 计算。
4. **编辑器与文档**：明确 1x 试听边界；补速度使用说明、接口迁移提示，同步 Sample 副本。
5. **集中验证并分批提交**：纯时钟/核心控制一批，玩法示例与测试一批，说明文档一批。暂不重新打包。

不能把第 2 步完成就标记为完整支持 pitch：第 3 步未接入时，延迟补偿与判定可能是错的。第一版整体完成标准是“受控正向变速 + 不重复/漏发事件 + 动态延迟映射 + 现实判定窗口 + 尾段结算”。

## 10. 仍不承诺的能力

- 变速不变调、倒放、pitch=0、连续 ramp 曲线。
- 主线程 SetPitch 在精确采样边界生效。
- 未来速度未知时的精确提前量预测。
- 不同设备和 Unity 版本下相同的物理延迟。
- 编辑器 AudioUtil 试听同步变速。

这些项目应独立评估，不作为本轮可变 pitch 的隐含需求。Windows 与 macOS 均需最终音频验收，纯 C# 数值测试只能证明时间模型，不能替代实际声卡路径验证。
