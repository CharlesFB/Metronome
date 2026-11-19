# 教程截图

对应教程：[UserGuide.md](../UserGuide.md)。

| 文件 | 内容 |
| --- | --- |
| `01-timeline.png` | Metronome 编谱窗口：两条 Lane、事件详情、选中 marker、包络、网格和工具栏 |
| `02-source-inspector.png` | MetroSource 的 Unity Inspector |
| `03-lane-inspector.png` | EventLane 的 Unity Inspector |
| `04-conductor-inspector.png` | MusicPlayer 上 MetroConductor 的实际 Inspector 内容（截图辅助窗口） |

采集日期：2026-11-19。Unity 2022.3.62f2，macOS。

图片直接采自 Unity 窗口渲染缓冲；采集时统一处理 Retina 像素尺寸与纹理方向。没有使用 AI 生成或重绘界面。

为避免改动工作工程，截图在独立临时工程中引用当前 `com.fb.metronome` 源码包，并创建教程专用数据：

- 16 秒、120 BPM 的生成音频 `Tutorial_120BPM.wav`。
- `Tutorial_Source`。
- `Tutorial_Notes`（laneId = notes）与 `Tutorial_Effects`（laneId = effects）。
- 挂载 AudioSource 与 MetroConductor 的 `MusicPlayer`。

这些截图资源不写入主项目 Assets；按教程创建同名资源即可复现流程。截图中的窗口位置、系统主题和资源名称可以与实际项目不同。

第 4 张通过 Unity 的 `Editor.CreateEditor` 显示真实 Conductor Inspector，并展开 Lanes；辅助窗口仅用于截图，没有修改插件 Inspector 或运行时代码。
