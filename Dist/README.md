# 本地交付文件

注意：当前归档是本轮数据完整性修复之前的快照，尚未重新打包。最新实现请使用本地 `Packages/com.fb.metronome`；后续发布步骤见 `Docs/RemainingWorkPlan.md`。

- `com.fb.metronome-0.1.0.tgz`：Package Manager → Add package from tarball。
- `FB.Metronome-0.1.0.unitypackage`：Assets → Import Package → Custom Package。导入到 `Assets/FB.Metronome`，含 Runtime、Editor、示例场景和文档。

二选一，不要在同一工程中同时安装（它们使用同一组脚本 GUID 和程序集名称）。
unitypackage 不附带测试程序集，避免强制安装测试框架；完整 Tests 在 UPM 包中。
本地交付不改变原项目版权授权；公开分发前请确认包内 LICENSE.md。

重新打包：在带有本地包的工程运行 `FB.Metronome.Editor.Delivery.PackageVerification.ExportLegacy`，再从项目根目录运行 `python3 Tools/package_release.py`。
