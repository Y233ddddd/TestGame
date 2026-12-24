# 参考项目调研（末日丧尸塔防）

> 调研日期：2026-12-24
> 目的：GitHub 上找同类开源项目，借鉴玩法 / 架构 / UI 思路。
> 备注：GitHub 直连超时，本次结论来自 web 检索到的项目 README 与摘要；源码级深挖可后续走代理补。

## 一、最贴合的项目（按相关度）

### 1. [yadin12690/zombiedefence](https://github.com/yadin12690/zombiedefence)（Godot 4.5）
2D 丧尸塔防，保护圣树免受无尽丧尸波。有独立 `zombie.gd` 管丧尸 AI 与行为。
- 借鉴：丧尸 AI / 行为、无尽波结构。

### 2. [Oshoaib06/zombie-tower-defense](https://github.com/Oshoaib06/zombie-tower-defense)（3D）
丧尸塔防，机制亮点多：
- 程序化地图：AI 地图代理 draft 60 张布局，按「长度 / 弯道 / 塔位 / 新颖度」评分，保留最优 5 张再优化。
- AUTO 自动波次、2x 加速。
- 快速丧尸死亡后 **Burst 分裂成 4 个快速丧尸**（逼玩家「远离门」击杀）。
- 道路箭头从绿色入口流向红色出口门（门显 HP）。
- 借鉴：分裂丧尸、波次自动化、程序化地图。

### 3. [ajiangny/assignment2-tower-defense](https://github.com/ajiangny/assignment2-tower-defense)
有完整丧尸种类表 + 波次分组结构（每组 = 类型 + 数量 + 生成间隔 + 开始延迟）。
- **Zombie King**：第 20 波 Boss，皇冠骷髅权杖、出场咆哮、抗 60% 减速、带 6 个 Revenant 护卫。
- 借鉴：波次「分组」结构、Boss 设计。

### 4. [martian7777/Tower-Defense](https://github.com/martian7777/Tower-Defense)（Godot 4.6 + GDScript）
模块化、数据驱动、解耦架构、component-based entities、自定义 Resource 定义、自动化测试覆盖。
- 借鉴：数据驱动架构（塔 / 敌人 / 波次配成 Resource）。

### 5. [Tower Defense Core Lite](https://godotengine.org/asset-library/asset/5557)（Godot Asset Library，MIT）
data-driven towers/enemies/waves；`TDWaveSpawner` 提供每波 HP 缩放、波次通关奖励、下波预览、放置规则、胜负信号。typed GDScript，headless-tested，ready to reskin。
- 借鉴：和我们「headless 测试桩 + 换皮」思路高度一致，可对照其波次配置做法。

### 6. [Corray/kingdom-rush](https://github.com/Corray/kingdom-rush)（Go）
KR 类塔防，塔类型含 Magic、Frost(减速)、Spawner(死亡召唤)、Regen(回血)。
- 借鉴：塔的**特殊效果**设计（减速 / 召唤 / 回血）。

### 7. [WhythZ/KingdomRushLite](https://github.com/WhythZ/KingdomRushLite)、[Lemun8/KR-TD-Rep](https://github.com/Lemun8/KR-TD-Rep)（Unity）
KR 原型。Lemun8 有「波间建造阶段（build phase）」。
- 借鉴：波间建造 / 准备阶段。

其他：`trqarg/towerdefense`（Godot 4.6，程序化多边形美术、无 sprite）、`mnalis/ztd`（Java 丧尸塔防）、`Cyenoch/vector-td` 的 `game-loop-waves.md`（波次 Wave-State / 数据驱动模式）。

## 二、可落地的借鉴结论

### 本轮已用 / 可用
1. **敌人种类扩展（普通 / 快速 / 肉盾）**——多家丧尸塔防的标配，我们已规划。
2. **波次「分组 + 加权生成」**——比单一循环更灵活；建议 programmer 实现敌人混编时用「按波次分组 / 加权」而非硬编码 if-else。

### 后续可选（学习价值高，留待迭代）
3. **塔特殊效果**：减速塔、召唤塔、范围控制——对应决策文档预留的「兵营 / 拦截」思路。
4. **Boss 丧尸**（丧尸王，带护卫、抗减速）——第 N 波 Boss。
5. **分裂丧尸**（杀死后分裂成快速丧尸，逼玩家「远离门」击杀）——增加策略深度。
6. **程序化地图**（评分优化）——学习价值高，可作为独立里程碑。
7. **波间「准备阶段」+ 手动开波 + 2x 加速**——决策文档已预留。

## 三、结论

- 我们当前方向（换皮 + 3 种敌人 + UI 末日风）与社区成熟做法一致，没有跑偏。
- 最值得借鉴的是 **数据驱动配置**：把塔 / 敌人 / 波次数值抽成数据表（Resource 或 C# 静态配置），能大幅降低换皮与调数值成本——建议作为下一步重构方向。
- 丧尸题材的差异化机制（Boss、分裂、减速塔）可作为后续迭代的玩法深度来源。
