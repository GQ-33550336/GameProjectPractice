# 雨停前请签收 · v0.4

汐见市的最后一班邮差，每轮只能签收三件包裹中的一件。根据清单和邮戳找出黑信，决定交给谁，再用剩余行动力出牌。

## 全战斗人物居中版

[下载人物居中版 Windows x64 试玩包](https://github.com/GQ-33550336/GameProjectPractice/raw/refs/heads/main/RainPost-Centered-Windows.zip)，完整解压后运行 RainPost.exe。普通 v0.4 包不含此次调整。打开八站新局，到无人车站之后进入倒影街区。按 P 或点击「待签收」展开包裹，选中查验牌也会自动展开。签收后面板收起，仍可出牌，按空格结束回合。倒影街区左侧显示当前效果和下一轮预告。

深夜花店、雨夜咖啡馆和倒影街区使用独立的新版插画，统一参考本项目白栞的角色立绘。

本次将 codex/companions-random-map 分支 f58767f 的战斗布局、包裹面板、出牌及命中表现适配到夏弥、失控验票机、雨中的另一个我和弥生四场战斗。成功出牌时，卡牌从手牌中飞到中央，燃成光点飞向目标。查验牌在确认包裹后播放动效。保留八站版战斗数据和存档。

## 新版试玩

[下载 Windows x64 八站版](RainPost-Windows-v0.4.zip)，完整解压后运行 RainPost.exe。选「开始投递」体验新增站点。已有 v0.3 存档选择「继续」仍沿用原来的五站流程，通关记录保留。开始新局会替换未完成的投递。请勿用旧版载入八站存档。

1. 便利店胜利获得 3 枚邮票，街角事件结束另得 2 枚。深夜花店出售三张随机卡、花草药包、勿忘我花符，或可移除一张牌。花符在此后每场战斗前两轮各加 2 盾。库存和购买随进度保存，离店后无法返回。
2. 分拣或邮车支线结束后，依次挑战无人车站和倒影街区。倒影有 48 点生命，基础攻击 6。每轮只记录最后成功打出的牌。伤害变成下轮追加攻击，防御变成下轮护盾，查验使下轮邮戳模糊一轮。用抽牌或治疗收尾可以避免反噬。
3. 雨夜咖啡馆每局选一次。热可可恢复 15 点生命，整理邮包只强化所选牌的一张副本，报纸额外公开剧场首轮的一件包裹。听完店长的故事并收下信可恢复 5 点生命，同时改变最终对白。
4. 最后一站是雨幕剧场。牌组页标明花符和强化效果，战斗中悬停带加号的牌查看加成。

## 星夜界面与三层架构

[旧版扇形手牌试玩包](RainPost-Windows-v0.3-Fan.zip)。本包使用仓库自带场景和控件，保留旧版 RainPost-Windows-v0.3.zip 供对照。

战斗中从底部扇形手牌选择一张。鼠标悬停可抬起并查看牌名、费用、效果和使用条件，点击出牌。查验牌需要再点包裹，右键可取消。战后选牌也支持悬停查看。

如需使用额外的星夜美术资源，可按以下步骤自行构建。

1. 将 Gui_Starry_Night_PNG_Ver.zip 和 Anime_VN_Backgrounds_FREE_Sample_Pack.zip 放在工程的上一级目录。
2. 在项目根目录运行 `python Tools/import_starry.py`，也可以在命令末尾传入两个压缩包所在目录，例如 `python Tools/import_starry.py ../素材`。
3. 打开 Unity 并等待导入完成，再运行或构建。LocalArt 原图不进入 Git，缺少资源时使用工程自带背景和基础控件。作者信息见 Notices/Starry.txt。

主菜单按 H 打开投递记录。主菜单与战斗按 F1 查看指南。地图、街角事件及战斗按 B 查看牌组。

## 试玩

Windows 10 / 11 x64。完整解压 Windows 试玩压缩包，双击 RainPost.exe。保留同目录下的数据文件夹和 DLL。

- 鼠标点击手牌或包裹。先点查验牌或查验券，再点未知包裹，右键取消选择。
- 教学首轮，1 号带医院邮戳，排除黑信。将 2 或 3 号转交夏弥，打出两张「加急投递」和一张「防水包装」，结束回合后生命应为 47，对手剩 12。
- 空格结束回合，Esc 暂停，M 静音，Alt + Enter 切换全屏。
- 从便利店经随机事件和花店抵达岔路。分拣中心用 A / S / D，邮车用 A / D 或左右键。支线持续 30 秒，之后经无人车站、倒影街区和咖啡馆前往雨幕剧场。
- 自动存档保存在 %USERPROFILE%\AppData\LocalLow\Shiomii\雨停前请签收\delivery-v3.sqlite。中途退出可从当前节点开头继续，战斗和小游戏会重新开始。

## 工程

用 Unity 2022.3.62f3c1 打开根目录，加载 Assets/Midnight.unity。菜单 Rain Post → Build Windows x64 输出到 Build/Windows。存档依赖 Windows 自带的 winsqlite3.dll。

### 三层架构与分工

入口 `Assets/Scripts/RainGame.cs` 留在 Unity 默认程序集，保留 Midnight 场景组件、立绘引用和存档路径。它负责组装服务、读取按键、调用 Tick 和 Render。三层各有独立的 asmdef。表示层可以调用业务和数据，业务层只引用数据层，数据层不引用上层程序集。

| 课堂模块 | 工程目录 | 职责 |
| --- | --- | --- |
| 表示层 · 场景和界面 | Presentation | PostViews 绘制背景、立绘和通栏，UIManager 注册和切换各 Panel，Ink 复用 UGUI 和 TMP 控件，PostAudio 实现音频服务 |
| 业务层 · 场景和 UI 业务 | Business/Core | SceneManager 将 v3 进度映射到单场景内的逻辑页面，MapPresenter 判断路线，PagePresenter 处理翻页、对白和选牌 |
| 业务层 · 游戏和时间控制 | Business | GameManager 协调流程，TimeManager 统一暂停、用时、提示和结算延迟，小游戏按有效时间处理倒计时和判定。BattleManager 处理战斗创建、结算和奖励，Combat 执行回合规则，BattlePresenter 处理选择和签收 |
| 数据层 · 场景和 UI 数据 | Data | SceneData 保存站点文案与图标，GameConfig、Catalog 保存内容配置，UIState 保存页面、弹窗和交互状态 |
| 数据层 · 运行状态和存档 | Data | GameState 保存当前 Run，BattleState 保存单场战斗状态，DataManager 校验并序列化，PostStore 实现 ISaveRepository，沿用 SQLite v3 数据库 |

**一次出发的调用与通知**

1. MapPanel 点击出发，下一帧 GameManager.GoOut 调用 MapManager.Enter 创建副本。
2. DataManager.Save 调用 PostStore 保存。失败时保留当前进度并打开错误弹窗，重试使用原来的副本和版本号。
3. 成功后 GameState 发布快照并触发 Changed。业务层解析下一站，准备好战斗或小游戏对象，再由 UIState 触发 ScreenChanged。UIManager 订阅此事件切换绘制函数。OverlayChanged 通知弹窗变化。
4. 上层可直接读取状态绘制每帧内容。下层通过事件向上通知，数据层不持有页面、管理器或 Presenter。Run 仍为兼容 v3 的可序列化对象，修改进度要先 Copy。业务程序集通过 InternalsVisibleTo 写入受限状态，界面只能读取这些属性。

### 扩展卡牌与支线

1. 在 Unity Inspector 打开 Assets/Resources/GameConfig.asset。添加卡牌时使用新的正整数 ID，设置名称、描述、费用和 reward，按顺序填写 effects。在 Assets/Resources/PostalCards 放置对应编号的竖版 PNG。保留既有卡牌 ID、敌人、道具、事件顺序，以免旧档指向错误内容。
2. 例如「暴雨速递」设为 2 费，先执行 Damage 10，再执行 Shield 4，致命后停止。现有策略可组合使用。新效果通过 CardEffects.Register 在安装配置前注册。新目标类型或专用交互需要配套修改 BattlePresenter 和界面。
3. 新增小游戏需实现 IMiniGame，注册 MiniGameManager 工厂及 UIManager.RegisterMini 画面，再在地图提供入口和操作说明。现有故事固定五站，两条支线，三选一道具；调整站数还需迁移流程和存档。
4. 逻辑测试在 Assets/Scripts 下的 Business/CombatTests.cs、Tests/RegressionTests.cs 和 Tests/LayerTests.cs。测试卡 101 只在测试期间加入配置。测试用的临时存档与玩家进度分开。

### 构建与验证

使用 Unity 的命令行参数 `-batchmode -nographics -quit -projectPath <工程目录> -executeMethod DeliveryBuild.Smoke` 生成测试版。先把环境变量 RAINPOST_OUTPUT 设到独立的测试输出目录。运行其中的 RainPost.exe 会在后台跑两条支线、写入截图并退出。检查 Player.log 中的 Combat OK、LAYERS_OK、REGRESSION_OK、FAN_OK、NIGHT_OK 和 SMOKE_OK。流程脚本读取隐藏包裹答案并推进时间，只验证可达性，无法衡量真实玩家胜率。

正式版清除 RAINPOST_OUTPUT 后通过菜单 Build Windows x64 构建，或用相同命令改为 DeliveryBuild.Build。发布前确认产物没有 RAINPOST_TESTS。角色来自本仓库，摄影、卡面、字体、音效和 TextMesh Pro 相关说明见 Notices。
