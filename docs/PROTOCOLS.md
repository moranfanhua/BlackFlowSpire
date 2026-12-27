# BlackFlowSpire 模块开发协议

本文档面向协作者，说明项目六个可扩展玩法域（藏品、零件、理想域、不期而遇事件、关卡、分队）以及原版对接、本地化与测试的统一开发协议。

---

## 0. 通用架构与开发约束

### 0.1 分层原则

- **抽象契约层（`BlackFlowSpireCode/Abstract/`）**：存放全部可扩展玩法域的抽象基类。抽象基类尽量只依赖纯 C# 领域模型，不直接耦合 Godot 场景或《杀戮尖塔 2》运行时类型，保持玩法规则与引擎桥接清晰分层。
- **玩法内容域（顶层目录 + `Definitions/`）**：各内容域统一采用 **“抽象基类 + 反射自动注册 + 一物一类”**：

| 玩法域 | 目录与命名空间 | 抽象基类（`Abstract/`） | 注册表 | 子类目录 |
| --- | --- | --- | --- | --- |
| 藏品 | `Collectibles/` (`BlackFlowSpire.Collectibles`) | `BlackFlowSpireCollectibleBehavior` | `BlackFlowSpireCollectibleRegistry` | `Collectibles/Definitions/` |
| 零件 | `Parts/` (`BlackFlowSpire.Parts`) | `BlackFlowSpirePartBehavior` 及 3 个子基类 | `BlackFlowSpirePartRegistry` | `Parts/Definitions/{Processed,Natural,Concept}/` |
| 理想域 | `Topia/` (`BlackFlowSpire.Topia`) | `BlackFlowSpireTopiaBehavior` 及 3 个子基类 | `BlackFlowSpireTopiaRegistry` | `Topia/Definitions/{Practopia,SubPractopia,Utopia}/` |
| 不期而遇 | `Incidents/` (`BlackFlowSpire.Incidents`) | `BlackFlowSpireIncidentBehavior` | `BlackFlowSpireIncidentRegistry` | `Incidents/Definitions/` |
| 分队 | `Squads/` (`BlackFlowSpire.Squads`) | `BlackFlowSpireSquadBehavior` | `BlackFlowSpireSquadRegistry` | `Squads/Definitions/` |
| 关卡 | `Stages/` (`BlackFlowSpire.Stages`) | `BlackFlowSpireStageDefinition` 及 `Paired`/`Boss` 基类 | `BlackFlowSpireStageRegistry` | `Stages/Definitions/` |

- **局内流程**：顶层 `Runtime/` 协调跨玩法流程。`Collectibles/Runtime/`、`Parts/Runtime/`、`Stages/Runtime/` 存放依赖游戏的域内服务，测试项目编译纯规则时排除这些子目录。
- **联机与存档**：`Multiplayer/` 处理队伍命令、消息和快照。`Persistence/RunStore.cs` 管理 RitsuLib 存档槽，`BlackFlowSpireGenerationService` 的分部文件按业务职责组织。
- **引擎对接与界面**：`Integration/Patches/` 存放 Harmony 补丁，`Integration/Adapters/` 对接原版对象，`Ui/` 按界面功能组织 Godot 控制器。玩法规则尽量放在纯 C# 领域层。

#### 命名空间与目录

以 `BlackFlowSpire` 为根命名空间，按 `BlackFlowSpireCode/` 下的相对目录逐级追加名称。分部类的所有文件放在同一目录。

- `Abstract/Parts/` 的基类属于 `BlackFlowSpire.Abstract.Parts`。在 `Parts/Definitions/Natural/` 新建天然零件时，声明 `namespace BlackFlowSpire.Parts.Definitions.Natural;`，并用 `using BlackFlowSpire.Abstract.Parts;` 引入基类。
- 顶层 `Runtime/` 使用 `BlackFlowSpire.Runtime`，零件运行时服务使用 `BlackFlowSpire.Parts.Runtime`。联机同步使用 `BlackFlowSpire.Multiplayer`。
- 界面、适配器和补丁也按目录引用，如 `BlackFlowSpire.Ui.Shop`、`BlackFlowSpire.Integration.Adapters`、`BlackFlowSpire.Integration.Patches.Combat`。

#### 内部类型命名

- 普通 `internal` 类型使用 PascalCase，默认省略 `BlackFlowSpire` 前缀。名称应说明职责，如 `RunStore` 负责存档访问，`TeamSync` 负责队伍同步。短名容易与引擎或原版类型混淆时，补充领域信息，如用 `UiTheme` 区分 Godot 的 `Theme`。
- Godot 节点类、Harmony 补丁类和由框架注册的奖励或模型沿用 `BlackFlowSpire` 前缀，如 `BlackFlowSpireNativeHud`、`BlackFlowSpireAttackTargetsPatch`、`BlackFlowSpireCollectibleReward`。公开类型沿用各模块的命名约定。
- 主文件通常与类型同名，如 `TeamSync.cs`。分部文件按 `类型名.职责.cs` 命名，如 `TeamSync.Shop.cs`。重命名脚本时一并移动对应的 `.cs.uid`，同步更新测试项目引用和文档链接。
- 重命名已有类型前，检查反射查找、场景绑定和序列化是否依赖类型名。仅调整 C# 名称时，保持资源路径、存档键、联机消息标识和序列化字段名不变。

### 0.2 反射注册与确定性规则

1. **无参构造要求**：所有 `Definitions/` 下的具体子类必须具备无参构造函数（`public` 或 `internal`/`private` 均可，注册表通过 `Activator.CreateInstance(type, nonPublic: true)` 实例化）。
2. **唯一性校验**：各注册表在静态初始化时自动扫描当前程序集内的所有非抽象子类，并对唯一键（编号、`Kind`、`Id`、`Order`、`IconId` 等）做防重校验；重复会在初始化阶段立即抛异常。
3. **确定性随机**：所有地图生成、抽选与战斗外随机逻辑必须使用 `StableRandom(map.Seed, map.ActIndex, streamKey)`，禁止使用 `System.Random.Shared` 或无序集合遍历导致联机/读档漂移。
4. **本地化与文本**：玩法类只保存语义键或由基类按约定拼装键，中文与英文文案统一写入 `BlackFlowSpire/localization/{zhs,eng}/*.json`，不要在 C# 代码中硬编码展示文案。
5. **不依赖旧存档迁移**：项目尚处早期开发阶段，无需编写旧版本存档迁移代码；未经明确要求不要修改版本号。

---

## 1. 藏品协议（`Collectibles`）

- **抽象基类**：`BlackFlowSpireCode/Abstract/Collectibles/BlackFlowSpireCollectibleBehavior.cs`
- **注册表与规则**：`BlackFlowSpireCode/Collectibles/BlackFlowSpireCollectibleRegistry.cs`、`BlackFlowSpireCollectibleRules.cs`
- **数据表**：`BlackFlowSpire/Data/collectibles.json`、`BlackFlowSpire/localization/{zhs,eng}/collectibles.json`
- **调试命令**：`blackflowspire_collectible`（示例：`blackflowspire_collectible list`、`blackflowspire_collectible give 1`）

### 新增或修改藏品步骤

1. 在 `BlackFlowSpireCode/Collectibles/Definitions/` 新建或编辑 `Collectible<NNN>.cs`（继承 `BlackFlowSpireCollectibleBehavior`，命名空间 `BlackFlowSpire.Collectibles.Definitions`）。
2. 实现必填属性 `public override int Number => <编号>;`，并按需重写虚属性/虚方法：
   - **获取与升级**：`SupportsGradedUpgrades`、`IsSpecialSource`、`CanAcquire(...)`、`OnAcquired(...)`（可使用基类辅助方法 `GradeAmount(owned, basic, alpha, beta, gamma)` 处理分档数值）。
   - **手牌/能量/机制**：`GetHandSizeBonus`、`GetFirstTurnEnergy`、`GetFirstTurnDrawPenalty`、`GetMaxEnergyBonus`、`GetEnergyCostDiscount`、`ShufflesCardCosts`、`GetOtherBondStacks`、`GetDeploymentBuffer`、`AllyTargetCardBonus`、`StunsOnKnockdown`。
   - **恢复与格挡**：`GetAllyTurnHealing`、`GetAllyTurnHealingFraction`、`GetKillHealingFraction`、`UnhurtTurnBlock`、`LowLifeTurnBlock`、`GetHealingBonus`。
   - **攻防与速度**：`GetAllySpeedBonus`、`GetGoldSpeedBonus`、`GetAllyAttackBonus`、`GetAllyDefenseBonus`、`GetAllyLifeBonus`、`GetLowLifeAllyAttackBonusPerAlly`、`GetHighLifeAllyDefenseBonusPerAlly`、`GetBlockedAllyAttackBonus`、`GetEnemyDefenseReduction`、`GetEnemyLifeReduction`、`GetEnemyLifeMultiplier`、`GetSpecialEnemyLifeMultiplier`、`GetSpecialVictoryAttackSpeed`、`GetPlayerBonuses`、`GetEmployDeploymentMultiplier`。
   - **经济与探索**：`ModifyBattleGold`、`ModifyShopPrice`、`ModifyEmployHirePrice`、`GetWishOfferBonus`、`GetChessboxRecruits`、`GetFloorEntryRelics`、`CanReenterFloor`、`ModifyGenerationOptions`、`RevealsEntireMap`、`RevealMap`、`GetSurveyReward`。
   - **元素损伤**：`GetBurstDamage(InjuryKind kind)` 返回我方使敌人触发指定损伤爆发时的额外伤害。每次爆发结算一次，忽略格挡，持续伤害不重复触发。
   - **零件联动**：`MakesLastPartUseFree`、`OnProcessedPartExhausted`、`ReimbursesPartDiscard`、`GetPartDiscardGold`。
3. 如为全新编号，在 `BlackFlowSpire/Data/collectibles.json`、`BlackFlowSpire/localization/{zhs,eng}/collectibles.json` 补齐目录与文案，并将图标放入 `BlackFlowSpire/Images/Collectibles/`。
4. 若引入了新的战斗/引擎触发点，在 `BlackFlowSpireCollectibleBehavior` 新增虚方法、在 `BlackFlowSpireCollectibleRules` 增加聚合方法，并在 `Integration/Patches/BlackFlowSpireCollectiblePatches.cs` 接入一次即可复用。

---

## 2. 零件协议（`Parts`）

- **抽象基类**：
  - 公共基类：`BlackFlowSpireCode/Abstract/Parts/BlackFlowSpirePartBehavior.cs`（`IconId`、`PurchaseOriginium`、`IsSoldAtTrader`、`GrantTo`）
  - 加工零件：`BlackFlowSpireProcessedPartBehavior`
  - 自然零件：`BlackFlowSpireNaturalPartBehavior`
  - 概念零件：`BlackFlowSpireConceptPartBehavior`
- **注册表与目录**：`BlackFlowSpireCode/Parts/BlackFlowSpirePartRegistry.cs`（`BlackFlowSpireProcessedParts`、`BlackFlowSpireNaturalParts`、`BlackFlowSpireConceptParts`、`BlackFlowSpireShopParts` 全部由注册表派生，单一数据源）
- **调试命令**：`blackflowspire_part`（示例：`blackflowspire_part list`、`blackflowspire_part give <kind>`）

### 三类零件的扩展契约

1. **加工零件（`Parts/Definitions/Processed/`）**：
   - 在 `BlackFlowSpireProcessedPartKind` 声明枚举项，继承 `BlackFlowSpireProcessedPartBehavior`。
   - 指定 `Kind`、`IconId`、`Uses`、`Range`、`PurchaseOriginium`（`null` 表示非商店出售），按需重写 `Destination`、`Distance`、`ActionPointCost`、`ActionPointGain`、`HopeGain`、`OriginiumGain`、`ExpiresOnFloorChange`、`RandomDestination`、`RequiresObservedTarget`、`ConvertsIncidentToShop`，或重写 `IsTargetInRange`、`MatchesDestination`、`OnArrived`。
2. **自然零件（`Parts/Definitions/Natural/`）**：
   - 在 `BlackFlowSpireNaturalPartKind` 声明枚举项，继承 `BlackFlowSpireNaturalPartBehavior`。
   - 指定 `Kind`、`IconId`、`BaseAppraisal`、`PurchaseOriginium`，按需重写 `RefreshesTraderOnSale`、`MovementPaymentOriginium`/`MovementPaymentAppraisalGain`，以及生命周期钩子：
     - `OnSelfObtained`、`OnOtherPartObtained`、`OnNodesRevealed`、`OnDistanceMoved`、`OnJourneyFinished`、`OnNodeEntered`、`OnCardObtained`、`OnCombatFinished`、`OnFloorChanged`。
3. **概念零件（`Parts/Definitions/Concept/`）**：
   - 在 `BlackFlowSpireConceptPartKind` 声明枚举项，继承 `BlackFlowSpireConceptPartBehavior`。
   - 指定 `Kind`、`IconId`、`Trigger`、`PurchaseOriginium`，按需重写 `Activations`（`null` 表示无限次）、`AttackSpeed`、`VictoryRelics`、`Relics`、`RareRelics`、`Shield`、`ProcessedParts`、`RevealAll`，或自定义 `MatchesArrival`、`MatchesNaturalSale`、`ApplyEffects`。
4. **资源与本地化**：新增零件还需将图标放入 `BlackFlowSpire/Images/Parts/<IconId>.png`，并在 `BlackFlowSpire/localization/{zhs,eng}/parts.json` 添加对应的名称和说明文案。
5. **约束**：每个枚举值必须有且仅有一个对应子类，`IconId` 全局唯一，否则注册表初始化会直接报错。

---

## 3. 理想域协议（`Topia`：实托邦与乌托邦）

- **抽象基类**：
  - 公共基类：`BlackFlowSpireCode/Abstract/Topia/BlackFlowSpireTopiaBehavior.cs`（实现 `IBlackFlowSpireTopiaEffect`：`EffectId`、`Order`、`OnFloorEntered`、`OnAffectedNodePassed`、`OnNodeCompleted`、`OnTopiaCleared`）
  - 主实托邦：`BlackFlowSpirePractopiaBehavior`（按系列定义，自动生成早期/中期/晚期 1/2/3 级 `BlackFlowSpirePractopiaDefinition`）
  - 方针副词条：`BlackFlowSpireSubPractopiaBehavior`
  - 乌托邦：`BlackFlowSpireUtopiaBehavior`
- **注册表、规则与钩子**：`BlackFlowSpireTopiaRegistry.cs`、`BlackFlowSpireTopiaCatalog.cs`、`BlackFlowSpireTopiaRules.cs`、`Integration/Patches/BlackFlowSpireTopiaPatches.cs`
- **资源与本地化**：`BlackFlowSpire/Images/Map/Topia/`、`BlackFlowSpire/Scenes/Map/BlackFlowSpire*Topia*.tscn`、`BlackFlowSpire/Scripts/Map/BlackFlowSpire*Topia*.gd`、`BlackFlowSpire/Shaders/Map/BlackFlowSpire_topia_*.gdshader`、`BlackFlowSpire/localization/{zhs,eng}/topia.json`（键前缀 `BLACK_FLOW_SPIRE.TOPIA.*`）
- **调试命令**：`blackflowspire_topia`（示例：`blackflowspire_topia`、`blackflowspire_topia utopia utopia_01`）

### 生效范围与刷新约束

1. **实托邦（`Practopia` + `SubPractopia`）**：
   - 仅在 `map.Topia is { Cleared: false } topia && topia.AffectedNodeIds.Contains(nodeId)` 时生效；理想源节点被破坏后实托邦立即消除，不再产生效果。
   - 主实托邦方法统一接收 `int level`（`1`=早期、`2`=中期、`3`=晚期），例如 `GetEnemyAttackMultiplier(level)`、`GetEnemyLifeMultiplier(level)`、`GetSandstormAttackPenalty(level, isSinglePlayer)`、`GetDrawPenaltyIntervalTurns(level)`、`GetAllyDamageTakenMultiplier(level)`、`GetPartSaleMultiplier(level)`、`GetShopSlotReduction(level)`、`GetCombatStartAllyLifeLossFraction(level)`、`GetEnergyLossIntervalTurns(level)`、`GetAllyAttackMultiplier(level)`、`GetAllyLifeMultiplier(level)`、`GrantsRandomPartOnVictory(level)`、`MasksNodeInfo`、`HidesAllyVisualsInCombat`。
   - 方针副词条通过 `TransitOriginiumDelta`、`TransitShieldDelta`、`TransitLifeDelta`、`TransitNaturalAppraisalDelta` 声明途经受影响节点时的变更，由 `SettleTopiaTransit` 统一结算并同步联机金币。
2. **乌托邦（`Utopia`）**：
   - **仅在误入奇境/黑潭特殊地图（`BlackFlowSpireGenerationOptions.IsPortalMap == true`）随机刷新**；普通楼层不会随机刷乌托邦（但可通过 `blackflowspire_topia utopia <id>` 手动挂载调试）。
   - 随机池通过 `IsEligibleForRandomPool(bool isMultiplayer)` 过滤（例如 `Utopia04` 在单人模式下自动排除）。
   - 覆盖当前层所有节点；战后牌库锁定（如 `Utopia08`）记录在 `BlackFlowSpireExplorationProgress.UtopiaLockedDeckIndexes`，随换层自动清空，并在中途增删牌库时通过 `UpdateLockedDeckIndexes` 保持索引同步。
3. **动态覆盖范围**：`BlackFlowSpireTopiaRegistry` 支持通过 `Register`/`Unregister` 注册等级级或系列级覆盖效果，派发优先级为 **具体等级覆盖 > 系列覆盖 > 内置子类行为**。**注意**：该动态覆盖机制仅作用于生命周期回调（`IBlackFlowSpireTopiaEffect`：`OnFloorEntered`、`OnAffectedNodePassed`、`OnNodeCompleted`、`OnTopiaCleared`）；攻防/生命倍率、零件售价倍率、商店槽位缩减等数值规则直接读取内置子类行为，不会被 `Register` 替换。

---

## 4. 不期而遇事件协议（`Incidents`）

- **抽象基类**：`BlackFlowSpireCode/Abstract/Incidents/BlackFlowSpireIncidentBehavior.cs`
- **注册表、模型与规则**：`BlackFlowSpireCode/Incidents/BlackFlowSpireIncidentRegistry.cs`、`BlackFlowSpireIncidentModels.cs`、`BlackFlowSpireIncidentRules.cs`
- **运行时与存档**：`Runtime/BlackFlowSpireRuntime.Incident.cs`、`Persistence/BlackFlowSpireGenerationService.Incident.cs`

### 新增事件步骤

1. 在 `BlackFlowSpireCode/Incidents/Definitions/` 新建 `<Name>Incident.cs`（继承 `BlackFlowSpireIncidentBehavior`，命名空间 `BlackFlowSpire.Incidents.Definitions`）。
2. 指定必填属性：
   - `Id`：全局唯一事件 ID（与本地化表对应）。
   - `Order`：全局唯一整数顺序号（**不要修改已有事件的 `Order`**，以免破坏确定性种子抽选回归）。
   - `Background`：事件背景贴图 ID。
   - `Stages`：`IReadOnlyDictionary<int, IncidentChoice[]>`。`Stage 0` 为入口阶段；无选项的阶段自动展示通用结果确认按钮；选项的 `NextStages` 为空数组时直接结束事件。
3. 按需重写 `MinAct`、`MaxAct`、`Repeatable`、`Weight`、`GuideTarget`、`IncludedInIncidentPool`，或重写 `IsEligible`、`GetOptions`、`CanChoose`、`FindDestination` 实现自定义条件。
4. 如为特殊触发事件（不进常规随机池，如 `surprise`），设 `IncludedInIncidentPool => false` 与 `Weight => 0`。
5. 在 `BlackFlowSpire/localization/{zhs,eng}/incidents.json` 补齐对应事件与选项文案。

---

## 5. 关卡协议（`Stages`）

- **抽象基类**：
  - `BlackFlowSpireCode/Abstract/Stages/BlackFlowSpireStageDefinition.cs`
  - `BlackFlowSpireCode/Abstract/Stages/BlackFlowSpirePairedStageDefinition.cs`（常规关卡，包含 `Normal` 与 `Emergency` 两个版本）
  - `BlackFlowSpireCode/Abstract/Stages/BlackFlowSpireBossStageDefinition.cs`（Boss 关卡，仅含 `Boss` 版本）
- **注册表与目录**：`BlackFlowSpireCode/Stages/BlackFlowSpireStageRegistry.cs`、`BlackFlowSpireStageCatalog.cs`

### 新增关卡步骤

1. 在 `BlackFlowSpireCode/Stages/Definitions/` 新建 `<Name>Stage.cs`（命名空间 `BlackFlowSpire.Stages.Definitions`），继承 `BlackFlowSpirePairedStageDefinition`（普通/紧急成对关卡）或 `BlackFlowSpireBossStageDefinition`（Boss 关卡）。
2. 填写唯一的家族 `Id`、所属 `Region` 以及各 `BlackFlowSpireStageVersionDefinition`（唯一 `Id`、`SourceEncounterId`、本地化键、血量/攻击曲线 `Balance`、`MonsterRules` 等）。
   - **Boss 匹配约束**：新增 Boss 关卡时，`SourceEncounterId` 必须唯一匹配游戏实际选中的 Boss 遭遇 ID；复用已有 Boss 的 `SourceEncounterId` 会导致地图生成阶段找不到唯一关卡。
3. `BlackFlowSpireStageRegistry` 会自动发现当前程序集内所有非抽象关卡子类并校验家族 `Id` 与版本 `Id` 唯一性，无需手动维护列表。
4. 外部扩展或测试程序集仍可通过 `BlackFlowSpireStageCatalog.Register(...)` 在初始化阶段显式注册额外关卡。

主地图由 `Map/Generation/FloorLayout.cs` 定义。布局根据 [MAA 的黑流树海地图观测数据](https://github.com/MaaAssistantArknights/MaaAssistantArknights/blob/2dfb06b609/resource/roguelike/BlackFlow/map_templates.json) 整理，一至五层分别有 3、10、10、10、10 张。生成器使用 `layout` 随机流，在初始行动力可抵达至少一个出口的本层模板中等权抽取。模板固定起点、道路和全部出口，普通节点继续由 `content` 等独立随机流分配。一层主地图若未分配商店，使用 `first-floor-shop` 随机流优先从空地中补一家商店，位置不绑定模板。初始商店等概率抽取两种行商。一层主地图必须有诡意行商，若只抽到秘境行商，则随机使用一处剩余空地补上诡意行商。没有空地时将一家秘境行商改为诡意行商。二至五层使用 `shop-quota` 按商店配额的小数部分概率向上取整，优先保留奖励和最后一个不期而遇。奇境独立生成。

一层主地图不投放安全的角落、失与得、先行一步、应急助力、误入奇境和“居民”据点，也不生成流窜居民。险路小径仍按原概率生成。二至五层的 `SpecialNodeAssignments` 用 `special-node-order` 打乱主地图特殊节点的投放顺序。各类节点仍独立判定出现概率，优先占用空地，空地不足时可替换多余的不期而遇。密道必须成对投放，先行一步与每个出口（含险路小径）至少相距三步。据点生成后，若附近仍有空地，后续投放会给流窜居民留一个位置。候选不足时跳过本次投放，因此配置中的 100% 只表示必定尝试。

一、二、四层分别有 1–2、2、3 个「险路尽头」，三、五层各有一个首领。存档记录 `LayoutId`，`BossNodeId` 对应尖塔原生接口需要的一个主终点。判断普通出口时使用节点的 `Kind` 或 `Content`，避免漏掉其余出口。

一层和二层共用原生第一幕（`OVERGROWTH` 或 `UNDERDOCKS`）。常规池按地图楼层选取 `RO6_{ActIndex + 1}`，该层没有常规关卡时才回退到原生区域池。新关卡将 `Region` 设为对应楼层的池编号，可继承 `BlackFlowSpireForestStageVersion` 复用自由排布、双语键名和敌人编号规则。节点生成与刷新均按该池抽取，第一、二、四层以「险路尽头」离开，允许生成「险路小径」，使用「小八界」时有机会进入「安眠一隅」（每局最多一次）。第三层出口为「险路恶敌」，通过独立种子从 `RO6_3` 的首领池抽取「铁腕迷思」「光荣远征」或「狂热敬虔」。第四层出口不分配首领战。第五层主地图出口固定为「永无安宁」，特殊地图仍按原生遭遇编号匹配。

关卡中文正文直接使用解包 `cn_roguelike_topic_table.json` 中 `details.rogue_6.stages[关卡ID].description`。紧急版同样读取对应正文，`eliteDesc` 是独立字段。保留数据中的换行转义与颜色标记，由 `BlackFlowSpireText.Get` 转成可显示的纯文本。

### 居民与事件关卡

- 每个战场继承 `SpecialStageDefinition`，在 `Stages/Definitions` 独立注册。居民据点使用 `Stronghold`，流窜居民使用 `Roamer`，事件专属战斗使用 `Incident`。这些定义不进入常规楼层抽取池。居民战使用 `Special = Resident`，保存战场版本、种子和固定编成，读档校验据点与流窜类型。
- `IncidentBattle.Prepare` 保存事件和选项并在当前节点转入战斗，保持步数和行动力。黑诞共享第四层追猎编成，独立保存 `ro6_t_13` 至 `ro6_t_16`，使用 `Special = None`。胜利后猎印进入队伍所有者的可选战利品，使用笼控器的事件选项直接发放猎印。
- 空植体伪装目标可通过 `MimicInitialHp` 和 `ConcealsActor` 指定生命和隐匿表现。模板由多个单位共享，首张攻击牌减伤等可变数据保存在各自的战斗实例上。受保护单位及其他隐匿单位不为隐匿者提供掩护。

### 追猎关卡

- `Collectible142Behavior.CompleteHunt` 仅在追猎从战斗中转为胜利时自动叠加一层探测先锋。每层使猎犬 proto 的生命和攻击各增加 20%，猎印再将攻击减半。仅上一层追猎获胜时，新区域初始行动力减 1，误入奇境及重返同层不重复扣除。

- 每关继承 `BlackFlowSpireHuntStageDefinition`，定义一个 `Hunt` 版本。追猎复用普通战斗房间，使用 `Special = Hunt` 识别结算和奖励。追猎定义不参与普通、紧急和首领抽取。
- 主地图生成时，`BlackFlowSpireStageAssignments.BuildHunt` 读取已保存的出口首领。首领指定 `HuntStageId` 时，固定使用本层对应追猎，例如「铁腕迷思」配对「哀悼铁腕」，「光荣远征」配对「赤金厄运」，「狂热敬虔」配对「冰冷流亡」，五层「永无安宁」配对「痛苦将息」。其他楼层未指定时，用独立种子从本层 `RO6_{ActIndex + 1}` 追猎池按编号排序后抽取一关。楼层由投放表决定，不能从原关卡编号推断。未接入的楼层保留占位战斗和通用追猎提示。`EncounterService.Populate` 将编成、增援和共享计量条保存到 `map.HuntSetup`。详情、敌情、进战和读档共用这份快照。传送门地图不抽取追猎。
- `level_rogue6_c-1`、`level_rogue6_c-1-b`、`level_rogue6_c-1-c` 分别对应 `BloodNightStage`、`WoolGameStage`、`NoEscapeStage`。血债由关卡启用，蒸汽与死亡增援由敌人触发。实托邦猎犬仍在关卡清空后独立出场。

### 增援波次

- 定时波次可设置 `AdvanceOnClear: true`，在达到指定轮次或提前清空战场时出现。与 `AdvanceAfterFirstDeath` 不同，后者在首次死亡的下一轮提前出场，无需清场。敌情统计开场和所有预定增援，不预估战斗中动态召唤的数量。

- 预定波次设置 `WaitOnArrival: true` 后，该批援军首次行动待机，随后执行原定意图。「哀悼铁腕」仅对真 R-11 启用，炮手与伪装 R-11 正常行动。

- 五层「永无安宁」与「痛苦将息」的猎犬波只响应卡德霍击倒信号。第十动湮灭会取消待出场增援、清退残敌并判负。其他首领死亡或离场不取消关卡增援。三层首领与追猎关使用 `AdvanceOnClear: true`，主力清空时即使未到预定轮次或未收到信号，也会提前补入下一波。带 `Signal` 的波次可以独立响应信号，例如汉科首轮降至半血时，战争幽灵不必等待第 2 轮的佣兵。

- 预定波次可用 `MaxActiveMainEnemies` 限制同时在场的主力数量。按配置顺序逐个补位，满员时尚未入场的敌人继续排队，后续波次不能插队。例如「圆石技艺」上限为 6，独处时撤退的“大披风”不占主力名额。

- 计量条增援仅支持自由布局（原生无专用场景或启用 `UseGenericEnemyLayout`），不能指定敌人槽位。使用 `RepeatOnGauge` 指定关卡已启用的计量条，并设置 `WaitForClear: false`。不能同时设置轮次、信号或提前出场条件。每次进入激活阶段都将该组敌人加入待出场队列。计量条增援可设置 `UniqueActive: true`，按完整模型 ID 跳过仍存活或已在队列中的同种单位。纵怒以此限制家族暗影灭迹人。未触发的增援不阻止胜利，敌情单独列出每次触发的数量。例如「外显尖牙」每次进入清算时刻都增援一名家族灭迹人。

- 实托邦 `rogue_6_weather_1` 在战斗开始时按当前等级登记独立尾波，依次为 1、1、2 只猎犬 proto。原编成和脚本波次全部结束、原生胜利条件满足后，`BattleWaves` 才放出这批猎犬。尾波使用自由布局，不占用上一波的固定槽位。击败猎犬后统一结算一次。

- 关卡版本可以重写 `BuildWaves(seed)`，按出场顺序返回 `BlackFlowSpireBattleWave`。开场阵容仍由 `BuildFormation` 决定。随机编成在生图时用传入的种子确定，最终波次随关卡快照保存和同步。
- 波次默认在清空主要敌人后进入。定时增援设置 `EarliestRound` 和 `WaitForClear: false`。Boss 转阶段等事件可以配置 `Signal`，由敌人在同步的战斗逻辑里调用 `SignalBattleWave`。除清场提前触发外，同一波的轮次和信号条件需同时满足。常规波次依照声明顺序执行。
- 通用布局的增援槽位填写 `null`。全部存活敌人均使用 `EnemyBody` 时，`EnemyFormation` 按战斗编号和待机模型的左右边界沿地面排布，空间不足时先压缩间距再等比缩放。开场、增援、召唤、解除伪装和退场时重新计算站位，飞行偏移由敌人自身控制。专用布局可以写明遭遇槽位，或填写 `null` 让系统按槽位表顺序找空位。当前没有足够的空位时，整波等待下一次战斗检查。

### 敌人定义（`Enemies`）

- 在 `BlackFlowSpireCode/Enemies/Definitions/` 为每种敌人建立一个具体类，继承 [`BlackFlowSpireEnemyModel`](../BlackFlowSpireCode/Abstract/Combat/BlackFlowSpireEnemyModel.cs)，提供公开无参构造并标注 `[RegisterMonster]`。RitsuLib 在启动时自动注册到尖塔 `ModelDb`。
- `SourceEnemyId` 记录黑流树海敌人表的原始 ID。关卡编成使用 `ModelDb.GetId<TMonster>()` 取得尖塔模型 ID。
- 子类实现 `MinInitialHp`、`MaxInitialHp` 和 `GenerateMoveStateMachine()`。尖塔会在预加载时构建行动状态机来读取意图，构建时应允许战斗尚未开始。关卡负责出场时机和本关数值覆盖。
- 每个敌人类显式覆写 `Rank`，取值为 `EnemyRank.Normal`（普通）、`EnemyRank.Elite`（精英）或 `EnemyRank.Boss`（首领）。按原敌人表的 `levelType` 填写，关卡自定义单位查 `enemyDbRefs[].overwrittenData.levelType`。空植体伪装时保留本体级别。
- 判断敌人级别时读取模型的 `Rank`，例如 `creature.Monster is BlackFlowSpireEnemyModel { Rank: EnemyRank.Elite }`。紧急关和首领关内可混编不同级别的敌人，追猎关也可以出现首领。`IsPrimaryEnemy` 用于区分主次单位，关卡版本和奖励仍由关卡系统决定。
- 敌人外观默认使用 `SourceEnemyId` 作为 `PrefabKey`。需要切换外观时，可像 [HollowPlant](../BlackFlowSpireCode/Enemies/Definitions/HollowPlant.cs) 一样重写 `PrefabKey`。[基类](../BlackFlowSpireCode/Abstract/Combat/BlackFlowSpireEnemyModel.cs) 通过 `EnemyBody.AtlasPath(PrefabKey)` 定位图集，调用 `EnemyVisuals.Create(PrefabKey)` 创建战斗节点，由 `EnemyBody` 播放网格动画。资源格式见[敌人战斗外观](ASSETS.md#敌人战斗外观)。
- 单目标招式通过 `SingleTargetAttack(moveId, damage, rule, hits)` 创建 `MoveState`。规则可以锁定随机或当前生命最低的玩家，也可以允许召唤物成为目标。显示意图时绑定的目标会用于所有攻击段数，目标失效时这次攻击落空。联机随机以战斗种子和双方共用的 `CombatId` 为依据。
- `AdjacentSplashAttack(moveId, damage, splashDamage)` 会在生成意图时锁定一名随机玩家，以及队伍席位中紧邻左右两席的可受击玩家。队伍席位顺序由联机共同的玩家列表决定。主目标失效时整发落空，邻位空缺或失效时跳过该侧。
- 所有空植体共用 `HollowPlant`。开场和增援调用 `HollowPlant.DisguisedAs<MortarGunner>(slot)`，将目标写入 `DisguiseMonsterId`。不同原始 ID 只作为关卡别名，按本关 `summon.enemy_key` 指定目标，缺少目标时报错。若本关随机选择伪装对象，在 `BuildFormation` 或 `BuildWaves` 中用关卡种子确定目标并写入快照。
- 可供伪装的敌人继承 `BlackFlowSpireDisguiseTarget`，用 `BuildDisguiseMoves(actor)` 为传入的作战单位构建每场战斗独立的行动和意图。行动中的攻击、锁定和状态都归到 `actor`。空植体使用所选目标的外观，并在第一次即将损失生命时吸收该次伤害和切换到本体待机。

- `PursuitAttack(moveId, damage, pursuit)` 对同一锁定目标追加一次独立攻击。追击基础伤害为零时不显示也不执行，主攻落空或目标失效时不另选目标。力量分别作用于主攻和追击。
- `FullyBlocked(command)` 仅在有伤害结算且每段都被完全格挡时成立。`FlightPower` 提供 50% 攻击减伤，由施加方控制起降。`BlackFlowSpireShellPower` 统一带壳单位的减伤、嘲讽与清理，具体反击行为由子类实现。
- `MultiTargetAttack(moveId, damage, count)` 在意图生成时锁定最多 count 个不同的存活玩家。每名玩家独立显示实线箭头和伤害，同一条攻击命令结算所有目标。失效的目标留空，不重选。
- 将 Power 及其抽象类放在 `BlackFlowSpireCode/Powers/`。可伪装单位通过 `EnterDisguise(actor)` 初始化实际作战单位的能力，`LeaveDisguise(actor)` 在揭露时移除。待命能力继承 `BlackFlowSpireStandbyPower`，指定唤醒后的招式 ID。调用 `Wake()` 会立刻切换意图，直接移除待命则不会唤醒。
- 仅作支援的敌人可覆盖 `RetreatWhenAlone`。其他战斗单位清空且没有后续关卡增援时，支援单位自动撤走，不消耗目标生命。
- `RetreatWhenAlone` 可随战斗状态变化。树盾在 `AfterCurrentHpChanged` 收到负变化后永久退出守护状态，立即切换攻击意图。完全格挡不会触发这次切换。
- 主动突破的敌人使用 [Breakthrough](../BlackFlowSpireCode/Combat/Breakthrough.cs) 的 `Exit(actor)`。每次突破在战斗结算时扣除 1 点目标护盾或目标生命，优先消耗护盾。伪装目标传入实际作战单位，揭露后由空植体的待机行动接管。

### 死亡增援与战场环境

若增援单位的首个行动本身已承担入场待机，覆盖 `StartsWithArrivalWait` 返回 `true`，避免在玩家阶段生成时多等一轮。例见 [畸变赘生物](../BlackFlowSpireCode/Enemies/Definitions/InfusedGrowth.cs)。

- 在 `AfterDeath` 中确认死亡未被阻止，再调用 `DeployOnDeath`。按出场顺序传入 `ModelDb.Monster<T>()`，每个位置生成独立实例。玩家阶段生成的单位先执行一次待机，再恢复首次意图。敌方行动中生成的单位不在 `CombatManager.ExecuteEnemyTurn` 已取得的行动名单中，无需额外待机。存活单位的主动召唤仍用 `Summon<T>()`。
- 战场环境继承 `BlackFlowSpireBattleEnvironment`，放入 `BattleEnvironments/Definitions/`。通过 `BattleEnvironmentRuntime.Apply<T>(combat)` 按战斗和类型创建或刷新。持续时间按完整敌方回合计算，敌方行动中首次生效或刷新时不扣当轮。重复调用 `Show` 应复用已有节点，`Hide` 负责清理悬停提示和表现。
- `EnemyAttackMultiplier` 在尖塔 `Hook.ModifyDamageInternal` 的乘算阶段作用于敌方攻击，意图预览和实际结算共用此倍率。

### 战场装置

在 `BattleDevices/Definitions/` 下为每种装置实现一个 `BlackFlowSpireBattleDevice` 子类，提供无参构造函数和唯一的 `Id`。关卡版本的 `BuildDevices(seed)` 返回有序槽位，关卡生成时将参数冻结到快照的 `Devices` 中。生成和读档时均检查装置与计量条 ID 是否已注册。

槽位的 `X`、`Y` 为战斗场景归一化坐标，取值范围为 [0, 1]。`FirstRound` 从 1 起算，`Interval` 至少为 1，`Damage` 不能为负。

`Hook.BeforeCombatStart` 为每个槽位单独创建实例。敌方回合结束时，`Hook.AfterSideTurnEnd` 按槽位顺序调用 `Activate`，同轮不会重复发动。`BuildVisual` 和 `UpdatePreview` 只负责表现，无场景时也必须能结算。装置不占敌方站位，不参与胜负判定。战斗结束或失败时释放节点。

### 战场共享计量条

在 `BattleGauges/Definitions/` 下继承 `BlackFlowSpireBattleGauge`，提供唯一 ID、来源、容量、持续回合和显示逻辑。框架反射注册定义，按战斗隔离实例。视图只负责表现，未创建视图时数值仍正常结算。

关卡版本通过 `public override IReadOnlyList<string> Gauges => ["BLOOD_DEBT"];` 启用血债。生成节点时将 ID 写入战斗快照。敌人通过 `BloodDebtGauge.For(CombatState)?.Add(1)` 增加血债，通过 `BloodDebtGauge.For(CombatState)?.Active == true` 判断清算。未启用时保持原行动。该机制不自动为全体敌人添加能力。

血债达到 5 时清零，清算期间暂停累计。只消耗开始时已处于清算的敌方回合，两个完整敌方回合后恢复累计。单人黑流战斗中可输入 `blackflowspire_debt` 启用调试，依次输入 `blackflowspire_debt 3` 和 `blackflowspire_debt 2` 检查橙色预警与清算演出。调试只作用于当场战斗。

### 元素损伤与爆发

[元素损伤基类](../BlackFlowSpireCode/Powers/BlackFlowSpireElementalInjuryPower.cs)采用两个 Power。继承 `BlackFlowSpireElementalInjuryPower` 的计数器分别累计，继承 `BlackFlowSpireElementalBurstPower` 的爆发效果负责共享冷却。两个具体类都标注 `[RegisterPower]`。在伤害结算处传入当前选择上下文、实际目标和非负整数损伤量。例如一次造成 250 点狂躁损伤可调用

```csharp
await BlackFlowSpireElementalInjuryPower.Inflict<RampageInjuryPower>(context, target, 250, attacker);
```

- 普通和精英敌人的阈值为 1000，首领为 2000。神经损伤爆发时，首领改受虚弱而不会被眩晕。没有黑流敌人模型的单位沿用原判定，只有首领房的主敌人按首领处理。特殊阈值可覆写 `Threshold`。既支持首次直接爆发，也支持叠层后达到阈值。不同来源共用同一个目标的同种计数器。
- 对照原作 `EPController.OnElementBreak`、`_CreateBrokenBuff`、`_StartEPRecovery` 和 `OnTick`。达到阈值时由 `StartBurst` 施加爆发 Power，随后清空所有元素，包括溢出部分。冷却期间不再累计，结束后各元素从零开始。原版规则见 [PRTS 元素](https://prts.wiki/w/元素)。
- 爆发层数表示剩余自身回合。`TickBurst` 在持有者回合结束时执行，然后基类扣除一层。需要即时伤害的元素可在爆发 Power 的 `AfterApplied` 处理。损伤是减益，爆发作为增益登记，避免神器重复抵消。
- [狂躁](../BlackFlowSpireCode/Powers/RampageInjuryPower.cs)将 15 秒换算为 3 个自身回合，未修改团队攻速。玩家个人能量上限提高 1，回合末基础伤害为 2，每张攻击牌提高 1，跨回合保留，上限 12。多段与同一次出牌的重复打出只计一次。怪物自身每段攻击加 2，回合末基础伤害依次为 7、16、25。双方反噬均使用无来源的 `Unblockable | Unpowered`，仍走尖塔伤害钩子。
- 测试可用 `power BLACK_FLOW_SPIRE_POWER_RAMPAGE_INJURY_POWER 1000 0` 给战斗列表第 0 个单位施加 1000 点损伤。末位为单位索引。

---

## 6. 联机、UI 与验证清单

### 6.1 联机同步约定

- 所有会修改共享状态（地图、行动力、源石锭/金币、零件、藏品、事件进度、理想域状态）的操作，均须经由房主/当前操作员执行并通过 RitsuLib 存档槽与联机动作同步（参考 `Multiplayer/TeamSync.cs` 与 `Persistence/BlackFlowSpireGenerationService.cs`）。
- 战斗中涉及随机数或金币变动时，遵循项目现有的 `StableRandom` / `run.Rng` 与 `TeamSync.RecordGold` 约定，避免客机与房主状态分叉。

### 6.2 UI 与资源约定

- 复用《明日方舟》原版 UI 时，布局、贴图、动画和交互状态应以原版实际表现为准；新增的纯尖塔交互界面（如选牌弹窗）优先贴合《杀戮尖塔 2》原生 UI 风格。
- 新增或替换资源后同步维护 `docs/ASSETS.md` 中的素材索引；Godot 场景与脚本应保留稳定的 `.uid` 文件，避免断链。

### 6.3 提交前验证清单

1. **C# 编译**：按 `README.md` 配置好 `dll/` 后运行 `dotnet build BlackFlowSpire.csproj -c ExportRelease -r win-x64`，确认 0 错误。
2. **Godot PCK 导出**：用 Godot 4.5.1 .NET 打开 `project.godot`，使用 `BlackFlowSpire PCK` 预设导出 `BlackFlowSpire.pck`，确认导出过程无报错、无缺失资源或脚本错误。
3. **游戏内联调验证**：将导出的 `BlackFlowSpire.dll`、`BlackFlowSpire.pck`、`mod_manifest.json` 放入游戏 `mods/BlackFlowSpire/` 目录，可使用内置调试命令快速验证新增内容（均继承 `BlackFlowSpireConsoleCmd`，统一前缀 `blackflowspire_`）：
   - `blackflowspire_collectible list` / `blackflowspire_collectible give 1`
   - `blackflowspire_part list` / `blackflowspire_part give <kind>`
   - `blackflowspire_topia` / `blackflowspire_topia utopia utopia_01`
   - `blackflowspire_hope +10`
   - `blackflowspire_reveal` / `blackflowspire_free_move on`
4. **本地化核对**：确认 `BlackFlowSpire/localization/zhs/` 与 `eng/` 下新增或修改的键名一致、JSON 格式合法。

---

## 7. 开局分队（Squads）

分队沿用基础 ID 保存和同步，效果固定采用原表同一 `normalBandId` 下最高的 `bandLevel`。指挥、特勤、后勤、矛头对应 2、22、5、7，文明开化、开拓者、多边贸易对应 25、26、27。图标编号独立于效果档位。特勤将机械师适配为每名玩家额外一张可重复部署的罕见牌，并为队伍发放结构性原理和两格零件箱容量。

### 新增分队

1. 在 [Squads/Definitions](../BlackFlowSpireCode/Squads/Definitions) 新增一个无参类，继承 [BlackFlowSpireSquadBehavior](../BlackFlowSpireCode/Abstract/Squads/BlackFlowSpireSquadBehavior.cs)。构造参数为正整数 ID 和可选的图标编号。编号沿用原表 `rogue_6_band_` 后缀，0 保留给未选择状态。图标编号和显示顺序默认等于 ID。
2. [注册表](../BlackFlowSpireCode/Squads/BlackFlowSpireSquadRegistry.cs) 自动发现子类并按 `Order` 排序。ID 和顺序分别唯一。单机选择、联机请求和卡片列表共用注册表，所有已注册分队均可选。
3. 在 `BlackFlowSpire/localization/{zhs,eng}/squads.json` 中填写 `BLACK_FLOW_SPIRE.SQUAD.<id>.name` 和 `BLACK_FLOW_SPIRE.SQUAD.<id>.description`。将相应编号及图标加入 [规则测试](../tests/SquadTests.cs) 和 [界面测试](../tests/InitialBandSelection.gd) 的预期数据。

### 触发顺序与状态

- [SquadService](../BlackFlowSpireCode/Squads/Runtime/SquadService.cs) 仅在单机或联机主机上写入选择。联机沿用 `TeamAction.SelectBand`，由当前操作员提交。客机接收主机快照，不重复发放奖励。
- [BlackFlowSpireSquadState](../BlackFlowSpireCode/Squads/BlackFlowSpireSquadState.cs) 随局内存档及楼层快照保存分队编号和最后进入的主区域索引。确认后先调用 `OnSelected`，再补发第一区域的 `OnFloorEntered`。后续主区域在过层结算后调用一次，读档、同层重入、误入奇境不重复触发。仅希望第二层起生效的规则须检查 `context.Map.ActIndex > 0`。
- 回调通过 `SquadContext` 访问地图、探索进度和零件箱。定义实例跨局共享，不存放局内数据。持续效果可通过 `SquadService.Current(state)` 查询当前定义。例如，多边贸易在 `OnSelected` 扩容，开拓者在 `OnFloorEntered` 发放零件。
- 初始藏品、希望与金币由 `SquadService.Select` 统一发放。理想源清除奖励在 `CommitProgress` 中消费，早于行动力耗尽检查。非战斗节点结算还须处理藏品产生的待领取金币。
- 战后和留存招募券共用 `RecruitCosts` 报价。`Specialty` 决定特长券首次直升和行商权重。需要转换战后招募券时，单独启用 `CanConvertBattleTicket` 并实现 `ConvertToColorless`。每名玩家已用的直升次数和最近一次战斗的最终券种随分队状态保存。
- 分队图标放在 `BlackFlowSpire/Images/InitialBand/`。发布前在独立 Godot 项目中挂载 PCK，执行 [分队页面测试](../tests/InitialBandSelection.gd)。

## 8. 初始招募组合（RecruitSets）

1. 在 [RecruitSets/Definitions](../BlackFlowSpireCode/RecruitSets/Definitions) 中为每个组合添加一个继承 [RecruitSet](../BlackFlowSpireCode/Abstract/RecruitSets/RecruitSet.cs) 的无参类。传入唯一正整数编号及三张券，允许重复。省略券种表示随机组合。[注册表](../BlackFlowSpireCode/RecruitSets/RecruitSets.cs) 通过反射发现定义并按编号排列。
2. 在 `localization/{zhs,eng}/recruit_sets.json` 添加 `BLACK_FLOW_SPIRE.RECRUIT_SET.<编号>` 名称，图标放在 `Images/InitialBand/rogue_6_start_<编号>.png`。固定组合的说明按实际券种生成。同步更新 [规则测试](../tests/RecruitSetTests.cs) 和 [页面测试](../tests/InitialBandSelection.gd)。
3. 分队确认时为每名玩家创建独立的 [InitialRecruitment](../BlackFlowSpireCode/Persistence/InitialRecruitment.cs)。[InitialRecruitService](../BlackFlowSpireCode/Runtime/InitialRecruitService.cs) 按玩家处理选择、开券、领牌和放弃。联机由主机串行校验个人请求，各端执行相同的抽牌与入牌动作。当前在队玩家均完成后开放地图。
4. 随机组合从玩家有可用牌的券种中有放回地抽取，随机一个位置限定为有罕见牌的券种。该券指定罕见牌免费。其他费用和首次直升沿用分队规则，战后换券效果不触发。开券时扣希望并保存选项和候选牌，返回后可继续。放弃剩余招募清除未用券，已支付的希望不返还。初始券不能留存，招募直接向原始牌组加牌。
