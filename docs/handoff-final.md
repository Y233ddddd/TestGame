# 项目对接文档（塔防 Demo · 完成版）

> 生成时间：2026-12-24
> 状态：**M0–M4 全部完成 + 扩展功能，可完整通关一局**

---

## 一、项目是什么

2D 塔防游戏 demo，对标《王国保卫战》（Kingdom Rush）。学习练手项目，重点是吃透塔防实现，不追求商业级完整度。

- 平台：Windows 桌面，1280×720，正俯视（top-down）
- 占位图形：方块敌人、圆形塔、灰色路径带
- 核心玩法：建塔守路 → 敌人沿宽路面多列并排前进 → 塔攻击/溅射 → 杀敌掉钱 → 撑过 8 波胜利

---

## 二、完成状态

| 里程碑 | 内容 | git 提交 |
|---|---|---|
| M0 | 项目骨架 | `7d0f191` |
| M1 | 地图/路径/塔位 + 敌人移动 + 8 波生成 | `1f28fdc` |
| M2 | 3 种塔建造 + 攻击 + 子弹/炮弹 + 掉钱 | `45ff756`、`739886f` |
| M3 | HUD（金币/生命/波次）+ 塔升级 + 卖塔 | `a9a7843` |
| M4 | 胜负判定 + 逐波递增 + 每波奖励 + 点击敌人看血 | `9e88f07` |
| 扩展 | 宽路面 3 车道敌人并排 + 清理日志 | `8720cd4` |
| 收尾 | .gitignore 忽略 .ssh 私钥 | `cb167b9` |

**当前可玩功能**：建塔（箭塔/炮塔/法师）→ 升级 3 级 → 卖塔返 70% → 点敌人看实时血量 → 逐波变强 → 撑过 8 波胜利 / 漏怪 20 只失败。

---

## 三、技术栈与开发环境（关键）

- 引擎：**Godot 4.8 stable mono（.NET 版）**，路径 `E:\下载\Godot_v4.8-stable_mono_win64\`
  - headless 验证用 `Godot_v4.8-stable_mono_win64_console.exe`（带 console 的）
- 语言：C#，`net10.0`（**必须 .NET 10，不是 8**，本机已装 10.0.116）
- 项目根：`E:\AI_TF_TestGame\tower-defense\`；git 仓库根：`E:\AI_TF_TestGame\`

### 离线构建（sandbox 连不上外网，必须这样构建）

```powershell
$env:DOTNET_CLI_HOME = 'E:\AI_TF_TestGame\.dotnet-home'
$env:NUGET_PACKAGES = 'E:\AI_TF_TestGame\.nuget-packages'
dotnet build 'E:\AI_TF_TestGame\tower-defense\TowerDefense.csproj' -c Debug
```

`NuGet.config` 已指向 Godot 自带包源 `E:/下载/Godot_v4.8-stable_mono_win64/GodotSharp/Tools/nupkgs`，不用联网。

### headless 运行（验证用）

```powershell
$env:APPDATA = 'E:\AI_TF_TestGame\.godot-userdata'
& 'E:\下载\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe' --headless --fixed-fps 60 --path 'E:\AI_TF_TestGame\tower-defense' --quit-after 15000 -- --test-autobuild 2>&1
```

**测试桩参数**（`--` 后面的用户参数）：
- `--test-autobuild`：自动建满 10 座满级塔，验证胜利分支（金币 2034）
- `--test-fail`：不建塔，验证失败分支（生命归零，金币 300）
- `--test-upgrade`：建塔→升级→卖塔，验证金币序列 200→140→100→40→152

启动时 `ERROR: Failed to read the root certificate store` 是 sandbox 限制证书 API 的无害告警，可忽略。

---

## 四、代码结构

### 脚本（`tower-defense/scripts/`，11 个）

| 文件 | 职责 |
|---|---|
| `GameManager.cs` | 总控：金币/生命/胜负判定、建塔/升级/卖塔、点击塔位与敌人、存活计数 |
| `WaveManager.cs` | 8 波调度、逐波递增（血量×1.18/速度+2/掉落+2）、每波奖励信号 |
| `Path.cs` | 地图：蛇形路径点、10 个塔位、车道常量（LaneCount=3/LaneWidth=30）、路径绘制 |
| `Enemy.cs` | 敌人：沿车道偏移路径走、受击掉血、死亡掉钱、漏怪、选中高亮 |
| `Tower.cs` | 塔：3 类型、索敌攻击、3 级升级（只升伤害）、累计投入 |
| `TowerSlot.cs` | 塔位：建塔、卖塔（返累计投入 70%） |
| `Projectile.cs` | 子弹/炮弹：飞行命中、炮塔范围溅射（半径 70） |
| `BuildPanel.cs` | 建塔面板（3 种塔按钮） |
| `TowerPanel.cs` | 升级/卖塔面板 |
| `HUD.cs` | 金币/生命/波次三行显示 |
| `EnemyInfoPanel.cs` | 底部敌人血量面板（实时刷新） |

### 场景（`tower-defense/scenes/`，6 个）

`main.tscn`（主场景）、`map.tscn`、`enemy.tscn`、`tower.tscn`、`projectile.tscn`、`hud.tscn`

---

## 五、玩法与数值速查

**塔**（3 级线性升级，升级只提升伤害）：

| 塔 | 造价 | 伤害 L1→L2→L3 | 攻速 | 射程 | 特点 |
|---|---|---|---|---|---|
| 箭塔 | 60（升 40/60） | 20→35→55 | 0.5s | 180 | 单体高射速 |
| 炮塔 | 100（升 60/90） | 35→60→90 | 1.5s | 160 | 范围溅射 70px |
| 法师 | 80（升 50/80） | 40→70→110 | 1.0s | 220 | 高伤远射程 |

**敌人**：波 1 血量 80 / 速度 60 / 掉落 10；每波 血量×1.18、速度+2、掉落+2（第 8 波约 255/74/24）。

**经济与胜负**：初始金币 200、生命 20；杀怪掉钱 + 每波通关奖励 +20；卖塔返 70%；漏 1 只扣 1 命，扣光失败，撑过 8 波胜利。

**车道**：路面宽 100px，3 车道（车道间距 30px），敌人随机走一列并排前进。

---

## 六、架构要点（接手改代码前必读）

1. **信号解耦**：`Enemy.Died/Leaked`、`WaveManager.EnemySpawned/WaveStarted/WaveCompleted`、`GameManager.GoldChanged/LivesChanged`、面板的点击信号，GameManager 是中枢。
2. **塔索敌**：`GetTree().GetNodesInGroup("enemies")` 遍历，用 `GlobalPosition` 距离判断（所有节点统一全局坐标）。
3. **点击机制**：不用 Area2D 物理拾取（M2 踩过坑），改用 `GameManager._UnhandledInput` 用鼠标世界坐标算距离命中——塔位优先，其次敌人，空白取消。
4. **多车道**：`Enemy.BuildLanePath()` 按段法向量 `(-d.Y, d.X)` 偏移路径点，偏移量 = 车道偏移 × 30。
5. **敌人死亡/漏怪用闭包连接信号**（`enemy.Died += gold => OnEnemyDied(enemy, gold)`），确保能拿到敌人引用清空选中（修过悬空引用崩溃 bug）。

---

## 七、注意事项 / 已知坑

1. **.NET 版本**：csproj 必须 `net10.0`，别改回 `net8.0`。
2. **构建环境变量**：`DOTNET_CLI_HOME`/`NUGET_PACKAGES`/`APPDATA` 三个必须重定向到工作区，否则 sandbox 拒绝写系统目录。
3. **headless 无渲染**：截不了图，画面效果靠用户在 Godot 编辑器里跑（视觉验收由用户拍板）。
4. **push 需要更宽权限**：git 内部用 MSYS sh 调 ssh，sh 在 sandbox 下建不了信号管道（Win32 error 5），所以 `git push` 需在 danger-full-access 模式下执行。
5. **删除走三步**：复审→预演→先移动再删除（见根目录 AGENTS.md）。
6. **日志不入库**：`*.log` 已在 .gitignore；`.ssh/` 私钥也已忽略，别删 `E:\AI_TF_TestGame\.ssh\id_ed25519`。

---

## 八、GitHub 与 SSH

- 仓库：`https://github.com/Y233ddddd/TestGame`（SSH remote：`git@github.com:Y233ddddd/TestGame.git`，master 分支）
- SSH 私钥：`E:\AI_TF_TestGame\.ssh\id_ed25519`（勿外传、勿删除）
- SSH 配置：`E:\AI_TF_TestGame\.ssh\config`（走本地代理 26561 + 指定私钥）
- git 已配 `core.sshCommand` 指向该 config，以后 push 用 `git push` 即可（需 danger-full-access）

---

## 九、后续可选扩展（决策文档里预留，未做）

- 手动开波按钮、暂停、2x 加速
- 更多敌人种类（快速/肉盾/飞行）
- 兵营（近战拦截塔）
- 正式美术资源替换占位图形
- 平衡调优（炮塔射程 160 对最外侧车道略勉强，测试员建议可上调到 175~180）
