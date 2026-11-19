# 落地接缝扬尘场景

场景：`Assets/Examples/ImpactDust/ImpactDust.unity`。

三个不同尺寸和颜色的方块落在深灰色平台上。落地瞬间，沿底部四边向外喷出暖灰色烟尘，烟尘扩张、轻微扰动并消散，混合少量短寿命碎屑。

进入 Play 后默认循环；R / Replay 手动重播，Loop 控制自动循环。关键参数位于每个方块的 ImpactDustEmitter，循环时长位于 Drop sequence 对象。适用于保持竖直的 BoxCollider 方块，示例已锁定旋转。

![落地接缝灰尘预览](imgs/impact-dust-preview.png)

预览由 Unity Camera 渲染：编辑器中先推进物理到物体落稳，再统一发射并推进粒子 0.16 秒，以便比较三个物体的接缝效果。这是摆定时刻的效果预览，不是 Play Mode 截图；实际运行时三个物体错开落下。

验证范围：Unity 编译；编辑器手动物理模拟三个方块落稳；共用接触处理函数的速度阈值、朝向和冷却防重复；粒子数量；Camera 渲染预览。编辑器物理模拟不发送运行模式碰撞回调，因此未将其冒充 PlayMode 验证。打开场景按 Play 后请观察三个错开的落地触发与循环重播。
