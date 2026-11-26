# 更新日志 (CHANGELOG)

本项目遵循语义化版本规范（[Semantic Versioning](https://semver.org/lang/zh-CN/)）。每一次功能更新均在本地实机确认可用后打 Tag 发布 GitHub Release，**所有历史版本的源码与成品压缩包永久保留**，确保随时可无损回退。

---

## [v1.0.0] - 2026-11-27

- **成品归档下载**：[SubScreenWidget-v1.0.0-win64.zip](https://github.com/yj3294666927-gif/desktop-widget/releases/download/v1.0.0/SubScreenWidget-v1.0.0-win64.zip)
- **源码快照**：[Tag v1.0.0](https://github.com/yj3294666927-gif/desktop-widget/tree/v1.0.0)

### 新增功能
- **极简半透明 `● HUB` 悬浮胶囊**：仅约 `210 × 34` px，圆角深空磨砂质感，不占任务栏与 `Alt+Tab`，支持自由拖动与坐标持久化记忆。
- **0% 全隐身不污染壁纸 + 物理像素热区浮现**：默认常态 `0%` 全透明并开启鼠标点击穿透；借助 Win32 `GetWindowRect` + `GetCursorPos` 实现 4K/1080P 混合缩放精确热区检测，鼠标轻靠 `50ms` 内丝滑显现，同时支持抽屉内 `0% ~ 80%` 无级透明度滑块与右键快捷档位。
- **副屏完整控制能力**：
  - 副屏全黑遮罩（`Ctrl+Alt+B`，不挤走副屏窗口，双击黑幕或按热键秒醒）。
  - 副屏硬件真熄屏与双屏扩展一键切换（`Ctrl+Alt+P`，调用 `DisplaySwitch.exe`）。
  - 主屏硬件 `DDC/CI` 亮度滑块 + 副屏点击穿透柔光调暗滑块。
- **悬停滚轮调音与迷你媒体控制**：
  - 接入 Windows 原生 `Core Audio COM`（`IAudioEndpointVolume`），鼠标悬停胶囊滚轮实时微调音量（±2%）并在 `HUB` 位置原地闪显百分比，中键一键静音。
  - 展开抽屉内置 `⏮ / ⏯ / ⏭ / 🔊` 迷你媒体控制栏。
- **系统级定时关机**：抽屉及右键菜单支持 `30分 / 1小时 / 2小时 / 自定义分钟` 定时关机、每秒实时倒计时显示与一键取消（`shutdown.exe /s /t` 与 `/a`）。
- **自定义脚本快捷直连**：胶囊与抽屉内置 `🎮 游戏模式` 与 `🔄 恢复服务` 按钮，免 CMD 黑框直接提权启动本地 PowerShell 核心脚本。
- **系统托盘、开机自启与一键卸载**：提供托盘常驻菜单、开机自启勾选与无痕卸载脚本 `uninstall.ps1`。
