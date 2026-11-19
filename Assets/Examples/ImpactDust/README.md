# 落地接缝扬尘示例

打开同目录 `ImpactDust.unity`，按 Play。三个方块依次落到平面，接触底边向外喷出灰尘，伴随少量碎屑；默认循环。按 R 或 Replay 重播，关闭 Loop 可单次观看。

- `ImpactDustDemo`：错开释放刚体、循环与重播，禁用时停止并清理。
- `ImpactDustEmitter`：读取向上的碰撞接触面；只有超过 minimumImpactSpeed 的冲击触发，cooldown 防止接触抖动连续喷尘。dustCount 控制烟尘数量。
- 灰尘从 BoxCollider 四条底边采样，使用世界坐标向外扩散；粒子不会跟随方块移动。效果针对保持竖直、允许绕 Y 轴转动的方块设计，不是任意旋转网格的接触轮廓求解。
- `SeamDust.shader`：Built-in Render Pipeline 的透明柔边程序化尘团，无外部图片依赖。若迁移到 URP/HDRP，需要替换兼容的粒子材质。
- `Editor/ImpactDustSceneBuilder`：菜单 Tools → Metronome → Examples → Create Impact Dust Scene。每次生成使用未占用的新路径，已有场景不会被覆盖。

想复用：为带 BoxCollider、Rigidbody 的物体挂 ImpactDustEmitter，将子物体中的两个 ParticleSystem 分别拖到 dust/debris。粒子需要 World Simulation Space、Emission 关闭，由碰撞代码定量发射。示例锁定刚体旋转以保持完整底边接地；不需要 Metronome 音乐事件。

预览与验证说明见项目根目录 `Docs/ImpactDustExample.md`。本场景不修改原音乐示例或包内运行时。
