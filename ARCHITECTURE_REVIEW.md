# Unity 2D 项目架构评估报告

> 评估日期：2026-06-06 ·  评估范围：全部 58 个 `.cs` 脚本、`asmdef`、`SampleScene.unity`、`Prefabs/`、`Resources/`、`ProjectSettings`、`Packages/manifest.json`、`.gitignore`、`ROADMAP.md`、`CLAUDE.md`，并经 mcp-unity 桥只读读取活动场景。
> 项目阶段：教程 §04–§09 完成，准备进入 §10（技能树）。
> 性质：仅架构评估 + 一次低风险整理（Phase 1，见文末执行记录）；未改动任何玩法逻辑。

## 1. 总体结论

- **架构是健康的。** 实体按职责拆成组件（`Entity_Health`/`Entity_Combat`/`Entity_VFX`/`Entity_Stats`/`Entity_StatusHandler`/`Entity_BuffHandler`）、手写状态机、属性走 ScriptableObject 数值层 + 派生 getter、`AnimParam` 常量集中、`CollisionChecker2D` 共享感知、`IDamagable`/`ICounterable`/`IPlayerController` 接口、`Game.*` 命名空间分层、`asmdef` 三分（Runtime/Editor/Tests）、EditMode 单测 13 项。耦合极低：全代码库**没有任何** `Find`/`FindObjectOfType`，仅一处 `Camera.main`，无 Update 内字符串查找。
- **不需要"重构"，只需一次"轻度整理"。** 没有任何脚本需要拆分（最大玩法脚本 `PlayerController` 335 行且职责清晰），模块边界清晰，数据已 SO 驱动。
- **最主要的问题：** 几乎全部美术堆在 `Assets/Resources/`——唯一的真·架构反模式（无差别打包、无法剥离），且代码中 `Resources.Load` 出现 **0 次**，说明它被误用成了普通文件夹。
- **最不应该动的部分：** 玩家移动手感、状态机/动画事件驱动的战斗时序、属性系统与异常状态管线。已稳定、已有测试或已被手动验收。

## 2. 重构等级：1（轻度整理）

- 不是 0：`Resources/` 误用与 Player/Enemy 未预制化是两条真实的、随项目变大而变贵的债，越早处理越省。
- 不是 2+：无巨型脚本、配置已抽进 SO、模块边界已清晰，不存在需要重建的系统边界；评成 2+ 是过度工程化。

## 3. 架构评分（10 分制）

| 维度 | 分 | 扣分原因 |
|---|---|---|
| 目录结构 | 7 | `Code/` 分层干净；但 `Resources/` 塞全部美术，两个 stat SO 散在 `Assets/` 根，`Material/` 混放物理/渲染材质。 |
| Scene 架构 | 6 | 单场景对当前阶段合理，**无重复 Camera/AudioListener**（各 1，已核实）；扣分仅因"全在一个场景"是上限、缺关卡分离雏形（§17 才规划）。 |
| Prefab 架构 | 4 | 仅 1 个预制体；Player/Enemy/Chest/Buff 全是场景手工实例，无法复用/运行时实例化。最大结构缺口。 |
| 代码模块化 | 9 | Entity 组件拆分到位、接口清晰、命名空间分层、asmdef 三分。 |
| 玩家控制架构 | 8 | FSM 与移动控制器分离、`FrameInput` 收拢输入；扣分：按键写死、与敌人 `PhysicCore` 两套移动实现。 |
| 战斗系统 | 8 | `IDamagable`（物理/元素分离+命中返回 bool）、属性驱动伤害、三异常状态、`StatModifier` 按来源叠加；扣分：判定是代码内 `OverlapCircleAll`，尚无数据化 Hitbox/AttackDefinition（现不需要）。 |
| 敌人 AI | 7 | FSM 干净、`BuildStates()` 扩展点好、`EnemyStats` SO 驱动；扣分：仅一种敌人、AI 行为未数据化。 |
| 数据驱动 | 8 | `ScriptableStats`/`EnemyStats`/`DefaultStatSetupSO`+`Stat` 修饰器，强；扣分：少量公式系数仍在代码。 |
| UI 架构 | 6 | 仅世界血条，由 `Entity_Health` 事件式驱动 `Slider`；HUD/菜单层未建（§15），未过度建 UIManager（好）。 |
| 资源管理 | 4 | `Resources/` 全量误用；无对象池（当前不需要，§11/§12/§15.9 会需要）。 |
| 调试与测试 | 7 | EditMode 13 项、Gizmos、`McpTuningTools` 菜单自动化；扣分：无独立测试场景、无运行时 Debug 面板。 |
| AI 协作友好度 | 9 | `CLAUDE.md`+`ROADMAP.md`+持久 memory+`AnimParam` 常量+asmdef+mcp-unity 桥。 |

## 4. 主要风险（按优先级）

1. **`Resources/` 被当普通美术文件夹滥用** — 中。全部 Tiles/Decorations/Background/Skeleton/HUD/VFX/Player 贴图在 `Resources/`，`Resources.Load` 用 0 次。后果：无条件全量打包、无法剥离、拖慢加载。处理：迁到 `Assets/Art/`（经 `AssetDatabase.MoveAsset` 保 GUID）。**（Phase 1 已处理）**
2. **Player/Enemy/Chest/Buff 未预制化** — 中。核心对象都是场景实例。后果：无法复用/运行时实例化（§14 掉落、§17 重生需要）。处理：转预制体，场景放实例。**（建议 Phase 2，加第二个敌人/关卡前做）**
3. **高频实例化无对象池** — 低（现）/中（§11 起）。落雷/死亡 Instantiate/Destroy 频率低；§11/§12 投射物、§15.9 飘字会 GC 抖动。处理：到点引入轻量 `ObjectPool<T>`。
4. **输入按键写死、用旧 Input Manager** — 低。已被 `FrameInput` 隔离；§15.6 要手柄时再抽 `InputReader`。
5. **无 `.gitattributes`/LFS** — 低。序列化已 ForceText；美术大增后再考虑 LFS。
6. **少量公式系数在代码里** — 低。频繁平衡时再抽 `StatTuningSO`。

## 5. 不建议重构的内容（避免过度工程化）

- 玩家移动手感（`PlayerController`+`ScriptableStats`）、状态机/动画事件战斗、属性/异常状态管线——已稳定/已验收，勿重写。
- 不现在引入 Addressables（单场景直接引用够用，§17 多关卡成形后再评估）。
- 不再拆 asmdef（三分已合适）。
- 不引入 ECS/DOTS、DI 框架、事件总线大改造、提前搭 UIManager/MVVM——规模不需要。

## 6. 推荐目标架构

保持现有范式，只补两块短板：
- **现在确立**：轻量模块化 MonoBehaviour + 组件拆分（现状）、SO 数据驱动（现状）、状态机驱动行为（现状）、美术迁出 Resources（Phase 1）、核心对象预制化（Phase 1–2）。
- **以后再做（触发式）**：对象池（§11 首个投射物/§15.9 飘字）、UI 事件订阅解耦（§15）、Bootstrap+Gameplay+Level 场景分离（§17）、InputReader（§15.6）、Addressables/LFS（关卡美术变多后）。

## 7. 分阶段计划

### Phase 1：低风险整理（不破坏玩法）— 本次执行
1. 美术 `Assets/Resources/*` → `Assets/Art/*`，删空 Resources。验收：编译无错、场景贴图无丢失、Console 无 missing。
2. 4 个数值 SO 收拢到 `Assets/Data/`（`New Player Stats`/`Enemy Skeleton Stats` + `DefaultStats_Player/Skeleton`）。验收：引用此资产的组件仍正确。
3. 同步更新 `McpTuningTools.cs` 内 stale 路径常量、`CLAUDE.md` 路径与新规则、相关 memory。

### Phase 2：核心系统结构补强（按教程节奏）
1. Player/Enemy/Chest/Buff 预制化。验收：从预制体新拖一个能正常移动/受击/死亡（手动试玩）。
2. 第二种敌人时验证 `BuildStates()` 扩展点。
3. §15 让 HUD 订阅属性/血量事件而非每帧查找。

### Phase 3：工具化与长期维护
1. 轻量 `ObjectPool<T>`（触发：§11 投射物/§15.9 飘字）。验收：连发时 GC Alloc 不随次数线性增长。
2. §17 Bootstrap/Gameplay/Level 场景分离 + GameManager。
3. 补 1 个战斗/AI 沙盒场景。
4. 持续补 EditMode 回归测试（技能冷却、装备修饰器、合成数量、存档 round-trip）。

## 8. 推荐优先级 Top 10

1. 美术迁出 `Resources/`（Phase 1 已做）— 唯一真反模式。
2. Player/EnemySkeleton 预制化 — §14/§17 前置。
3. Chest+Buff 预制化 — §14 掉落要用。
4. 根目录散落 SO 归位 `Data/`（Phase 1 已做）— 可读性。
5. `Material/` 拆物理/渲染材质 — 整洁，可缓。
6. 轻量对象池（待 §11/§15.9）— 性能。
7. HUD 事件化（待 §15）— 解耦。
8. `.gitattributes`/LFS（可选）— 仓库健康。
9. 战斗系数抽 SO（可选）— 平衡便利。
10. 沙盒测试场景 — 调试效率。

## 9. AI 协作建议

- **适合 Claude Code**：新增/拆分 `.cs`、写 EditMode 单测、维护 `ROADMAP.md`/`CLAUDE.md`、生成数据 SO 脚本骨架。
- **适合 Unity MCP**：建/配 GameObject 与组件、Animator 图、预制化、材质、切片导入、`AssetDatabase.MoveAsset`、编辑模式截图、`run_tests`。资源迁移/预制化**必须**走 MCP/`[MenuItem]`，不可手改 YAML。
- **必须人工确认**：所有运行时手感、预制化后引用核对、大批量美术迁移后的视觉抽检。
- **禁止 AI 直接改的文件**：`*.meta`（除随资源整体移动）、`Library/`/`Temp/`/`obj/`、`*.sln`/`*.csproj`、`ProjectSettings/*`、`Packages/manifest.json`、手改 `.unity`/`.prefab`/`.asset`/`.controller` YAML。
- **CLAUDE.md**：已存在且质量高，不需新建；Phase 1 后补两条规则：①美术放 `Assets/Art/`，不放 `Resources/`；②Player/Enemy/Chest/Buff 改预制体、场景放实例。

## 10. 最终建议

- **值得在原架构上继续开发。**
- **不需要马上"重构"**，只做轻度整理（已含本次 Phase 1）。
- **范围控制**：仅资源组织 + 核心对象预制化，不碰稳定的移动/战斗/属性逻辑。
- **第一轮三件事**：①美术迁出 Resources（已做）②Player/Enemy 预制化 ③根目录 SO 归位（已做）。
- **时间预算**：1 天 = Phase 1 整理；3 天 = + 预制化并逐个核对/试玩；1 周 = 整理并入正常开发，直接开 §10。

---

## 执行记录

- 2026-06-06 — **Phase 1 资产重组**：`Assets/Resources/{Background,Decorations,HUD,Skeleton,Tiles,VFX}` 与 `Player_Graphics.png` 迁至 `Assets/Art/`（`AssetDatabase.MoveAsset` 保 GUID/切片/引用），删除空 `Resources/`；4 个数值 SO 收拢 `Assets/Data/`；同步更新 `McpTuningTools.cs` 路径常量、`CLAUDE.md`、memory。玩法逻辑零改动。提交 `2bacb55`。
- 2026-06-06 — **Phase 2 核心对象预制化**：用 `PrefabUtility.SaveAsPrefabAssetAndConnect` 把 7 个场景实例转为(连接的)预制体 —— `Assets/Prefabs/Actors/{Player,Enemy_Skeleton}`、`Assets/Prefabs/Items/{Chest,Buff_Fire,Buff_Ice,Buff_Lightning,Buff_AttackSpeed}`；场景实例反向连接（外部引用/子物体引用不丢）。验证：编译 0 报错、EditMode 13/13、场景 7 PrefabInstance、截图无变化。为 §14 掉落 / §17 重生 的运行时实例化铺路；运行手感待用户手动试玩验收。
