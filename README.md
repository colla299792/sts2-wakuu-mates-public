# 假如我的队友都是瓦库（STS2 Wakuu Mates）

《杀戮尖塔 2》Mod。一个人开一局 2–4 人的本地多人局。你打自己的牌，瓦库替队友选牌、出牌和结束回合。出了战斗，你替队友决定拿什么奖励、选什么事件选项和买什么商品。

## 安装

当前预览版为 **0.2.2**，已验证 **Windows Steam 版 STS2 v0.114.0** 搭配 [RitsuLib 0.6.16](https://github.com/BAKAOLC/STS2-RitsuLib/releases)。

1. 安装并启用 RitsuLib 0.6.16。
2. 在 Steam 库中右键《杀戮尖塔 2》，选择「管理」→「浏览本地文件」。退出游戏后，从 [GitHub Releases](https://github.com/colla299792/sts2-wakuu-mates-public/releases/tag/v0.2.2) 下载 WakuuMates-0.2.2.zip，并解压到游戏目录的 `mods` 文件夹。确认存在 `mods/WakuuMates/WakuuMates.json` 和同目录的 `WakuuMates.dll`。
3. 如果之前用构建脚本部署过，移出 `mods/net9.0` 下旧版的 `WakuuMates.dll`、`WakuuMates.deps.json`、`WakuuMates.json`，避免加载两份。启动游戏后，在 Mod 管理器里确认「假如我的队友都是瓦库」已加载。

当前为试玩版。`WakuuMates` 由 DLL 加载，安装包包含 DLL、依赖清单和 Mod 清单。

## 游玩

- 从「多人游戏」→「主机」→「瓦库队友模式」开局。默认你手动出牌，另外三位队友自动出牌。
- 在 RitsuLib 的 Mod 设置中选择 1–3 名队友，再在「队友角色」为每个席位选择已解锁角色。配置自动保存，下次开局生效。也可以切到「全员瓦库」让自己的角色自动出牌。关闭「启用瓦库模式入口」可恢复原版自定义模式入口。
- 战斗结束后按顺序处理队友奖励。进入事件（包括先古事件）、火堆、商店或宝箱时，右键左上角角色框切换当前决策席位。Boss 奖励处理完毕后，由主机点击继续进入下一幕。
- 队友角色框显示各自的金币，获得或花费时即时更新。
- 启用 Multiplayer Potion View 0.4.0 后，在瓦库队友局左键点击队友角色框旁的药水，菜单会在图标右下方打开。使用和丢弃按该队友的药水栏结算。

## 当前限制

- 未配置的队友默认使用铁甲战士。完整的存档续玩和部分特殊事件仍在开发中。试玩请从新局开始。
- v0.114.0 的四人局手牌、第一和第二幕 Boss 换幕，以及原版单人换幕有隔离测试记录。其他游戏版本和多 Mod 组合尚待验证。
- 反馈问题时，请注明游戏版本、RitsuLib 版本、房间、正在操作的角色及复现步骤。提供日志时，优先截取 `[WakuuMate]` 相关段落并遮去账号标识与本机路径。

## 从源码构建

Mod 的 C# 源码在 [demo/](demo/)，入口为 [Entry.cs](demo/Entry.cs)。构建步骤见[构建与打包说明](demo/README.md)。版本变更见 [CHANGELOG](CHANGELOG.md)。

## 致谢

单机多人思路参考 [liwenhao0427/STS2_DualRoleAdventure](https://github.com/liwenhao0427/STS2_DualRoleAdventure) 与 [GuyGinat 的 fork](https://github.com/GuyGinat/STS2_DualRoleAdventure)。设置页和配置持久化由 [RitsuLib](https://github.com/BAKAOLC/STS2-RitsuLib) 提供。
