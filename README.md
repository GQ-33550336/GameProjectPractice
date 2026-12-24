# 雨停前请签收 · 剧情与挑战

首页点击白栞或手里的信封，她会眨眼、微笑并抬手递信。大立绘的表情、呼吸和衣发摆动由 PortraitDirector 与 PortraitPose 控制，暂停时同步停下。夏弥与弥生在战斗中也会随出招、受击变换表情。

新地图只显示站点图标。按 F1 或点击「地图图鉴」查看九种站点说明，可切换至「战斗指南」。首页与战斗中的 F1 默认先显示战斗指南。

## 路线与同行伙伴

- 选择「新的游戏」进入模式选择。剧情模式共 8 层，第 3 层在小游戏与奖励之间选择，第 6 层在小游戏与战斗之间选择。其余站点为单线。
- 第 2 关战胜夏弥，她会在本局加入。打开地图右下角的「伙伴与行囊」，选好角色后点击「设为同行伙伴」。
- 第 8 关战胜弥生，再完成最后一次签收，夏弥、弥生和挑战模式会在本机永久解锁。后续剧情与挑战从第一层就能切换三位伙伴。
- 挑战模式沿用 16 层随机地图。第 6、11 层的伙伴招募点改为普通战斗与精英战斗，第 16 层挑战雨幕处刑者。

## 继续与覆盖

「继续上一次的游戏」读取唯一的进度位。原有 v3 五站流程和 v4 夜邮路线可继续游玩，通关旧路线不会解锁挑战模式。

新游戏先在内存中运行。按 Esc 选择「返回主菜单」或关闭游戏窗口时，选择「保留进度」或「保留并覆盖」才会写入进度位。「不保留」会放弃本局并保留原存档。取消可回到游戏。未确认保留前，进程崩溃或被强行结束会丢失新局进度。

继续旧局后，路线、商店交易、奖励和伙伴切换等会自动保存。未完成的战斗或小游戏从本关入口重开。继续的游戏结算后清空进度位，新游戏直接结算则保留原进度。投递记录和永久解锁独立于进度位。

## 地图说明

- 雨幕仅露出当前层与后续四层，每前进一层揭开下一段路线，选择当前层亮起的站点，再点出发。
- 挑战模式第 4、9、13 层设有商店节点，需提前选择连通路线。悬停看详情，点击购买。消耗品最多携带三件，战斗中点击左侧对应名称使用。放大镜查验第一件未知包裹，修正液移除手中第一张异常牌。遗物自动生效，按 B 查看。
- 临时异常邮件仅影响本次战斗。事件得到的诅咒保留在牌组中，可在电话亭或商店移除。整理后至少保留五张牌。
- 地图和交易逻辑在 Business/Core/NightRoute.cs，伙伴、道具与异常邮件规则在 Business/Battle/NightCombat.cs，进度和内容表在 Data/NightData.cs。小游戏在 MiniGameManager 注册后进入抽取池，还需注册对应界面并提供玩法说明。
- 测试版使用临时 SQLite 文件。NIGHT_ROUTE_OK 检查 128 个地图种子和一局预设装备的通关流程。NIGHT_SHOP_OK 检查购买、读档和重复购买。预设装备仅用于流程验证。

以下为此前版本说明。

## 敌人受击与车站验票机

攻击牌光点抵达时敌人后仰、闪光并显示实际伤害。护盾吸收和破盾分别显示，双份快件分两次反馈。黑信转交也会触发受击。战斗结算仍由 Combat 执行，表现层只订阅命中事件。验票机使用 Resources/Inspector.png，激光起点跟随红色镜头的位置变化。测试日志 REACTION_OK 覆盖转交黑信、护盾、连击及无伤害操作。

## 敌方攻击演出

签收后按空格或点击结束回合。夏弥使用水刃，验票机锁定后发射激光，弥生使用飞信邮戳，第二阶段改为红色。攻击中可以按 Esc 暂停。命中时显示实际损失的生命和护盾抵挡量，收招后再补手牌。

业务层 EnemyStrike 使用可暂停的游戏时钟，命中与发牌共用 Combat 的原有规则。表现层 StrikeView、EnemyStrike.shader 和 PostAudio 负责视觉与声音。测试版日志 STRIKE_OK 覆盖暂停、防重复结算、格挡与致命伤害。测试版设置环境变量 RAINPOST_PREVIEW=1 时额外输出四段连续实机帧和对应的 24 kHz 单声道浮点音效。

## 战斗界面 · 灰烬投递

右侧信封或 P 键展开、收起邮件包裹。选中查验牌后面板自动展开，点未公开的包裹完成查验，右键取消。点击包裹后选择自己签收或转交，签收完成会收起面板。空格结束回合。左侧显示清单、线索和我方状态。

成功出牌后，卡面移动到中央并化为灰烬。金色光点飞向受击对手，蓝色光点飞向我方状态栏。表现层订阅 BattlePresenter.CardPlayed，动画跟随游戏时钟暂停，不延迟结算。测试日志增加 EMBER_OK。下方旧版试玩包不包含本次战斗界面修改。

汐见市的最后一班邮差，每轮只能签收三件包裹中的一件。根据清单和邮戳找出黑信，决定交给谁，再用剩余行动力出牌。

## 星夜界面与三层架构

[下载扇形手牌试玩版](RainPost-Windows-v0.3-Fan.zip)。本包使用仓库自带场景和控件，保留旧版 RainPost-Windows-v0.3.zip 供对照。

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
- 从便利店经随机事件抵达岔路。分拣中心用 A / S / D，邮车用 A / D 或左右键。支线持续 30 秒，之后前往无人车站和雨幕剧场。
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

使用 Unity 的命令行参数 `-batchmode -nographics -quit -projectPath <工程目录> -executeMethod DeliveryBuild.Smoke` 生成测试版。先把环境变量 RAINPOST_OUTPUT 设到独立的测试输出目录。运行其中的 RainPost.exe 会在后台跑两条支线、写入截图并退出。检查 Player.log 中的 Combat OK、LAYERS_OK、REGRESSION_OK、FAN_OK 和 SMOKE_OK。流程脚本读取隐藏包裹答案并推进时间，只验证可达性，无法衡量真实玩家胜率。

正式版清除 RAINPOST_OUTPUT 后通过菜单 Build Windows x64 构建，或用相同命令改为 DeliveryBuild.Build。发布前确认产物没有 RAINPOST_TESTS。角色来自本仓库，摄影、卡面、字体、音效和 TextMesh Pro 相关说明见 Notices。
