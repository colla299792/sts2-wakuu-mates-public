# Demo 构建与打包

当前可运行的 Mod 位于 `demo/`。玩家安装和使用说明见[仓库首页](../README.md)。

需要支持 `net9.0` 的 .NET SDK、Windows 版 STS2 v0.114.0 及 NuGet 下载源。工程当前引用 `STS2.RitsuLib` 0.6.15 编译，游戏内使用已验证的 RitsuLib 0.6.16。

从仓库根目录在 PowerShell 里执行以下命令，将示例游戏目录换成实际位置。

```powershell
$env:STS2_DIR = 'C:/SteamLibrary/steamapps/common/Slay the Spire 2'
dotnet build ./demo/WakuuPilotDemo.csproj -c Release
```

## 本地部署

退出游戏后运行 `./tools/deploy-demo.ps1`，产物会复制到 `$env:STS2_DIR/mods/net9.0`。若已使用预览包安装，先移出 `mods/WakuuMates` 中旧版的 Mod 文件，以免重复加载。

## 生成安装包

Release 构建完成后运行 `./tools/package-demo.ps1`，生成 `dist/WakuuMates-<version>.zip`。版本从 Mod 清单读取。ZIP 顶层为 `WakuuMates/`，包含 `WakuuMates.dll`、`WakuuMates.deps.json` 和 `WakuuMates.json`。游戏程序集、RitsuLib、调试符号与本地调研文件均在白名单之外。

## 实现说明

瓦库回合在原版预出牌 hook 后执行，复用按席位安装的 `VakuuCardSelector` 和游戏自动出牌 API。本地队友快照、结束回合、地图路线和换幕确认走原版多人同步流程。战后奖励使用原版奖励页按席位依次完成。火堆选牌及商店购买占用输入时，等待当前选择完成后再切换角色。
