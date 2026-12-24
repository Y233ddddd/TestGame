# 主菜单（开始游戏界面）实现计划

> 创建：2026-12-24
> 状态：已拍板，施工中

## 范围（本轮）

- 游戏启动先显示「主菜单」，点「开始游戏」才进入战场（原 `main.tscn`）。
- 主菜单内容：标题 + 开始游戏 + 退出游戏 + 设置(音量) + 操作说明。
- 视觉：末日丧尸废土冷峻风（冷灰黑背景 #14161a + 辐射绿标题 #8dff3d + 冷灰圆角按钮，退出键血红 #b0302a），纯程序化颜色/主题，暂不上正式美术资源（主题详见 `docs/plan-zombie-theme.md`）。
- 本轮不做：暂停菜单、结算画面「再来一局 / 回主菜单」按钮（留后续轮次）。

## 技术方案

- 新场景 `scenes/main_menu.tscn`（Control 全屏），脚本 `scripts/MainMenu.cs`。
- 点开始 → `GetTree().ChangeSceneToFile("res://scenes/main.tscn")`，战斗逻辑一行不改。
- 退出 → `GetTree().Quit()`。
- 音量：HSlider 调 `AudioServer` 主总线音量（`SetBusVolumeDb` + `LinearToDb`），持久化到 `user://settings.cfg`（ConfigFile，读写均容错）。
- 操作说明：弹窗显示玩法说明文字。
- `project.godot` 主场景由 `main.tscn` 改为 `main_menu.tscn`。

## headless 验证

- 主菜单加载 + 切换链路：`--path tower-defense --quit-after 3000 -- --test-start`（主菜单就绪 → 自动切战场 → GameManager 启动）。
- 原有测试桩：因主场景已改为主菜单，需显式指定 `res://scenes/main.tscn` 运行。

## 验收

- 编译通过（dotnet build）。
- headless 日志：主菜单就绪 → 切战场 → GameManager 启动链路正常，无报错。
- 视觉（配色/字号/布局）由用户在 Godot 编辑器运行验收。
