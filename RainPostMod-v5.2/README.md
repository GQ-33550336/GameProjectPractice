# 雨停前剧情换装 Mod v5.2 源码

对应 Release：<https://github.com/GQ-33550336/GameProjectPractice/releases/tag/rainpost-mod-v5.2>

完整可运行包约 200MB，通过 GitHub Release 下载：<https://github.com/GQ-33550336/GameProjectPractice/releases/tag/rainpost-mod-v5.2>

分支内的下载说明见 [`release/DOWNLOAD.md`](release/DOWNLOAD.md)。

完整包 SHA256：

```text
DDFD70146CD93370C7C3DA8E027C2AD60957E7CF379238B0B857921035155E1C
```

## 目录结构

```text
RainPostMod-v5.2/
├─ src/RainPostTweaks.cs          # BepInEx + Harmony 插件源码
├─ build.ps1                      # 编译脚本（需按本地游戏目录调整）
├─ scripts/                       # 原始编译参数和无界面回归测试脚本
├─ plugins/
│  ├─ RainPostTweaks.dll          # 已编译插件
│  ├─ RainPostArt/26.png ... 30.png
│  └─ RainPostChibi/0.png ... 9.png
└─ release/DOWNLOAD.md            # 完整游戏修改版 Release 下载说明
```

## 运行安装

1. 解压完整包到**纯英文外层路径**，例如 `D:\RainPostMod`。
2. 运行 `雨停前.exe`。
3. 也可以只把以下内容覆盖到已有游戏目录的 `BepInEx/plugins/`：
   - `RainPostTweaks.dll`
   - `RainPostArt/`
   - `RainPostChibi/`

## 从源码编译

需要：

- Windows 游戏构建对应的 `雨停前_Data/Managed/` 程序集；
- `BepInEx/core/` 中的 BepInEx 5 与 Harmony 程序集；
- .NET 运行时和 Roslyn `csc.dll`，或自行使用 .NET SDK / Visual Studio 建立类库工程。

在 PowerShell 中执行：

```powershell
.\build.ps1 `
  -GameRoot 'D:\path\to\雨停前-剧情换装试玩版' `
  -CscDll 'D:\path\to\roslyn-4.8.0\tasks\netcore\bincore\csc.dll'
```

也可以设置环境变量：

```powershell
$env:RAINPOST_GAME_ROOT = 'D:\path\to\雨停前-剧情换装试玩版'
$env:RAINPOST_CSC_DLL = 'D:\path\to\csc.dll'
.\build.ps1
```

编译产物默认输出到 `plugins/RainPostTweaks.dll`。

## 无界面回归测试

```powershell
.\scripts\headless-direct.ps1 `
  -Managed 'D:\path\to\雨停前-剧情换装试玩版\雨停前_Data\Managed' `
  -Plugin '.\plugins\RainPostTweaks.dll'
```

测试覆盖三角色招募池、新增卡牌奖励过滤和商店行动力费用文案。

## 修改 Q 版资源

替换 `plugins/RainPostChibi/{时装ID}.png` 后重启游戏即可。图片建议使用：

- 1536×1536 PNG；
- 透明背景；
- 清除发丝、飘带包围的封闭白底，而不只是处理图片边缘连通区域。

当前时装 ID 映射：

| ID | 角色 | 时装 |
|---:|---|---|
| 0 | 白栞 | gala |
| 1 | 夏弥 | rider |
| 2 | 弥生 | rehearsal |
| 3 | 白栞 | rain |
| 4 | 夏弥 | clerk |
| 5 | 弥生 | cafe |
| 6 | 白栞 | xmas |
| 7 | 夏弥 | xmas |
| 8 | 弥生 | xmas |
| 9 | 白栞 | sort |

未装备额外时装时，战斗界面继续使用游戏原版 P0/P1/P2 Q 版资源。
