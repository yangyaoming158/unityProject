# RPG 教程实现任务书（§08.12 → §18）

> 本项目跟随教程《The Ultimate Guide to Creating an RPG Game in Unity 6》实现，已完成 §04–§08 核心玩法（FSM / 玩家·敌人状态机 / 战斗系统）。本任务书覆盖 **§08.12 → §18**（完整可玩 RPG）。可选的 §19 任务 / §20 对话 / §21 额外敌人暂不纳入。
>
> **规则**：做一项勾一项；**每章为里程碑** —— 做完 → 我在编辑器内自查（编译 + 搭建 + 编辑器截图）→ **你手动试玩验收** → commit 一次 → 勾掉整章。我不开 Play 模式，运行手感由你亲自感受。
> **代码原则**：对齐教程逻辑，但适配本项目架构 —— Entity 组件拆分（`Entity_Combat`/`Entity_Health`/`Entity_VFX`…）、ScriptableObject 数值层 + Entity 转发属性、`AnimParam` 常量集中、手写 FSM。命名空间 `Game.*`，注释中文 UTF-8 无 BOM。
> **Unity 操作**：一律走 mcp-unity 桥 / `McpTuningTools` `[MenuItem]`（详见 `CLAUDE.md`）。
> **测试策略**：只为**纯逻辑层**写 EditMode 单元测试（属性公式 / 装备修饰器叠加 / 合成数量 / 存档序列化 / 冷却计时），经桥 `run_tests` 纳入编辑模式验收门；**移动 / 手感 / 时序 / 物理 / 动画事件**不写测试，由你手动试玩。测试程序集 `Game.Tests.EditMode` 于 §09 D 期搭建（见 09.16），其后逻辑重的章节边做边补回归测试。

图例：`[ ]` 未做 · `[x]` 完成。章节标题后的〔状态〕在开工/完成时同步更新。

---

## §08.12 收尾：血条 UI  〔完成 2026-06-03〕
- [x] 用项目已有的 `health_bar.png`/`bar.png` 做世界空间血条（无需解压 Graphics 包）
- [x] `HealthBar` 组件订阅 `Entity_Health` 血量变化，受击/回血时更新填充
- [x] 接到玩家与骷髅；编辑器内确认血条已建/朝向正确（截图），扣血手感由你手动试玩验收

## §09 属性系统（Stat System）  〔完成 2026-06-04〕  ★重构 Entity_Health/Entity_Combat★
> 分 4 期各一 commit：**A 物理地基** / B 元素 / C 异常状态 / D 收尾。

**A 期 — 物理战斗地基**
- [x] 09.1 `Stat` 类（baseValue + 修饰器列表 + 脏标缓存 GetValue）
- [x] 09.2 属性分组（Major/Offense/Defense/Resistance）+ `StatType`/`ElementType` 枚举
- [x] 09.3 闪避（受击端 Evasion roll；独立"命中/精准"属性暂未引入）
- [x] 09.4 物理伤害 + 暴击（critChance/critPower，含力量反哺）
- [x] 09.5 护甲减伤（递减公式 armor/(armor+100)）；护甲穿透留待 §13 装备时引入
- [x] 09.13 属性修饰器机制（StatModifier 按来源应用/移除；待装备/buff 接入）
- [x] 09.14 默认属性配置（`DefaultStatSetupSO` 初始化玩家/骷髅，两份资产）

**B 期 — 元素**
- [x] 09.6 元素伤害（攻击端取最高元素 + 另两元素各半 + 智力加成；普攻 ×0.6，对齐教程）
- [x] 09.7 元素抗性（受击端按元素削减，智力反哺，上限 75%；已接入伤害管线）
  > 运行时暂无效果：当前无实体携带元素伤害，元素将于 C 期/装备阶段点亮；B 期由编辑模式自检验证抗性公式。

**C 期 — 异常状态**
- [x] 09.8 冰冻（Chilled）：减速（移动+动画），PlayerController/PhysicCore 各加减速倍率钩子；时长被冰抗削减（对齐教程 §09 为减速，未含降护甲）
- [x] 09.9 灼烧（Burned）：持续伤害 DoT（2 次/秒，总伤被火抗削减）
- [x] 09.10 感电（Electrified）：每次命中累积蓄能，满 1 触发链式电击伤害（蓄能被雷抗削减）
  > 新增 `Entity_StatusHandler`；`Entity_Combat` 命中带元素时施加状态；`Entity_VFX` 加冰/火/雷颜色脉冲；`IDamagable.TakeDamage` 改返回 bool（命中才施加状态，并为 §15.9 飘字铺路）。**临时**给玩家配 8 点冰伤以演示冰冻（§13 装备接管后清零；改 SO 的 fire/lightning 可演示灼烧/感电）。

**D 期 — 收尾**（分 D-1 / D-2 两批）
- [x] 09.11a 生命回复（healthRegen 每秒回血，钳制到最大生命；InvokeRepeating 驱动，IncreaseHealth 供日后药水复用）— D-1
- [x] 09.11b 攻速（`attackSpeedMultiplier` 参数加入 Player.controller 并递归绑定 7 个攻击状态；Player_BasicAttackState.Enter 调 SyncAttackSpeed 写入 `GetAttackSpeed()`，默认 1 不改手感）— D-2
- [x] 09.12 可交互增益物体（`Object_Buff`/`Buff`：触碰给 Entity_Stats 加 StatModifier、计时移除；Build Demo Buff 菜单生成 +1 攻速/5s 演示物体）— D-2
- [x] 09.15 清理 + 验证（伤害走属性管线、三种异常状态已手动验收、演示元素清零回纯物理基线、EditMode 13/13 通过）— D-2 收尾
- [x] 09.16 ★`Game.Tests.EditMode` 测试程序集 + §09 起手测试集（13 项：Stat 加/移除修饰器·脏标缓存、护甲减免与封顶、抗性 75% 封顶、闪避 85% 封顶、元素取最高+另两半值、暴击区间、普攻缩放、体力反哺生命）；`run_tests(EditMode)` 13/13 通过，取代临时 `Stat Self-Test` 菜单 — D-1

## §10 技能树系统与 UI  〔完成 2026-06-06〕
- [x] 10.1 获取素材（技能图标 SkillIcons 切片 + art-deco UI 框；TMP Essentials；字体用默认 LiberationSans SDF，花体 SyneMono 留作可选打磨）
- [x] 10.2 技能树节点 `UI_TreeNode`（图标 + 解锁状态 + hover + 点击）
- [x] 10.3 技能数据 `SkillDataSO`（5 示例资产 `Assets/Data/Skills/`）
- [x] 10.4 节点 ToolTip（`UI_ToolTip`/`UI_SkillToolTip`，竖版 + art-deco 9-slice 边框，met/notMet/locksOut 着色）
- [x] 10.5 节点连线（`UI_TreeConnection`/`UI_TreeConnectHandler`，`[ExecuteAlways]` 实时布线、解锁亮线）
- [x] 10.6 解锁系统（`neededNodes` 前置 + `conflictNodes` 分支互斥 + 技能点记账；根→选一支(互斥)→该支孙）
- [x] 10.7 收尾打磨（剩余技能点标签、hover 高亮、locked 闪烁、`K` 开关、运行时默认关闭）
- [x] 10.8 清理 + 验证（编译 0 报错、EditMode 13/13、用户试玩 hover/解锁/分支互斥）
  > 中央 UI 宿主 `UI_Root`（对齐教程 `UI`）；新建屏幕空间 Canvas+EventSystem；首次引入 TextMeshPro。技能**实际效果留 §11**（脚本内 `// TODO §11` + `SkillType` 占位）；技能点真实获取留 §15。分 3 commit：C1 脚手架 / C2 提示框+连线+解锁+美化 / C3 收尾。

## §11 核心技能系统  〔代码/编辑器完成 2026-06-08，运行手感待最终试玩〕
- [x] 11.1 SkillManager + 冷却（`Skill_Base` 冷却三件套 + `Player_SkillManager.GetSkillByType` switch）
- [x] 11.2 解锁系统（`UI_TreeNode.Unlock/Refund` → `SetSkillUpgrade/ResetSkillUpgrade`，null 守卫）
- [x] 11.3 冲刺技能接入（`Skill_Dash` + `Player_DashState` 起步/落点钩子；不 gate 基础冲刺）
- [x] 11.4 Shard 技能物体（`SkillObject_Base`/`SkillObject_Shard`；6 帧水晶 idle 循环 + trigger 碰敌爆炸）
- [x] 11.5 Shard 解锁 + 默认解锁（树两条新分支；Dash 根 `unlockedByDefault`）
- [x] 11.6 Shard 升级：移动碎片(MoveToEnemy) / 多重施放(Multicast 充能)
- [x] 11.7 Shard 升级：传送(Teleport) / 生命回溯(TeleportHpRewind)
- [x] 11.8 技能伤害与效果缩放（`DamageScaleData`/`AttackData`/`ElementalEffectData` + `Entity_Stats.GetAttackData`；普攻管线迁到统一数据包，数值等价）
- [x] 11.9 时间碎片 + 急速冲刺协同（`Dash_ShardOnStart/AndArrival` 冲刺生成碎片）
- [x] 11.10 清理 + 验证（编译 0 报错、EditMode 16/16；新增 AttackData/ElementalEffectData 回归测试。冷却用 Time.time、解锁判定在 UI MonoBehaviour，非纯逻辑层故未单测）
  > 中央 `Player_SkillManager` + `Skill_Base` 继承体系；`SkillType`/`SkillUpgradeType` 枚举 + `GetSkillByType` switch；树经 `SetSkillUpgrade` 驱动技能升级档。R 键施放碎片。**clone-on-dash（Dash_Clone*）与 Time Echo 分支留 §12**（`Skill_Dash.CreateClone` stub + `GetSkillByType(TimeEcho)` 返回 null）。附带补了冲刺拖影 `Entity_VFX.DoImageEchoEffect`（每次冲刺，独立于技能）。分 3 commit：P1+P2代码 `dbf49da` / P2编辑器+修复 `0b7c17a` / P3收尾（本次）。

## §12 进阶技能与升级  〔完成 2026-06-14：投剑/残影/领域三技能均落地·试玩·提交〕
- [x] 12.1 规划 / 12.2-12.3 投剑状态 + 轨迹（Q 进 `Player_SwordThrowState` 瞄准 + 鼠标抛物线预测点 + 投掷前摇动画）
- [x] 12.4 投剑技能物体 / 12.5-12.6 升级：穿刺·旋转·弹跳（`SkillObject_Sword` + 3 子类、4 剑 prefab + 技能树投剑分支；试玩反馈修复：出手卡停 / 换长剑+教程剑模型 / 旋转剑动画 / 弹跳锁箱+寻敌半径）
- [x] 12.7 时间残影物体 / 12.8-12.9 残影攻防·辅助升级 —— **完成、经试玩、已提交 `d6bb9e8`**。B1 代码层：`Skill_TimeEcho`/`SkillObject_TimeEcho`/`SkillObject_Health`/`SkillObject_AnimationTriggers` + E 键施放 + 兑现 Dash clone + `RemoveAllNegativeEffects`/`ReduceAllSkillCooldownBy`/`StopSlowDown` 支撑 API。B2 编辑器层：残影预制体（Player 层/Tag 让敌人攻击它，代码 IgnoreCollision 玩家本体）+ 克隆 Animator（idle + 3 段攻击链，AttackTrigger/TryTerminate 事件，复用玩家普攻精灵）+ 死亡 VFX（复用碎片爆炸）+ 重映射 5 个 Time Echo 节点 upgradeData + 接 Skill 子物体。编译 0 报错、EditMode 16/16。新增 §12 菜单：Build Time Echo Clone / Wire Time Echo Upgrades / Attach Time Echo Skill (Player)
- [x] 12.10-12.12 领域展开 状态/物体/升级 —— **完成、经试玩、已提交 `866528c`**。`Skill_DomainExpansion`/`SkillObject_DomainExpansion`/`Player_DomainState`；**F 键**释放，三档：SlowingDown（瞬发，玩家自由、域内敌人大幅减速）/ EchoSpam（升空悬停刷残影）/ ShardSpam（升空悬停刷碎片）。领域以角色为中心 0→max 扩张、罩住域内敌人持续减速（hold），时长到立即解除减速+关触发器再收缩。黑穹顶=程序生成柔边圆 `DomainCircle.png` + 无光材质 `DomainDark.mat`。支撑 API：`Entity.SlowDownEntity(…,hold)`、`Entity_Health.SetCanTakeDamage`（无敌）、`Player.riseSpeed/riseMaxDistance`、`PlayerController.GroundMask`。新增 §12 菜单 Build Domain Prefab / Build Domain Branch / Attach Domain Skill / Fix Player Duplicate Component。三个踩坑见 §12 进度日志。
- [x] 12.13 清理 + 验证 —— 编译 0 报错、EditMode 16/16（§12 未带崩既有测试）；ROADMAP/CLAUDE 勾掉 §12；附带视觉/手感打磨：①投剑空中瞄准升空 bug（`Player_SwordThrowState` 补 `PhysicsUpdate` 手动重力）；②时间残影改"被敌人打第一下即消失"（`SkillObject_Health.TakeDamage` 重写，命中即 HandleDeath，承伤仍记 lastDamageTaken 供治疗精灵）+ 专用烟雾消失 VFX（`VFX_TimeEchoVanish`：教程 12 帧 SmokeCloud 走 VFX_SpriteSheetPlayer，新增菜单 §12 - Build Time Echo Vanish VFX 接残影 onDeathVfx，取代碎片爆炸）；③投剑插敌后随敌人翻转歪角度（`SkillObject_Sword` 命中改"记录世界偏移+世界旋转后跟随"而非 parent 到敌人，避免敌人 localScale 翻转把带旋转的剑镜像歪）；④领域刷屏档两修：敌人死亡动画延迟（`Enemy.EnterDeath` 先 `StopSlowDown`，否则 100% 减速把 animator.speed 压 0、死亡动画冻到领域结束才播）+ 刷屏减速 100%→80%（域内敌人不再完全定身、仍可缓慢移动/攻击，新增菜单 §12 - Set Domain Spam Slow 80%）。**测试判断**：§12 新增均为投射物/克隆/领域/状态等物理·动画·手感代码（项目归"用户试玩"），冷却又是 `Time.time`/MonoBehaviour，无干净纯逻辑单元，故不强加脆弱单测——沿用 §11.10 先例，仅跑既有 16 项确认无回归。

## §13 背包、装备与物品系统  〔完成 2026-06-16：背包/装备/消耗品/唯一物品/角色属性 UI 全落地·试玩·提交〕
- [x] 13.1 ItemData + ItemObject / 13.2 Inventory + InventoryItem — C1 `cc3af8d`（`Game.Inventory`：ItemDataSO/EquipmentDataSO/ConsumableItemDataSO + Inventory_Base/Player/Item + Object_ItemPickup；装备加成复用 §09 `Stat.AddModifier(value, itemId)` 零新机制；Entity 加 Health 访问器）
- [x] 13.3 背包 UI / 13.4 可堆叠物品 / 13.7 堆叠展示 — C2 `7c8b4e2`（`UI_ItemSlot`/`UI_Inventory`，I 键开关；GridLayout 5×4=20 格；堆叠数 >1 才显）
- [x] 13.5-13.6 装备系统 Part1/2（接 §09 属性修饰器）— C3 `79d4626`（`UI_EquipSlot`/`UI_EquipSlotParent` 按索引刷槽；点背包装备→穿戴、点装备槽→卸下；换装保血量%）
- [x] 13.8 物品 ToolTip / 13.9-13.11 角色属性 UI 搭建/逻辑/ToolTip — C4 `7f7f8af`（`UI_ItemToolTip`/`UI_StatSlot`/`UI_StatToolTip` 12 行属性读 Entity_Stats 派生 getter、装备实时刷新；修 hover 后 ESC 关面板 tooltip 卡屏）
- [x] 13.12-13.13 消耗品药水 + 背包开关 / 13.14 唯一物品 — C5 `d920daf`（5 效果 SO：Heal/HealOnDoingDamage/IceBlastOnTakingDamage/GrantSkillPoint/RefundAllSkills；新增 `Entity_Combat.OnDidDamage`/`Entity_Health.OnTookDamage` 供被动订阅；修退点膨胀 10→22 + 提示框中文乱码→英文）
- [x] 13.15 清理 + 验证 — C6（本次）：新增 `InventorySystemTests` 12 项（堆叠尊重 maxStackSize / 装备修饰器往返还原 / 增删容量 / 消耗品减堆叠），全套 EditMode 28/28 通过；ROADMAP/CLAUDE 勾掉 §13
  > 项目首个完整物品+装备+屏幕 UI 子系统，是 §14（合成/商店）、§16（存档）的地基。素材遵循教程（图标图集 `TransparentIcons` 284 切片 + 复用 §10 art-deco 框），代码适配本项目（`Game.*` 命名空间、Entity 组件拆分、Stat 按来源修饰器、`McpTuningTools` 菜单建 UI/SO/拾取物）。**新坑**：游戏内 TMP 文本必须英文（工程字体 LiberationSans 无中文字形→方框 □）。分 6 commit C1–C6。

## §14 合成、仓库、商店与掉落  〔完成 2026-06-18：仓库/合成/商店/掉落全落地·试玩·提交〕
- [x] 14.1 仓库 + 商人 NPC — C1 `34328d7`（`IInteractable`/`Object_NPC`/`Object_Blacksmith`/`Object_Merchant`；W/↑ 交互；`ItemDataSO` 扩价格/掉落/合成字段、`Inventory_Base` 加堆叠感知 `CanAddItem(item)`+`RemoveOneItem`/`RemoveFullStack`、`Inventory_Player` 加 `gold`；教程 NPC 美术/打铁动画导入）
- [x] 14.2-14.3 仓库逻辑 + UI — C2 `9f02ce2`（`Inventory_Storage`：itemList 存非材料 + 无限 `materialStash` 存材料 + 背包↔仓库逐件/整叠转移；`UI_ItemSlotParent`/`UI_Storage`/`UI_StorageSlot` 三栏；铁匠交互开/离开关）
- [x] 14.4-14.6 合成 UI + 逻辑 — C3 `f3d87aa`（`CanCraftItem`/`CraftItem`/`GetAvailableAmountOf`/`ConsumeMaterials`——按 背包→仓库→材料堆 顺序扣料、跨表求和；`UI_Craft`/`UI_CraftListButton`/`UI_CraftPreviw`/`UI_CraftPreviwSlot` 产物列表+配方"已有/需要"+合成按钮）
- [x] 14.7-14.8 商店逻辑 — C4 `16433ab`（`Inventory_Merchant`：`FillShopList` 随机进货 + `TryBuyItem`/`TrySellItem` 走金币、材料买入进仓库材料堆；`UI_Merchant`/`UI_MerchantSlot` 左键买右键卖 Ctrl 整叠；`UI_ItemToolTip` 加价格重载。**含输入屏蔽修复**：`UI_Root.GameplayInputBlocked` 让面板打开时屏蔽战斗输入、修"点 UI 误触攻击"）
- [x] 14.9 掉落系统 — C5 `fc97876`（`Entity_DropManager`：死亡按稀有度掷骰——`RollDrops`+`SelectWithinBudget`（稀有度高→低、预算内贪心）；`Object_ItemPickup` 加 `SetupItem`+散开初速度+落 Ground 转触发器，向后兼容静态拾取物；`Player_DropManager` 备而不挂；`Enemy.EnterDeath` 接掉落）
- [x] 14.10 清理 + 验证 — C6（本次）：新增 `CraftShopDropTests` 15 项（仓库转移/材料堆路由、合成按序扣料+跨表求和+放不下不扣料守卫、买卖金币数学+不足守卫、掉落公式封顶+预算选取），全套 EditMode **43/43** 通过；ROADMAP/CLAUDE 勾掉 §14 + 补「Inventory」段经济/掉落架构
  > §13 物品地基上叠 RPG 经济与养成层（仓库/合成/商店/掉落），是 §16 存档（存仓库/金币）、§15 HUD（金币）的前置。零新数值机制——装备/合成产物复用 §09 `Stat` 按来源修饰器。分 6 commit C1–C6。**坑**：教程布景巨大+排序遮挡玩家（C1）；Overlay 面板 `SetAsLastSibling` 盖住 ToolTip 需 `BringTooltipsToFront`（C2-C4）；游戏内 TMP 文本必须英文（沿用 §13）。

## §15 UI 控制与游戏内 UI  〔未开始〕
- [ ] 15.1 血条 + 经验条 / 15.2 技能栏 / 15.3-15.4 快捷物品栏
- [ ] 15.5 选项 UI / 15.6 UI 控制（键鼠/手柄导航）
- [ ] 15.7 最终打磨 / 15.8 清理 + 验证
- [ ] 15.9 ★打击感增强（教程之外，2026-06-04 与用户确认）：伤害飘字（白/暴击黄）+ Miss 飘字、暴击顿帧/慢放、镜头冲击（Cinemachine 震屏）。**不做**镜头畸变。数据已就位（§09 攻击端持有 isCrit/是否命中/命中点）。

## §16 存档系统  〔未开始〕
- [ ] 16.1 存档 + 加密 / 16.2 物品 / 16.3 仓库装备 / 16.4 技能 / 16.5 检查点
- [ ] 16.6 清理 + 验证（+ 回归测试：存档 序列化↔反序列化 round-trip 数据一致，含物品/技能/检查点）

## §17 场景管理  〔未开始〕
- [ ] 17.1 关卡准备 / 17.2 出入口 Waypoint / 17.3 GameManager / 17.4 检查点重生
- [ ] 17.5-17.6 传送卷轴 / 17.7 主菜单 / 17.8 游戏结束 / 17.9 转场效果
- [ ] 17.10 清理 + 验证

## §18 音频  〔未开始〕
- [ ] 18.1 音频数据库 / 18.2 AudioManager + SFX / 18.3 距离 + 循环音
- [ ] 18.4 背景音乐 / 18.5 音频设置 + 存档 / 18.6 清理 + 验证

---

## 进度日志
> 每章完成后追加一行：`YYYY-MM-DD §NN 标题 — commit <短哈希>`

- 2026-06-03 §08.12 血条 UI — 完成（玩家/骷髅世界空间血条，Entity_Health 驱动 Slider，UI_MiniHealthBar 适配翻转）
- 2026-06-04 §09 A 期（物理战斗地基）— 新增 Stat/StatType/StatModifier/Entity_Stats/DefaultStatSetupSO；伤害管线重构为属性驱动（暴击/护甲/闪避），IDamagable 升级为物理+元素多参签名；玩家/骷髅已配属性资产，编辑模式自检通过
- 2026-06-04 §09 B 期（元素）— 元素伤害公式对齐教程（最高元素+另两半值+智力，普攻×0.6），受击端接入元素抗性（智力反哺，75% 上限）；元素暂无源故运行无感，编辑模式自检验证抗性公式
- 2026-06-04 §09 C 期（异常状态）— 新增 Entity_StatusHandler（冰冻减速/灼烧 DoT/感电蓄能链击）；Entity_Combat 命中带元素施加状态；Entity_VFX 加冰火雷颜色脉冲；PlayerController/PhysicCore 加减速钩子；IDamagable.TakeDamage 改返回 bool；临时给玩家配冰伤演示。两实体已挂 Entity_StatusHandler，编辑模式编译/挂载/截图通过，运行手感待手动验收
- 2026-06-04 §09 D-1（生命回复 + 测试）— Entity_Health 接入 healthRegen（每秒回血+IncreaseHealth）；新增 Game.Tests.EditMode 程序集与 §09 起手测试 13 项，run_tests 13/13 通过；加 Demo Element 菜单（火/冰/雷/清除），演示元素清零回纯物理基线。攻速/Buff 物体留 D-2
- 2026-06-04 §09 D-2（攻速 + Buff 物体）— AnimParam 加 AttackSpeedMultiplier；PlayerState.SyncAttackSpeed 在攻击 Enter 写入攻速；McpTuningTools 加 Bind Attack Speed Param（递归绑定 7 个攻击状态，默认1）与 Build Demo Buff 菜单；新增 Object_Buff/Buff（StatModifier 临时加成）。**§09 整章四期 A/B/C/D 收官**，运行手感待手动验收
- 2026-06-05 §09 补遗（元素拾取 buff + 落雷特效）— 从教程 Graphics/VFX 导入 LightingStrike.png（9 帧切片）；新增 VFX_SpriteSheetPlayer（一次性序列帧播放器，播完自毁）；McpTuningTools 加 Build Lightning Strike VFX（建预制体 VFX_LightningStrike 并自动接到 2 个 Entity_StatusHandler 的 _lightningStrikeVfx）与 Build Elemental Buffs（火/冰/雷三个 Object_Buff，复用药水精灵+染色，各 +8 元素伤害/8s）；玩家元素基线清零（元素来源改由拾取 buff 提供）。编译 0 报错、run_tests 13/13、场景已存，运行手感（拾取触发异常状态 + 落雷位置/朝向）待手动验收 — commit 764dbcc
- 2026-06-05 Buff 分组互斥 + 落雷自适应身高 — 新增 Entity_BuffHandler（中央托管激活中的 buff：同 buffGroup 互斥替换、空组叠加；以每次施加的实例为 modifier 来源，到期精确移除）；Object_Buff 改为"定义+拾取触发器"（懒挂载 handler、加 buffGroup 字段、拾取后即销毁），修掉元素互不覆盖 + 同名来源串号 + 拾取物销毁导致修饰器泄漏三处隐患；三元素归 "Element" 组、攻速留空组并存；Entity_StatusHandler.FitLightningToTarget 让落雷按被电实体渲染高度自适应（≈1.15×）并水平居中、修正左下轴心偏移。运行手感（元素即时覆盖 + 落雷大小/位置）待手动验收
- 2026-06-06 §10 技能树系统与 UI — `SkillDataSO` + `Game.UI.{UI_Root,UI_SkillTree,UI_TreeNode,UI_ToolTip,UI_SkillToolTip,UI_TreeConnection,UI_TreeConnectHandler}`；首次引入屏幕空间 Canvas+EventSystem+TextMeshPro；节点/连线([ExecuteAlways] 实时布线)/提示框(art-deco 9-slice 边框)/前置·分支互斥解锁/技能点显示；`K` 开关、运行时默认关闭。技能**实际效果留 §11**。编译 0 报错、run_tests 13/13、hover/解锁/互斥经用户试玩。分 3 commit：C1 `59d88a8` / C2 `35ebd9d` / C3（本次）
- 2026-06-12 §12 投剑（12.1–12.6）— `Skill_SwordThrow`（常规/穿刺/旋转/弹跳 4 档）+ `SkillObject_Sword` 系 + `Player_SwordThrowState`（Q 瞄准 / 鼠标抛物线预测点 / 左键·松 Q 投出）+ 技能树投剑分支 + §12 编辑器菜单；多轮试玩反馈修复（出手卡停 `36d9827`、前摇动画 `bd99b8b`、教程剑模型+旋转动画 `7d819eb`、弹跳锁箱+寻敌半径 `c1a6f7a`）；附带敌人去互撞 `11c71fb` + 分离行为 `c5565cc`。残影(12.7-12.9)/领域(12.10-12.12)/清理验证(12.13)待做
- 2026-06-13 §12 时间残影（12.7–12.9）— `Skill_TimeEcho`/`SkillObject_TimeEcho`/`SkillObject_Health`/`SkillObject_AnimationTriggers`；E 键施放 + 兑现 `Skill_Dash.CreateClone`（冲刺残影/碎片改走 Dash 自身冷却，狂冲不再刷屏）；残影在 Player 层+Tag（敌人能打它→承伤回血）、`IgnoreCollision` 玩家本体；克隆 Animator（idle+3 段攻击链复用普攻精灵，AttackTrigger/TryTerminate 事件）；死亡 VFX 复用碎片爆炸；重映射 5 个 Time Echo 节点 upgradeData（`Fix Time Echo Tree Order` 修教程脚手架把树接反）；敌人 `RetargetNearest` 动态抢仇恨。编译 0 报错、EditMode 16/16，经试玩 — commit `d6bb9e8`
- 2026-06-13 §12 领域展开（12.10–12.12，终极技）— `Skill_DomainExpansion`/`SkillObject_DomainExpansion`/`Player_DomainState`；F 键三档（SlowingDown 瞬发减速 / EchoSpam 升空刷残影 / ShardSpam 升空刷碎片）；领域以角色为中心扩张、域内敌人 hold 减速、时长到立即解除并收缩；黑穹顶=程序生成柔边圆 + 无光材质（Chest 排序层）；升空悬停无敌。三个血泪坑（已修）：① `update_component` 改预制体实例→生成重复 Player 组件（重力翻倍），改预制体须 `LoadPrefabContents`+`SaveAsPrefabAsset`；② URP 2D sprite 默认 Sprite-Lit，无 2D 灯的排序层渲染成全黑→覆盖 sprite 挂无光材质；③ `Mathf.SmoothStep(a,b,t)` 返回 a~b 间值（非 0~1 smoothstep），羽化误用致整图近全透，手写 `t*t*(3-2t)`。编译 0 报错、EditMode 16/16，经试玩 — commit `866528c`
- 2026-06-14 §12 收尾（12.13）— ROADMAP/CLAUDE 勾掉 §12 整章；修复投剑空中瞄准升空 bug（`Player_SwordThrowState` 原无 `PhysicsUpdate`→零重力保留起跳速度匀速飙升，补「清水平 + `HandleGravity` + `ApplyMovement`」使空中瞄准走自然抛物线下落）；测试沿用 §11.10 先例（§12 新增均为投射物/克隆/领域/状态等物理·动画·手感代码 + `Time.time` 冷却，无干净纯逻辑单元，仅跑既有 16 项确认无回归）。**§12 整章收官**，运行手感（投剑修复 + 残影/领域最终手感）待手动验收 — commit（本次）
- 2026-06-08 §11 核心技能系统 — `Skill_Base`/`Player_SkillManager` + `SkillType`/`SkillUpgradeType`/`UpgradeData` 枚举；`Skill_Dash`（冲刺生成碎片，clone 留 §12 stub）；`Skill_Shard` + `SkillObject_Base`/`SkillObject_Shard`（常规/移动/多重/传送/生命回溯 5 档，6 帧水晶 idle）；§11.8 引入 `DamageScaleData`/`AttackData`/`ElementalEffectData` + `Entity_Stats.GetAttackData`，普攻管线迁到统一数据包（数值等价）；技能树新增 Dash + TimeShard 两条分支（10 节点）；R 键施放；修复碎片误锁箱子（只锁 `Enemy`）；补冲刺拖影 `DoImageEchoEffect`。编译 0 报错、EditMode 16/16（+3 §11.8 回归测试）。分 3 commit：P1+P2代码 `dbf49da` / P2编辑器+修复 `0b7c17a` / P3收尾（本次）。运行手感待最终试玩验收
- 2026-06-18 §14 合成/仓库/商店/掉落 — §13 物品地基上叠 RPG 经济与养成层。`Inventory_Storage`（材料堆+背包↔仓库转移）/`Inventory_Merchant`（随机进货+金币买卖）/`Entity_DropManager`（稀有度掷骰掉落）+ `IInteractable`/`Object_NPC` 交互（W/↑ 开铁匠仓库合成、商人商店）+ 一批 UI（`UI_Storage`/`UI_Craft`/`UI_Merchant` + 可复用 `UI_ItemSlotParent`）；零新数值机制（合成产物/装备复用 §09 Stat 按来源修饰器）。修"点 UI 误触攻击"（`UI_Root.GameplayInputBlocked` 面板开时屏蔽战斗输入、保留移动以便走开关 NPC 面板）。编译 0 报错、EditMode **43/43**（+15 §14 回归测试），逐 commit 经用户试玩。分 6 commit：C1 `34328d7` / C2 `9f02ce2` / C3 `f3d87aa` / C4 `16433ab`(含输入修复) / C5 `fc97876` / C6 收尾（本次）。**§14 整章收官**
