# 第三方开源组件与许可证声明（Third-Party Licenses）

Aurora Wallpaper（极光壁纸）遵循各第三方开源组件的许可协议进行集成与分发：

## 1. WPF-UI (v4.3.0)
- **项目地址**：https://github.com/lepoco/wpfui
- **许可证**：MIT License
- **用途**：Windows 11 Fluent Design 界面控件与深浅色主题框架。

## 2. CommunityToolkit.Mvvm (v8.4.2)
- **项目地址**：https://github.com/CommunityToolkit/dotnet
- **许可证**：MIT License
- **用途**：MVVM 数据绑定与命令框架。

## 3. Microsoft.Data.Sqlite (v10.0.16) & SQLite
- **项目地址**：https://github.com/dotnet/efcore / https://www.sqlite.org/
- **许可证**：MIT License（Microsoft.Data.Sqlite）/ Public Domain（SQLite 核心库）
- **用途**：本地轻量级壁纸元数据数据库。

## 4. libmpv / FFmpeg (`libmpv-2.dll`)
- **构建来源**：https://github.com/shinchiro/mpv-winbuild-cmake
- **上游源码**：https://github.com/mpv-player/mpv / https://ffmpeg.org/
- **许可证**：GNU Lesser General Public License v2.1 or later (LGPL-2.1+)（部分可选构建组件受 GPLv2+ 约束，分发时请以所选 `mpv-dev` 构建清单为准）
- **合规说明**：
  - 本软件通过动态链接库（`DllImport("libmpv-2.dll")`）方式调用 `libmpv`，未将其静态链接到主程序二进制中。
  - 用户可自由替换安装目录中的 `libmpv-2.dll` 为任意 ABI 兼容版本。
  - 如对外公开发行包含 `libmpv-2.dll` 的安装包，请同步附上对应版本的构建源码链接或 `shinchiro/mpv-winbuild-cmake` 对应 Release 标签信息。

## 5. Inno Setup
- **项目地址**：https://jrsoftware.org/isinfo.php
- **许可证**：Inno Setup License（允许免费用于开源与商业软件打包分发）
- **用途**：构建 `AuroraWallpaper-Setup.exe` Windows 安装与卸载程序。
