# 本轮实现与验证记录

日期：2026-11-19。Unity：2022.3.62f2，macOS / Apple M1 Pro。

## 已落地

- Runtime：有序快照分发、零秒/片尾处理、回调重入与异常隔离、生命周期、公开 Configure/RefreshEvents、独立 LookAhead、延迟残差语义、BPM 声道修复。
- Editor：暗色分区布局、时间刻度、缩放、marker 拖动与 Undo、复制粘贴、草稿保留、按视口复用事件卡片、试听连续性检查。
- DIY：稳定事件 ID、版本化 JSON、运行时副本、本地音频加载/取消/释放。
- Sample：两条职责不同的 Lane、提前显示音符、Space 判定、暂停/Seek、校准设置、JSON 保存恢复和本地音频路径 UI。
- Delivery：UPM 目录、同源 tgz/unitypackage、保留 GUID、程序集与 MovedFrom、文档、许可声明和打包脚本。

## 实际验证

| 检查 | 结果 | 原始记录 |
| --- | --- | --- |
| 初始分发与旧窗口回归 | EditMode 16/16 | `/tmp/metronome-core.xml` |
| 修正测试组织后的运行集成 | PlayMode 15/15 | `/tmp/metronome-play.xml` |
| 包迁移、BPM、存档、窗口集中回归 | EditMode 19/19 | `/tmp/metronome-final-edit.xml` |
| 干净 UPM 工程的生命周期/零秒/片尾/回调 Stop | PlayMode 18/18 | `/tmp/metronome-final-play.xml` |
| 新增大列表、缩放命中、未 Apply 草稿 | 1/1 | `/tmp/metronome-large-lane.xml` |
| 干净工程 macOS Player 构建 | 成功 | `/tmp/metronome-build-final.log` |
| Player 短运行 | SMOKE PASSED | `/tmp/metronome-player.log` |

Player 运行记录：歌曲时间 3.789 秒，效果回调 1 次，音符 Miss 4 次（自动检查没有模拟按键），对表差 0 samples；暂停冻结、Seek、写入/重新读取 JSON 均通过。该对表数值只是此次本地运行的样本，不能解释为硬件零延迟。

10,000 个事件的大列表只创建 11 张活动卡片。首次窗口布局耗时 1051 ms，包含编辑器创建窗口和等待布局帧，不是稳定帧耗时或玩家性能指标。常态播放头独立更新；波形、网格和 marker 仅绘制视口范围。

按用户要求，没有在每个阶段反复运行全套测试；后期只对新增风险追加检查。

## 已知边界与未覆盖项

- Unity AudioUtil 没有公开当前试听 clip 身份。明显进度跳变会放弃通道所有权；相近进度抢占仍无法可靠区分。
- 原项目有 Magic Tavern 版权声明。未擅自授予整个项目 MIT 许可；公开发布仍需拥有者确认。
- 尚未进行目标手机/耳机/蓝牙等端到端延迟测量，也未验证其他 Unity 版本与平台。
- 本地音频路径加载/取消接口已实现；本轮未覆盖所有平台和音频格式的解码实测。
- Player 自动检查覆盖生成、分发、暂停、Seek 和存档；实际键盘手感与校准体验仍需人工试玩。
- `.unitypackage` 已在另一个无 UPM 版本的干净工程导入并编译成功（`/tmp/metronome-legacy-final.log`）。

## 使用入口

主工程示例：`Assets/MetronomeDemo/MinimalRhythm.unity`。
编谱窗口：`Tools → Metronome → Timeline`，或 Source / Lane Inspector 的打开按钮。
源码：`Packages/com.fb.metronome`。旧示例音乐与测试场景辅助脚本保留于 `Assets/Examples/LegacyMusic`。
完整 API 约定见 `Packages/com.fb.metronome/Documentation~/QuickStart.md`。

测试 XML 和 Player 摘要已复制到 `Docs/TestResults`，避免临时目录清理后丢失记录。交付文件在 `Dist`；UPM 和 unitypackage 二选一安装。

## 2026-11-19：P0 收尾集中验证

本次范围：原子替换/备份恢复、音乐摘要与重新定位、尾部判定时钟、参数非法值、加载取消/Dispose/错误格式/文件删除、实际 WAV 解码、恢复失败保留旧 Session、快速切换和禁用清理。采用 EditMode；未启动 PlayMode、未构建 Player、未重新打包。

首次编译修正了示例绘制的 float/double 类型错误。集中测试暴露损坏 WAV 仍返回非空 Clip 的真实问题，加载器已增加 loadState 与采样信息校验，对受影响加载用例单独复测。最终结果见 RemainingWorkPlan 与 TestResults 中 P0 报告。macOS 本机文件替换验证不等于断电测试或跨平台保证。
