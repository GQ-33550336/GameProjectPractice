# 雨停前请签收 · v0.3

汐见市的最后一班邮差，每轮只能签收三件包裹中的一件。根据清单和邮戳找出黑信，决定交给谁，再用剩余行动力出牌。

## 试玩

Windows 10 / 11 x64。解压完整的 RainPost-Windows-v0.3.zip，双击 RainPost.exe。保留同目录下的数据文件夹和 DLL。

- 鼠标点击手牌或包裹。先点查验牌或查验券，再点未知包裹，右键取消选择。
- 教学首轮，1 号带医院邮戳，排除黑信。将 2 或 3 号转交夏弥，打出两张「加急投递」和一张「防水包装」，结束回合后生命应为 47，对手剩 12。
- 空格结束回合，Esc 暂停，M 静音，Alt + Enter 切换全屏。
- 从便利店经随机事件抵达岔路。分拣中心用 A / S / D，邮车用 A / D 或左右键。支线持续 30 秒，之后前往无人车站和雨幕剧场。
- 自动存档保存在 %USERPROFILE%\AppData\LocalLow\Shiomii\雨停前请签收\delivery-v3.sqlite。中途退出可从当前节点开头继续，战斗和小游戏会重新开始。

## 工程

用 Unity 2022.3.62f3c1 打开根目录，加载 Assets/Midnight.unity。菜单 Rain Post → Build Windows x64 输出到 Build/Windows。存档依赖 Windows 自带的 winsqlite3.dll。

- Assets/Scripts/Combat.cs 实现战斗、线索、卡牌和道具。CombatTests.Run() 在编辑器程序集可用。
- RainGame.cs 负责流程，PostStore.cs 负责存档，SideGame.cs 负责两种支线。
- DeliveryBuild.Smoke 可单独构建带 RAINPOST_TESTS 的测试版。测试使用临时数据库和固定种子，直接读取包裹答案以覆盖两条通关路径。它不衡量实际玩家胜率。
- 角色来自本仓库。场景采用网络摄影，卡面采用图标式插画。素材出处和授权说明见 Notices。
