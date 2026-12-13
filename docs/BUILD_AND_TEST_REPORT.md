# Aurora Wallpaper 编译与测试报告

## 一、生成环境说明（如实披露）

本源码工程、安装脚本与 CI/CD 流水线在 **Linux x86_64 沙盒环境** 中完成编写与静态校验。
由于当前沙盒**没有 Windows 10/11 桌面环境，也未安装 .NET 10 SDK / Inno Setup**，因此：

- **已完成（Linux 沙盒内自动化验证）**：
  1. 工程结构完整性检查（`.sln`、`.csproj`、`App.xaml`、`MainWindow.xaml`、`installer/AuroraWallpaper.iss`、`.github/workflows/build.yml`）。
  2. 所有 `.xml` / `.xaml` / `.csproj` 文件 XML 语法解析校验（0 语法错误）。
  3. 所有 `.cs` 源码文件花括号配对、命名空间一致性与 `UseWPF + UseWindowsForms` 命名空间隔离检查（防止 `Application` / `MessageBox` 等歧义编译错误）。
  4. 多尺寸 Windows 图标 `Assets/aurora.ico`（16/32/48/64/128/256px）二进制有效性校验。
  5. NuGet 依赖版本核验：`WPF-UI 4.3.0`、`Microsoft.Data.Sqlite 10.0.16`、`CommunityToolkit.Mvvm 8.4.2`（均原生兼容 `net10.0-windows`）。

- **待在 Windows 10/11 环境完成（通过 GitHub Actions 自动编译后实机验证）**：
  1. 在 `windows-latest` Runner 上执行 `dotnet publish` 与 `ISCC.exe`，产出 `AuroraWallpaper-Setup.exe` 与便携版。
  2. 实机验证静态图片（JPG/PNG/WEBP）、GIF、MP4、WEBM 2K/4K 播放及显示模式切换。
  3. 实机验证 `WorkerW` 在 Windows 10 与 Windows 11（含 24H2+）下位于桌面图标后方。
  4. 实机验证定时轮换、全屏游戏自动暂停、电池供电自动暂停、系统托盘及退出/崩溃后桌面恢复。

## 二、Windows 实机验收测试清单

通过 GitHub Actions 下载 `AuroraWallpaper-Setup.exe` 并安装后，建议按以下顺序验收：

| 序号 | 测试项 | 预期结果 | 状态 |
| --- | --- | --- | --- |
| 1 | 双击 `AuroraWallpaper-Setup.exe` 安装 | 全程中文向导，无需手动安装 .NET 或 VLC，安装完成可正常启动 | 待实机验证 |
| 2 | 导入 JPG / PNG / WEBP 静态壁纸并应用 | 正常显示且支持填充/适应/拉伸/居中，WEBP 无报错 | 待实机验证 |
| 3 | 导入 GIF / MP4 / WEBM 动态壁纸并应用 | 位于桌面图标后方，默认静音循环播放，图标可正常双击 | 待实机验证 |
| 4 | 开启 1 分钟自动轮换（静动混合 + 随机/顺序） | 倒计时正常递减，到期自动切换，重启软件后配置保留 | 待实机验证 |
| 5 | 全屏游戏 / 拔电源（笔记本） | 2 秒内自动暂停动态壁纸，退出全屏或插电后自动恢复 | 待实机验证 |
| 6 | 关闭窗口 / 系统托盘退出 | 关闭窗口最小化到托盘；托盘点击「退出并恢复桌面」还原原壁纸 | 待实机验证 |
| 7 | 卸载程序 | 卸载时询问是否清理 `%LocalAppData%\AuroraWallpaper` 并清理干净 | 待实机验证 |
