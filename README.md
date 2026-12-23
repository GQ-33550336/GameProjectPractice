# 雨停前请签收 · v0.3

汐见市的最后一班邮差，每轮只能签收三件包裹中的一件。根据清单和邮戳找出黑信，决定交给谁，再用剩余行动力出牌。

## 星夜界面分支

仓库中的 RainPost-Windows-v0.3.zip 是旧版。新版请使用星夜试玩包，或按下列步骤构建。

1. 将 Gui_Starry_Night_PNG_Ver.zip 和 Anime_VN_Backgrounds_FREE_Sample_Pack.zip 放在工程的上一级目录。
2. 在项目根目录运行 `python Tools/import_starry.py`，也可以在命令末尾传入两个压缩包所在目录。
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

### 架构与分工

- **入口**　保留 Midnight 场景原有的 RainGame 组件和三张立绘引用。它组装服务、采集按键、驱动每帧更新。UIManager 订阅 GameManager.ScreenChanged，按状态选择已注册的页面。
- **表现层**　PostViews、FightView、SortingPanel、PostalVanPanel 生成布局，Ink 在运行时创建 UGUI Canvas、复用 Image、RawImage 和 TextMeshProUGUI。逻辑画布 1600×900，按比例适配，点击使用相同的坐标换算。界面通过 Queue 交给下一帧执行流程命令。BattlePresenter 管理出牌与签收的选择状态。
- **规则层**　Combat 管理单场战斗、查验、抽牌、签收和首领阶段。CardEffects 根据配置执行效果。MapManager 处理进入关卡与支线结算，EventManager 统一选择预览与实际收益。MiniGameManager 根据路线创建 IMiniGame，SortingGame 与 PostalVanGame 共享时钟和计分基础设施。
- **数据层**　Run 为一局状态。修改时复制快照，DataManager 完成校验、JSON 序列化和保存，成功后再发布状态。ISaveRepository 的 SQLite 实现是 PostStore。保留 v3 数据库、键名、版本和节点恢复方式。PostAudio 实现 IAudioService。

### 扩展卡牌与支线

1. 在 Unity Inspector 打开 Assets/Resources/GameConfig.asset。添加卡牌时使用新的正整数 ID，设置名称、描述、费用和 reward，按顺序填写 effects。在 Assets/Resources/Cards 放置对应编号的 PNG。保留既有卡牌 ID、敌人、道具、事件顺序，以免旧档指向错误内容。
2. 例如「暴雨速递」设为 2 费，先执行 Damage 10，再执行 Shield 4，致命后停止。现有策略可组合使用。新效果通过 CardEffects.Register 在安装配置前注册。新目标类型或专用交互需要配套修改 BattlePresenter 和界面。
3. 新增小游戏需实现 IMiniGame，注册 MiniGameManager 工厂及 UIManager.RegisterMini 画面，再在地图提供入口和操作说明。现有故事固定五站，两条支线，三选一道具；调整站数还需迁移流程和存档。
4. 逻辑测试在 Assets/Scripts/CombatTests.cs 和 Tests/RegressionTests.cs。测试卡 101 只在测试期间加入配置。测试用的临时存档与玩家进度分开。

### 构建与验证

使用 Unity 的命令行参数 `-batchmode -nographics -quit -projectPath <工程目录> -executeMethod DeliveryBuild.Smoke` 生成测试版。先把环境变量 RAINPOST_OUTPUT 设到独立的测试输出目录。运行其中的 RainPost.exe 会在后台跑两条支线、写入截图并退出。检查 Player.log 中的 Combat OK、REGRESSION_OK 和 SMOKE_OK。流程脚本读取隐藏包裹答案并推进时间，只验证可达性，无法衡量真实玩家胜率。

正式版清除 RAINPOST_OUTPUT 后通过菜单 Build Windows x64 构建，或用相同命令改为 DeliveryBuild.Build。发布前确认产物没有 RAINPOST_TESTS。角色来自本仓库，摄影、卡面、字体、音效和 TextMesh Pro 相关说明见 Notices。
