# 项目交接报告（Handoff）

> 生成时间：2026-12-24
> 接手的 agent：请先读完本文件 + `docs/decisions-tower-defense.md` + 根目录 `AGENTS.md`，再动手做任何事。

## 一、项目是什么

2D 塔防游戏，对标《王国保卫战》（Kingdom Rush）。目标：学习塔防实现（用户会 C#、从没用过 Godot），做一个能完整通关一局的核心循环 demo，不追求商业级完整度。平台 Windows 桌面，1280×720，正俯视（top-down），占位图形（方块敌人、圆形塔、灰色路径带）。

## 二、技术栈与开发环境（关键，必读）

- 引擎：**Godot 4.8 stable mono（.NET 版）**，路径 `E:\下载\Godot_v4.8-stable_mono_win64\`
  - headless 验证用 `Godot_v4.8-stable_mono_win64_console.exe`（不要用不带 console 的）
- 语言：C#，TargetFramework **net10.0**
- **.NET 版本必须是 .NET 10**（Godot 4.8 要求 net10.0，不是 .NET 8！）。本机已装 10.0.116（与 8.0.300 并存）。
- 项目根：`E:\AI_TF_TestGame\tower-defense\`；工作区根：`E:\AI_TF_TestGame\`

### 离线构建（sandbox 连不上外网，必须这样构建）
1. `tower-defense/NuGet.config` 已指向 Godot 自带包源 `E:/下载/Godot_v4.8-stable_mono_win64/GodotSharp/Tools/nupkgs`（不用联网下 NuGet）。
2. dotnet 配置与 NuGet 缓存重定向到工作区内（否则 dotnet 首次运行会写 `C:\Users\...\.dotnet` 被 sandbox 拒绝）：
   ```powershell
   $env:DOTNET_CLI_HOME = 'E:\AI_TF_TestGame\.dotnet-home'
   $env:NUGET_PACKAGES = 'E:\AI_TF_TestGame\.nuget-packages'
   ```
3. Godot 的 `user://` 重定向到工作区内（否则写 `%APPDATA%` 被 sandbox 拒绝）：
   ```powershell
   $env:APPDATA = 'E:\AI_TF_TestGame\.godot-userdata'
   ```

### 验证命令（M0/M1 都这样跑，M2 以后照用）
```powershell
# 编译
$env:DOTNET_CLI_HOME='E:\AI_TF_TestGame\.dotnet-home'; $env:NUGET_PACKAGES='E:\AI_TF_TestGame\.nuget-packages'
dotnet build 'E:\AI_TF_TestGame\tower-defense\TowerDefense.csproj' -c Debug

# headless 运行（固定 60fps，跑足帧数）
$env:APPDATA='E:\AI_TF_TestGame\.godot-userdata'
& 'E:\下载\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe' --headless --fixed-fps 60 --path 'E:\AI_TF_TestGame\tower-defense' --quit-after 20000 2>&1
```
启动时会有一条无关告警 `ERROR: Failed to read the root certificate store`（sandbox 限制 Windows 证书 API，游戏不联网、无关），可忽略。

## 三、当前进度

- ✅ **M0**：项目骨架（project.godot + main.tscn + GameManager.cs + TowerDefense.csproj + icon.svg + NuGet.config + .gitignore）
- ✅ **M1**：地图/路径/塔位 + 敌人沿路径移动 + 8 波生成
  - 文件：`Path.cs`（8 蛇形路径点 + 10 固定塔位 + _Draw 画占位图形）、`Enemy.cs`（沿路径匀速走、到终点 QueueFree）、`WaveManager.cs`（8 波）、`map.tscn`、`enemy.tscn`、`GameManager.cs`（统筹）、`main.tscn`
  - 波次数量：5/6/8/10/12/14/16/18；同波间隔 0.8s；波间间隔 4s
- ⏳ **M2（下一步）**：3 种塔建造 + 攻击 + 子弹/炮弹 + 敌人受击死亡掉钱
- ⏳ **M3**：金币 + 塔升级 + 卖塔 + HUD
- ⏳ **M4**：胜负判定（20 点生命）+ 平衡调优

git：已 init，本地提交。HEAD = `1f28fdc`（M1），M0 = `7d0f191`。**尚未 push 到 GitHub**（用户代理没开，连不上 `https://github.com/Y233ddddd/TestGame`；代理地址见 AGENTS.md 的 `http://127.0.0.1:xxxxx`，端口待用户补）。

## 四、设计决策（详见 docs/decisions-tower-defense.md，必读）

关键数值速查（完整表格见 decisions 文件）：
- **塔**：箭塔 造价60/升L2=40/升L3=60，伤害20→35→55，攻速0.5s，射程180，单体；炮塔 100/60/90，35→60→90，1.5s，160，范围溅射；法师 80/50/80，40→70→110，1.0s，220，高伤远射程。3 级线性升级。
- **敌人（普通）**：血量80 / 速度60 / 掉落10。逐波递增「血量×1.18、速度+2、掉落+2」**尚未实现**（M1 只做了数量波次，这块留 M2/M4）。
- **经济**：初始 200，每波通关奖励 +20，杀怪掉钱，卖塔返 70%。
- **胜负**：20 点生命，漏一个扣 1，撑过 8 波赢。
- **架构**：8 个类（GameManager / WaveManager / Path / Enemy / Tower / TowerSlot / Projectile / BuildPanel）+ 信号解耦。

## 五、团队分工

- **主策划（lead，本 agent）**：定方向、数值、评审整合各子代理产出。
- **程序员子代理**（DSH 原生 subagent，名字 `programmer`）：写代码，M0–M4 各里程碑，一个里程碑一交。
- 美术子代理 / UI 子代理 / 游戏测试子代理：M2/M3 之后按需开。

## 六、重要坑 / 教训（接手必读）

1. **.NET 版本**：Godot 4.8 要 .NET 10，csproj 写 `net10.0`，别写回 `net8.0`。
2. **sandbox 网络受限**：pwsh 连不上外网（nuget.org / github 都连不上）。构建走本地 nupkgs 离线源；GitHub push 需用户开代理。
3. **dotnet 首次运行**会写 `C:\Users\...\.dotnet`，必须 `DOTNET_CLI_HOME` 重定向，否则 sandbox 拒绝。
4. **headless 的 --fixed-fps 60**：delta 是 1/60（正常），但浮点累计有误差（240 帧可能略 < 4s）。验证时 `--quit-after` 给足帧数（如 20000）。
5. **波次计数 bug 教训**（M1 踩过、已修）：WaveManager 的 `_spawnedInWave` 每波开始必须归零，否则计数跨波累积、只生成 18 只而不是 89 只。
6. **headless 无渲染**：无法截图，画面效果靠用户在 Godot 编辑器里跑（视觉验收由用户拍板，见 AGENTS.md）。
7. **删除红线**：删除走三步（复审→预演→先移动再删除），见 AGENTS.md。
8. **交差按 prove-it 格式**：做了什么 / 测试命令与结果 / 截图路径 / 没验证到的。见 AGENTS.md。
9. **日志不入库**：`*.log` 已在根 .gitignore；诊断日志记得删。

## 七、M2 任务要点（下一步直接照这个派活）

给程序员子代理派 M2（只动 `tower-defense/` 内文件）：
- 新增 `Tower.cs`（索敌/攻击/升级，3 种塔数据）、`TowerSlot.cs`（塔位：可点击、可建塔）、`Projectile.cs`（子弹/炮弹飞行 + 命中）、`scenes/tower.tscn`、`scenes/projectile.tscn`
- 交互：点塔位 → 弹选塔面板（3 种塔）→ 放置；3 种塔攻击敌人；敌人受击扣血、死亡掉钱（`Enemy.DropGold` 字段已备好，结算到金币）
- 塔差异：箭塔单体高射速、炮塔范围溅射、法师高伤远射程
- 完成标准：headless 下塔能打死敌人、金币增加

## 八、待办 / 待确认

- GitHub push（等用户开代理、补代理端口）
- 逐波数值递增（血量×1.18 等）未做
- 塔位精确坐标已定（`Path.cs` 的 `TowerSlots` 10 个点）
- 美术占位（demo 用程序化图形；正式美术资源需求清单后续由美术子代理出）
