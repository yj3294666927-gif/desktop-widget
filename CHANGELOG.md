# 更新日志 (CHANGELOG)

本项目遵循语义化版本规范（[Semantic Versioning](https://semver.org/lang/zh-CN/)）。每一次功能更新均在本地实机确认可用后打 Tag 发布 GitHub Release，**所有历史版本的源码与成品压缩包永久保留**，确保随时可无损回退。

---

## [v1.1.0] - 2026-12-05

- **成品归档下载**：[SubScreenWidget-v1.1.0-win64.zip](https://github.com/yj3294666927-gif/desktop-widget/releases/download/v1.1.0/SubScreenWidget-v1.1.0-win64.zip)
- **源码快照**：[Tag v1.1.0](https://github.com/yj3294666927-gif/desktop-widget/tree/v1.1.0)

### 架构升级与修复
- **仅桌面悬浮（绝不显示在应用窗口之上）**：
  - 默认切换为仅桌面模式（`Topmost = false`），通过 `GWLP_HWNDPARENT = Progman` + `WM_WINDOWPOSCHANGING` 钉死 `HWND_BOTTOM`，确保所有普通应用程序窗口始终覆盖在胶囊之上。
  - 完整抵抗 `Win + D` 显示桌面最小化，且兼容 `Wallpaper Engine` 动态壁纸不被吞没。
  - 新增 `WindowFromPoint` 遮挡检测：当胶囊上方被应用窗口遮挡时自动禁止热区浮现、零误触；若抽屉正展开但应用切上来覆盖则自动收起退回底层。
  - 抽屉复选框更新为 **`仅桌面`**（默认勾选），右键菜单同步新增 **`🖥️ 仅桌面悬浮（不显示在应用上）`** 快捷切换。
- **彻底根治副屏熄屏在黑屏与黑色罩之间闪烁**：
  - **移除每 3 秒 `dxva2.dll` 硬件 DDC/CI 轮询**：改为仅在展开亮度抽屉或主动调光时按需查询，搭配 `DisplaySettingsChanged` 事件被动感知，杜绝后台轮询反复唤醒显卡与已断开的副屏背光。
  - **升级原生 CCD 显示拓扑控制**：使用 Windows 官方 `QueryDisplayConfig` / `SetDisplayConfig` 精准关闭副屏 Active 路径（断开前附带尝试一次 VCP `0xD6` DPMS 休眠指令，加 `1.2s` 防连点抖动），替换旧版 `DisplaySwitch.exe /internal`（保留作降级兜底）。
  - **黑幕遮罩改为实心不透明原生纯黑窗口**：关闭 `AllowsTransparency`，规避 AMD 显卡 + Windows 11 MPO 透明分层闪烁；平时纯黑无任何发光文字（鼠标移入才轻显提示），并在开启黑幕时自动暂撤柔光调暗层避免双层冲突。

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
