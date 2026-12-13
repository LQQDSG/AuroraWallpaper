# Aurora Wallpaper（极光壁纸）

一款基于 **C# / .NET 10 + WPF (WPF-UI Fluent Design) + libmpv + SQLite** 的独立 Windows 10/11 64 位桌面壁纸软件，不依赖 Wallpaper Engine、Lively Wallpaper 或用户本地安装 VLC。

## 核心特性
- **全格式支持**：静态图（JPG / JPEG / PNG / WEBP）与动态壁纸（GIF / MP4 / WEBM），支持 2K / 4K 与填充/适应/拉伸/居中模式。
- **独立动态引擎**：基于 `WorkerW`（兼容 Win10 与 Win11 24H2+）+ `libmpv-2.dll`（D3D11 硬件解码），默认静音、支持多显示器、全屏游戏暂停与电池省电暂停。
- **自动轮换**：支持 1m / 5m / 10m / 30m / 1h / 3h / 6h / 12h / 24h 及自定义分钟数，顺序/随机播放、静动混合、上一张/下一张/立即切换与实时倒计时。
- **现代化界面与托盘守护**：Windows 11 Fluent Design 深浅色模式、系统托盘常驻、开机自启、崩溃保护与退出自动恢复原始桌面。

## 零环境一键云端打包 `.exe`
详细步骤请查看 [docs/使用说明.md](docs/使用说明.md)。将本仓库上传至 GitHub 后，运行 **Actions → Build Aurora Wallpaper (Windows x64)** 即可直接下载 `AuroraWallpaper-Setup.exe` 与便携版。

## 许可证
本项目第三方依赖许可证详情见 [docs/THIRD_PARTY_LICENSES.md](docs/THIRD_PARTY_LICENSES.md)。
