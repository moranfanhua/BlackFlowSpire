# 素材来源与编辑入口

## 敌人战斗外观

按本机 `artifacts/unpacked/arknights-enemies/enemy-spine-links.json` 的 `spine_folder` 查找骨骼。迫击炮两种变体分别取 `enemy_1024_mortar/spine/1` 与 `spine/2`。关卡中的 `enemy_2133_shdopl_b` 引用 `enemy_2133_shdopl` 本体。

按预制体 `Graphic._animations` 和 `SpineAnimator.PlayAnimationInternal`、`PlayAnimation` 选择动作。朝向参照 `SingleSpineAnimator._UpdateDirection`，受击参照 `SpineAnimator.OnTakeDamage` 的 0.3 秒红色闪烁。[纹理与动画](../BlackFlowSpire/Animations/Enemies)来自 Spine 3.8 骨骼、图集和贴图。合并独立透明通道，按每秒 30 帧记录骨骼求解后的顶点、UV、颜色及三角形绘制顺序，压缩为内嵌在 DLL 中的 `.mesh.gz`。

[EnemyBody](../BlackFlowSpireCode/Enemies/EnemyBody.cs) 播放网格动画。[EnemyVisuals](../BlackFlowSpireCode/Enemies/EnemyVisuals.cs) 经 RitsuLib 的 `TryCreateCreatureVisuals` 创建战斗节点，由 `NCreature.SetAnimationTrigger` 和 `StartDeathAnim` 驱动。每 Unity 单位映射为 180 像素，以脚底为原点，水平翻转至面向玩家。选择框取待机范围，特效中心取 HitPoint，意图放在 HeadPoint 与模型上沿中较高者的上方。[敌人定义](../BlackFlowSpireCode/Enemies/Definitions) 绑定以下动作。

| 预制体 | 待机 | 攻击及 OnAttack 帧（从 0 起） | 死亡 |
| --- | --- | --- | --- |
| [开天汽水瓶·酸辣味](../BlackFlowSpireCode/Enemies/Definitions/SpicyCola.cs) `enemy_10146_nscola_2` | Idle，`spine/1` 网格和挂点同步上移 90 像素模拟悬浮 | Attack 17 | Die，25 帧 |
| [遮天面包机·果酱款](../BlackFlowSpireCode/Enemies/Definitions/JamToaster.cs) `enemy_10147_nsbomb_2` | Idle，`spine/1` 网格和挂点同步上移 90 像素模拟悬浮 | Attack 17，直击和溅射共用 | Die，25 帧 |
| [焦香螺旋桨](../BlackFlowSpireCode/Enemies/Definitions/ToastedRotor.cs) `enemy_10150_nsheat_2` | Idle，`spine/1` 网格和挂点同步上移 90 像素模拟悬浮 | Attack 11，两段旋切只播放一次动画 | Die，40 帧 |
| [行天救护车](../BlackFlowSpireCode/Enemies/Definitions/AirAmbulance.cs) `enemy_10151_nspace_2` | `spine/1` 的 Idle，残骸用 Die_Idle（Wreck_Idle） | Attack 15，治疗与撞击共用 | 首次坠毁用 Die（Crash），残骸销毁用 Die_2（Wreck_Die），各 30 帧 |
| [巡游枯木](../BlackFlowSpireCode/Enemies/Definitions/WanderingDeadwood.cs) `enemy_10064_ftyzss_2` | `spine/1` 的 Idle，隐藏时不透明度 35%，显形播放 Skill（34 帧） | Attack 17 | Die，30 帧 |
| `enemy_10126_rkbomb` | A_Idle / B_Idle | A_Attack / B_Attack 16，Trans 切换形态 | A_Die / B_Die |
| `enemy_1108_uterer` | Idle | Attack 12，啃咬连续播放两次 | Die |
| `enemy_1024_mortar`、`enemy_1024_mortar_2` | Idle_1 | Attack 16 | Die |
| `enemy_1034_laxe` | Idle | Attack 28 | Die |
| `enemy_1073_dscout` | Idle → Skill_Idle | Skill_Begin 12 发出警报，无普攻 | Die |
| `enemy_1075_dmgswd` | Idle | Attack 19，斩击和剑气共用 | Die |
| `enemy_1501_demonk` | Idle | Attack 34，两个目标共用一次攻击 | Die |
| `enemy_1085_sotiwz_3` | Idle | 复用 `enemy_1085_sotiwz/spine/3`，无 Attack，未启用 Rage | Die |
| `enemy_3001_upeopl` | Idle | 乌萨斯平民仅作伪装，破伪装后切换为空植体 | Die |
| `enemy_1256_lyacpa` | Idle | Attack 25、Attack_2 25 | Die_2 |
| `enemy_1325_cbgpro` | Idle | Attack 14 | Die |
| `enemy_2133_shdopl` | Idle | 显形时 Born 对应 Start，随后等待 | Die |
| `enemy_2134_shrshep` | Idle | Attack 12，水弹与水涌共用 | Die |
| `enemy_2137_shsdgo` | Idle | Attack 20，扑附 Skill_Begin → Skill_Loop → Skill_End | Die |
| `enemy_2138_shdbjg`、`enemy_2139_shdbj2` | Idle | Attack 10、16，Combat 16 | Die |

猎犬 proto 使用 `enemies/enemy_2137_shsdgo/prefab.json` 和同目录 `spine/1`。原骨骼 Attack 在第 20 帧触发 OnAttack。原版 Skill_Loop 的 300 帧本体均为空。[HoundProto.Pounce](../BlackFlowSpireCode/Enemies/Definitions/HoundProto.cs) 在扑附和连咬期间隐藏犬身，保留原地红眼、选中框、意图与血条。脱落或连咬结束播放 Skill_End。

扑附使用 `enemy_shsdgo_skill_01_trap_loop` 和 `enemy_shsdgo_skill_01_trap_loop_hit`。后者由 `Skills/Jump/Channeling._castTargetEffects` 引用。反编译的 `Torappu.Battle.Abilities.ChannelingEffectEmitter.OnCastOnTarget` 调用 `BattleController.CreateEffect`，`OnAttackFinished`、`OnTick` 经停止和清理逻辑调用 `Effect.FinishMe`。回合制中由 [HoundAttachmentPower.AttachVisual 和 AfterRemoved](../BlackFlowSpireCode/Powers/HoundAttachmentPower.cs) 管理每次扑附的独立实例。TrapLoop 保留在猎犬站位，TrapLoopHit 跟随目标的 VfxSpawnPosition。移除扑附状态时同时清理两处特效。

[HoundTrap.tscn](../BlackFlowSpire/Animations/Enemies/HoundProto/HoundTrap.tscn) 使用原材质引用的 23 张纹理和两个 Cone001 网格。粒子颜色与尺寸曲线以每秒 30 帧采样。Godot 画布着色器近似原材质的扰动、溶解与渐变，碎屑和拖尾使用预采样轨迹。

### 居民、事件与第四层追猎

下表列出 39 个新增单位和两个可受击装置。每个资源名对应[战斗外观目录](../BlackFlowSpire/Animations/Enemies/)中的同名 `.mesh.gz`、`.png` 和 `.png.import`。网格嵌入程序集，贴图打入 PCK。狙击步兵使用本地解包的第二套骨骼，矿工游击队使用 JSON 骨骼。水汽汽水瓶和指挥终端使用项目自制的静态图及退场动画。

| 单位 | 资源名 | 定义 |
| --- | --- | --- |
| 操戈 | `enemy_10164_tjgxb` | [ArmsBearer](../BlackFlowSpireCode/Enemies/Definitions/ArmsBearer.cs) |
| 秽 | `enemy_1390_dhsbr` | [BlightedFang](../BlackFlowSpireCode/Enemies/Definitions/BlightedFang.cs) |
| 肮 | `enemy_1392_dhshld` | [BlightedGuard](../BlackFlowSpireCode/Enemies/Definitions/BlightedGuard.cs) |
| 指挥终端 | `trap_008_farm` | [CommandTerminal](../BlackFlowSpireCode/Enemies/Definitions/CommandTerminal.cs) |
| 晶玲兽 | `enemy_7027_xbbtl` | [CrystalBeetle](../BlackFlowSpireCode/Enemies/Definitions/CrystalBeetle.cs) |
| 晶珑兽 | `enemy_7028_xbscp` | [CrystalScorpion](../BlackFlowSpireCode/Enemies/Definitions/CrystalScorpion.cs) |
| 底海滑动者 | `enemy_1148_dssbr` | [DeepseaSlider](../BlackFlowSpireCode/Enemies/Definitions/DeepseaSlider.cs) |
| 多利，“羊之主” | `enemy_1545_shpkg` | [Dolly](../BlackFlowSpireCode/Enemies/Definitions/Dolly.cs) |
| 鸭爵 | `enemy_2001_duckmi` | [DuckLord](../BlackFlowSpireCode/Enemies/Definitions/DuckLord.cs) |
| 家族精英弩手 | `enemy_1278_sgbow_2` | [EliteFamilyArcher](../BlackFlowSpireCode/Enemies/Definitions/EliteFamilyArcher.cs) |
| 家族精英士兵 | `enemy_1277_sgman_2` | [EliteFamilySoldier](../BlackFlowSpireCode/Enemies/Definitions/EliteFamilySoldier.cs) |
| 寻路者精锐术师 | `enemy_1214_mtrmgc_2` | [ElitePathfinderCaster](../BlackFlowSpireCode/Enemies/Definitions/ElitePathfinderCaster.cs) |
| 简饲源石虫 | `enemy_10001_trslim` | [FarmedSlug](../BlackFlowSpireCode/Enemies/Definitions/FarmedSlug.cs) |
| 街头火舞艺人 | `enemy_10033_cnvbsk` | [FireDancer](../BlackFlowSpireCode/Enemies/Definitions/FireDancer.cs) |
| 街头火舞明星 | `enemy_10033_cnvbsk_2` | [FireStar](../BlackFlowSpireCode/Enemies/Definitions/FireStar.cs) |
| 始海穿刺者 | `enemy_1153_dsexcu` | [FirstseaPiercer](../BlackFlowSpireCode/Enemies/Definitions/FirstseaPiercer.cs) |
| 无忧货运帮手 | `enemy_10075_mpwrj` | [FreightHelper](../BlackFlowSpireCode/Enemies/Definitions/FreightHelper.cs) |
| “好朋友” | `enemy_1351_yhhshp` | [GoodFriend](../BlackFlowSpireCode/Enemies/Definitions/GoodFriend.cs) |
| 高普尼克 | `enemy_2002_bearmi` | [Gopnik](../BlackFlowSpireCode/Enemies/Definitions/Gopnik.cs) |
| 矿工游击队 | `enemy_3010_mcreep` | [GuerrillaMiner](../BlackFlowSpireCode/Enemies/Definitions/GuerrillaMiner.cs) |
| 异质源石虫·α | `enemy_10126_rkbomb_2` | [HeterogeneousSlugAlpha](../BlackFlowSpireCode/Enemies/Definitions/HeterogeneousSlugAlpha.cs) |
| 猎狗pro | `enemy_1000_gopro_2` | [HoundPro](../BlackFlowSpireCode/Enemies/Definitions/HoundPro.cs) |
| 伊利昂的木驮兽 | `enemy_10159_mntrjn` | [IlionPackBeast](../BlackFlowSpireCode/Enemies/Definitions/IlionPackBeast.cs) |
| 异光体集养者 | `enemy_1436_dsdivi_2` | [IridescentGatherer](../BlackFlowSpireCode/Enemies/Definitions/IridescentGatherer.cs) |
| 异光体掠食者 | `enemy_1433_dsbasi_2` | [IridescentPredator](../BlackFlowSpireCode/Enemies/Definitions/IridescentPredator.cs) |
| 异光体孽生者 | `enemy_1439_dslntf_2` | [IridescentSpawn](../BlackFlowSpireCode/Enemies/Definitions/IridescentSpawn.cs) |
| 热烈舞团领舞者 | `enemy_10035_cnvdnc_2` | [LeadDancer](../BlackFlowSpireCode/Enemies/Definitions/LeadDancer.cs) |
| 自制投石机 | `enemy_10162_mnctpt` | [MakeshiftCatapult](../BlackFlowSpireCode/Enemies/Definitions/MakeshiftCatapult.cs) |
| 巡游爵士乐手 | `enemy_10034_cnvsax_2` | [ParadeJazzman](../BlackFlowSpireCode/Enemies/Definitions/ParadeJazzman.cs) |
| 囊海爬行者 | `enemy_1152_dsurch` | [SacseaCrawler](../BlackFlowSpireCode/Enemies/Definitions/SacseaCrawler.cs) |
| 萨卡兹积怨者 | `enemy_1074_dbskar` | [SarkazGrudgebearer](../BlackFlowSpireCode/Enemies/Definitions/SarkazGrudgebearer.cs) |
| 家族暗影灭迹人 | `enemy_1283_sgkill_2` | [ShadowCleaner](../BlackFlowSpireCode/Enemies/Definitions/ShadowCleaner.cs) |
| 壳海狂奔者 | `enemy_1147_dshond` | [ShellseaRunner](../BlackFlowSpireCode/Enemies/Definitions/ShellseaRunner.cs) |
| 圆仔 | `enemy_2085_skzjxd` | [ShieldedCub](../BlackFlowSpireCode/Enemies/Definitions/ShieldedCub.cs) |
| 狙击步兵 | `enemy_1047_sagent` | [SniperInfantry](../BlackFlowSpireCode/Enemies/Definitions/SniperInfantry.cs) |
| 温泉“流浪汉” | `enemy_1346_ynshp` | [SpringDrifter](../BlackFlowSpireCode/Enemies/Definitions/SpringDrifter.cs) |
| 水汽汽水瓶 | `trap_123_stmbot` | [SteamBottle](../BlackFlowSpireCode/Enemies/Definitions/SteamBottle.cs) |
| 风情街“星术师” | `enemy_1350_mgcshp` | [StreetAstrologer](../BlackFlowSpireCode/Enemies/Definitions/StreetAstrologer.cs) |
| 风情街“飞空员” | `enemy_1347_fyshp` | [StreetAviator](../BlackFlowSpireCode/Enemies/Definitions/StreetAviator.cs) |
| 流泪小子 | `enemy_2034_sythef` | [WeepingThief](../BlackFlowSpireCode/Enemies/Definitions/WeepingThief.cs) |
| 扎罗，“狼之主” | `enemy_1535_wlfmster` | [Zaaro](../BlackFlowSpireCode/Enemies/Definitions/Zaaro.cs) |

[事件背景目录](../BlackFlowSpire/Images/Events/Incident/)对应本地故事背景资源。主地图和误入奇境中的「洞中宝」共用一张图。

| 事件 | 背景文件 |
| --- | --- |
| 思乡心切 | `pic_rogue_6_1.png` |
| 划算买卖 | `pic_rogue_6_2.png` |
| 鸭托邦 | `pic_rogue_6_3.png` |
| 传奇团伙 | `pic_rogue_6_4.png` |
| 湖中仙女 | `pic_rogue_6_5.png` |
| 洞中宝 | `pic_rogue_6_6.png` |
| 黑诞 | `pic_rogue_6_15.png` |

### 光荣远征的敌人与赤金条

读取本地解包目录 `artifacts/unpacked/arknights-enemies/enemies/` 的 `prefab.json`、`spine/1` 骨骼和图集，按 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。

| 原始 ID | 动作与实现 |
| --- | --- |
| `enemy_2140_shsgzd` | `DeLeon` 按 Fly 和 DownAnim 的动画键映射 Change_a、Change_b。空中使用 Idle_b、Attack_b、Die_b，轰炸取 Attack_b 第 14 帧 OnAttack。满载而归按 Exit 的 Skill_a 和飞行形态映射 Skill_b 播放，共 65 帧。 |
| `enemy_2142_shsggd` | `GoldBarDevice` 使用 `GoldBarTarget` 承接原生选牌目标与状态提示，静态 Idle 保留一帧。装置无攻击动作，不按回合自动离场。 |
| `enemy_10043_sailor` | `AdventureSailor` 以 Start_B 入场，刀击、冲刺与传送后的追击均在 Attack 第 15 帧命中。 |
| `enemy_10044_wintun` | `BrinePromoter` 首次砸桶取 Attack 第 21 帧，之后切换 B_Idle、B_Die 和第 14 帧命中的 B_Attack。水手与推荐者均可由空植体伪装，独立记录行动。 |
| `enemy_10047_shrknt` | `BlastSeeker` 将 1_Skill_1 拆成蓄力和爆破。前 120 帧以四倍速播放，停在蓄力姿势；后 63 帧从第 120 帧继续，原始第 150 帧 OnAttack 对应爆破第 30 帧。失衡取消时播放 1_Skill_2。 |
| `enemy_10048_prtsld`、`enemy_10048_prtsld_2` | `BloodyChef` 和 `HorrificChef` 使用各自的图集和骨骼，每段切割均取 Attack 第 26 帧。 |

### 铁腕迷思的敌人

从本地解包目录 `artifacts/unpacked/arknights-enemies/enemies/` 读取各自的 `prefab.json`（`Graphic._animations`、缩放、`HeadPoint`、`HitPoint`）及 Spine 骨骼和图集，按 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。除反装甲步兵组长外均使用各自的 `spine/1`。命中帧取自 OnAttack 事件。

| 原始 ID | 动作与实现 |
| --- | --- |
| `enemy_1140_merhd` | `TacticalHound` 撕咬、飞扑第 12 帧。 |
| `enemy_1141_merbow` | `TacticalCrossbowman` 以 Skill 呼叫破片，射击第 14 帧。 |
| `enemy_1143_merrpg`、`enemy_1143_merrpg_2` | `AntiArmorInfantry`、`AntiArmorInfantryLeader` 榴弹第 15 帧，发射后切换 Melee_ 形态（Idle_B、Attack_B、Die_B），近击第 12 帧。组长骨骼和贴图来自 `enemy_1143_merrpg/spine/2`。 |
| `enemy_1144_merlgd` | `WarGhost` 首击和背刺第 24 帧，首次半血呼叫铁砧。 |
| `enemy_1145_atkspd` | `FragmentDrone` 第 1 帧发射，两段榴弹共用一次 Attack 动画。 |
| `enemy_1146_defspd` | `AnvilDrone` 资源只提供待机、移动和死亡动作，支援时保持 Idle。 |

### 圆石技艺的敌人

从本地解包目录 `artifacts/unpacked/arknights-enemies/enemies/` 读取各自的 `prefab.json`（`Graphic._animations`、缩放、`HeadPoint`、`HitPoint`）和 Spine 资源，按 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。除传令兵组长外均使用各自的 `spine/1`。攻击帧取自 OnAttack 事件。

| 原始 ID | 动作与实现 |
| --- | --- |
| `enemy_10221_agporc_2` | `OveractingChild` 攻击第 16 帧，失衡播放 A_Trans，后续使用 B_Idle、B_Attack、B_Die。 |
| `enemy_10224_agmess_2` | `GreatCloak` 使用 Idle_A、Attack_A、Die_A，全体攻击第 12 帧。攻击结算后立即撤退。撤退或被击杀后，仅在敌方回合开始时补位，主力及其援军耗尽后停止。 |
| `enemy_10228_agball_2` | `Glutton` 攻击第 13 帧。摔倒播放 Dizzy_Begin、Dizzy_Loop（映射为 Dizzy_Idle），跳过行动后播放 Dizzy_End。 |
| `enemy_10229_agactr_2` | `FlashingChef` 切割第 22 帧，空植体通过 `HollowPlant.DisguisedAs<FlashingChef>()` 复用外观和行动。 |
| `enemy_1080_sotidp_2` | `GuerrillaHeraldLeader` 跨目录读取 `enemy_1080_sotidp/spine/2` 骨骼和分离透明通道贴图，攻击第 12 帧。 |

### 黑色逆流的敌人

从本地解包目录 `artifacts/unpacked/arknights-enemies/enemies/` 读取各自的 `prefab.json`（`Graphic._animations`、缩放、`HeadPoint`、`HitPoint`）和 Spine 资源，按 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。命中帧取自 OnAttack 事件。

| 原始 ID | 动作与实现 |
| --- | --- |
| `enemy_10107_mjcdog_2` | `SlumberCompanion` 使用 `spine/1`，Born 映射到 Start。撕咬第 42 帧，搬运时播放 AtoB 并切换 B_Idle。 |
| `enemy_1049_eagent` | `SpecialAgent` 使用 `spine/2` 的完整骨骼和分离透明通道贴图。刺击第 16 帧。空植体通过 `HollowPlant.DisguisedAs<SpecialAgent>()` 复用外观与行动。 |
| `enemy_1404_msnip_2`、`enemy_1404_msnip_2_b` | `HeavyCrossbowHunter` 与 `HeavyCrossbowHunterVariant` 共用前者的 `spine/1`。瞄准播放 Skill_Begin、Skill_Loop（映射为 Skill_Idle），发射在 Skill_End 第 2 帧。 |

### 焦土之家的敌人

从本地解包目录 `artifacts/unpacked/arknights-enemies/enemies/` 读取各自的 `prefab.json`（`Graphic._animations`、缩放、`HeadPoint`、`HitPoint`）、Spine 骨骼和分离透明通道贴图，按 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。食腐使徒和枯朽吞噬者取 `spine/1`，其余取 `spine/2`。攻击按 OnAttack 事件结算。

| 原始 ID | 动作与实现 |
| --- | --- |
| `enemy_1222_dpvt_2` | `SarkazHeirLeader` 挥击第 35 帧，死亡后生成仁慈之触。 |
| `enemy_1226_dklord_2` | `SarkazWrathBearer` 怒击、挥斩第 31 帧，死亡后生成慷慨之赐。 |
| `enemy_1220_dzoms_2`、`enemy_1221_dzomg_2` | `MercifulTouch`、`GenerousGift` 以 Born 入场，触击分别在第 12、21 帧。 |
| `enemy_1224_dsuply_2` | `SarkazSupplyTruck` 撞击第 13 帧。 |
| `enemy_1266_nhapos` | `CarrionApostle` 以 Born 入场，喷吐、撕咬第 29 帧。 |
| `enemy_1268_nhnrs_2` | `WitheredCasterLeader` 咒弹第 16 帧。治疗播放 Skill_Begin、Skill_Loop（映射为 Skill_Idle）、Skill_End。 |
| `enemy_1271_nhkodo`、`enemy_1271_nhkodo_2` | `WitheredDevourer`、`WitheredAbsorber` 用 Attack_A 吞牌，空腹时用 Attack_A2 攻击。持牌时切换到 Full_ 形态（Idle_B、Attack_B、Die_B），攻击均在第 25 帧。 |

### 趁火打劫的敌人

从本地解包目录 `artifacts/unpacked/arknights-enemies/enemies/` 下三个敌人的 `prefab.json` 读取 `Graphic._animations`、缩放、`HeadPoint` 和 `HitPoint`，使用各自的 `spine/1` 骨骼与分离透明通道贴图，按 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。命中帧取自 OnAttack 事件。

| 原始 ID | 动作与实现 |
|---|---|
| `enemy_1353_esabr` | [匪帮混混](../BlackFlowSpireCode/Enemies/Definitions/GangThug.cs)的 Attack 第 12 帧命中。过载三连击只播放一次攻击动画。 |
| `enemy_1357_erob` | [匪帮斧手](../BlackFlowSpireCode/Enemies/Definitions/GangAxeman.cs)的 Attack 第 40 帧命中。普通斧击后按战斗 ID 顺序抽取能量。 |
| `enemy_1356_egun` | [匪帮射手](../BlackFlowSpireCode/Enemies/Definitions/GangShooter.cs)的 Attack 第 13 帧命中，过载扫射使用 Skill 第 8 帧。空植体沿用射手外观和动作。 |

[匪帮能量](../BlackFlowSpireCode/Powers/GangEnergyPower.cs)复用原生 HighVoltagePower 图标。能量归实际出场单位所有，[匪帮敌人基类](../BlackFlowSpireCode/Abstract/Combat/BlackFlowSpireGangEnemy.cs)在伪装揭露时移除该能力。辐能源石虫死亡时可给真身和伪装体分别充能。

### 辟路行进的敌人

三种敌人使用本地解包目录 `artifacts/unpacked/arknights-enemies/enemies/` 下各自的 `prefab.json` 和 `spine/1`。按 `Graphic._animations` 映射动作，读取 `HeadPoint` 和 `HitPoint` 挂点，合并独立透明通道，以 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。命中时刻取自 OnAttack 事件。

| 原始 ID | 动作与实现 |
|---|---|
| `enemy_1076_bsthmr` | [爆破攻坚手](../BlackFlowSpireCode/Enemies/Definitions/Demolitionist.cs)的 Attack 第 48 帧命中。爆破复用邻座溅射，装药时获得格挡。 |
| `enemy_1111_ucommd` | [乌萨斯突击者](../BlackFlowSpireCode/Enemies/Definitions/UrsusRaider.cs)的 Attack_01 对应 Attack 第 17 帧，Attack_02 对应 Combat 第 18 帧。射击伪装平民与远射共用后者，死亡动作长 27 帧。 |
| `enemy_1113_empace` | [帝国前锋精锐](../BlackFlowSpireCode/Enemies/Definitions/ImperialStriker.cs)的 Attack_01 对应 Attack_1_Loop 第 15 帧，Attack_02 对应 Attack_2 第 31 帧。生命首次降到一半以下时获得力量。 |

### 生存习性的敌人

从本地解包目录 `artifacts/unpacked/arknights-enemies/enemies/` 读取各预制体的 `Graphic._animations`、缩放、`HeadPoint` 和 `HitPoint`。合并独立透明通道，按 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。命中帧取自 Attack 的 OnAttack 事件。

| 骨骼 | 动作与实现 |
|---|---|
| `enemy_1303_mhshep/spine/2` | [亢角兽](../BlackFlowSpireCode/Enemies/Definitions/RagingHornbeast.cs)使用实际出场 ID `enemy_1303_mhshep_2b`，预制体键为 `enemy_1303_mhshep_2`。顶撞与防御攻击均在第 11 帧命中。 |
| `enemy_1307_mhrhcr/spine/2` | [坚岩冠兽](../BlackFlowSpireCode/Enemies/Definitions/StoneCrown.cs)第 15 帧命中。[坚岩冠](../BlackFlowSpireCode/Powers/CrownGuardPower.cs)在首次入场与转身结束后生效。 |
| `enemy_1309_mhboar/spine/2` | [狂暴凶豕兽](../BlackFlowSpireCode/Enemies/Definitions/RagingBoar.cs)第 7 帧命中。[蓄势](../BlackFlowSpireCode/Powers/BoarChargePower.cs)期间将 12 帧的 Move 作为 Run_Idle 循环播放。空植体在揭露时移除自身的蓄势。 |

### 预算否决的敌人

从本地解包目录 `artifacts/unpacked/arknights-enemies/enemies/` 的对应 `prefab.json` 读取 `Graphic._animations`、缩放、`HeadPoint` 和 `HitPoint`。按 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。两种飞空员共用同一预制体和网格。

| 骨骼 | 动作与实现 |
|---|---|
| `enemy_1263_durbus/spine/1`、`enemy_1263_durbus/spine/2` | [全封闭沙滩车](../BlackFlowSpireCode/Enemies/Definitions/BeachBuggy.cs)与[竞赛级沙滩车](../BlackFlowSpireCode/Enemies/Definitions/RacingBuggy.cs)的 Attack 均在第 38 帧命中。死亡分别为 30 帧与 21 帧。 |
| `enemy_1347_fyshp_2/spine/1` | [满天飞空员](../BlackFlowSpireCode/Enemies/Definitions/StreetPilot.cs)使用 Idle 悬浮，空中射击复用上移 53 像素的 B_Attack，落地射击使用原高度，均在第 15 帧命中，合体后切换 C_Idle、C_Attack（第 16 帧命中）和 C_Die。[独飞变体](../BlackFlowSpireCode/Enemies/Definitions/SoloStreetPilot.cs)使用 Stun 对应的 B_Start 落地，B_Idle 待机。 |
| `enemy_1345_tplamb_2/spine/1` | [健美操盘手](../BlackFlowSpireCode/Enemies/Definitions/FitnessOperator.cs)的 Attack 在第 16 帧命中。复用普通操盘手的掌击表现、死亡特效和洋红蒸汽。 |
| `enemy_2135_shkrbt` | [聆风猎手](../BlackFlowSpireCode/Enemies/Definitions/WindHunter.cs)与伪装体共用追击动作。锁定目标保存在各自的 [WindChasePower](../BlackFlowSpireCode/Powers/WindChasePower.cs)，揭露时移除。 |

### 毛绒游戏的敌人与洋红蒸汽

- 温泉“淘气包”、风情街“操盘手”、城市“风行者”分别使用 `enemy_1344_ddlamb`、`enemy_1345_tplamb`、`enemy_1348_rllamb` 的 `spine/1` 骨骼及分离透明通道贴图。按 30 fps 烘焙到 `Animations/Enemies/`，攻击事件分别位于第 10、16、20 帧。命中和死亡表现位于 `Enemies/Wool/`。风行者的 `Talents/Dye` 下两组 Boom 引用对应 [UrbanWindrunner](../BlackFlowSpireCode/Enemies/Definitions/UrbanWindrunner.cs) 死亡时生成的两个单位。
- `level_rogue6_c-1-b` 的 `env_007_act27side` 和 `act27sisde_enemy_global_buff` 对应蒸汽机制。反编译索引可定位到 `Act27SideBattleManager._InitPredefinedSteam` 和 `ToggleTileSideType`，没有方法体。按 `mapeff_v042_vapour` 的 `OnPink`、`OnEnd`、`pink_birth_01` 和 `pink_loop` 资源，在 [MagentaSteam](../BlackFlowSpireCode/BattleEnvironments/Definitions/MagentaSteam.cs) 中用 Godot 粒子与着色器重建，复用 `smoke_63`、`flow_69`、`flow_71_3`。原版地格范围改为敌方区域，持续时间和伤害倍率按回合制设计。

### 血夜回魂的家族敌人

三者使用各自战斗预制体关联的 `spine/1`，合并独立透明通道，以 30 帧每秒采样。攻击时点取自 Spine 的 `OnAttack` 事件。[Family](../BlackFlowSpire/Animations/Enemies/Family) 保留解包特效贴图，使用 Godot 粒子近似还原起手、命中和死亡效果。血债由关卡启用，敌人不会自行创建横条。

- [家族士兵](../BlackFlowSpireCode/Enemies/Definitions/FamilySoldier.cs) 使用 `enemy_1277_sgman`，第 17 帧挥刀，命中与死亡效果对应 `enemy_sgman_attack_hit_01`、`enemy_sgman_die_01`。将 `DeathRattle.sp` 换算为 1 点血债，死亡被阻止时不增加。
- [家族灭迹人](../BlackFlowSpireCode/Enemies/Definitions/FamilyCleaner.cs) 使用 `enemy_1283_sgkill`，第 12 帧刺杀，起手和命中使用 `enemy_sgkill_attack_01_start`、`enemy_sgkill_attack_01_hit`。第一动隐匿并降低模型不透明度，第二动刺杀，清算时向同一目标追击，整次行动结束后解除隐匿。尖塔 `AttackCommand.Execute` 只按存活过滤候选者，[BlackFlowSpireAttackTargetsPatch](../BlackFlowSpireCode/Combat/TargetedAttack.cs) 在 `GetPossibleTargets` 中同步检查黑流敌人的可命中状态。
- [家族专用轿车](../BlackFlowSpireCode/Enemies/Definitions/FamilyCar.cs) 使用 `enemy_1281_sgcar`，冲撞第 19 帧命中。冲撞与死亡表现对应 `enemy_sgcar_attack`、`enemy_sgcar_hit` 和 `enemy_sgcar_die_1/2`。按预制体的 `Die → Die_2` 动作替换和 `DeathRattle.attack@cnt`，曾被完全格挡的轿车死亡时在第 20 帧卸下 3 名士兵。尖塔 `CreatureCmd.Kill` 在移除敌人之前执行 `Hook.AfterDeath`，此时完成增援，避免提前判胜。

### 内测版自助出餐终端、迷茫的修理小助手与转译基底·α

三者均使用战斗预制体关联的 `spine/1` 图集与网格，按 30 帧每秒采样到 [Enemies](../BlackFlowSpire/Animations/Enemies)。以下帧号来自 Spine 事件，回合节奏与数值为尖塔化设计。

- [内测版自助出餐终端](../BlackFlowSpireCode/Enemies/Definitions/MealTerminal.cs) 对应 `enemy_10077_mpbarr`。原版数据库技能 `Spawn` 的 `enemy_key` 指向 `enemy_10073_mpcar`。在 `Skill` 第 27 帧调用尖塔 `CreatureCmd.Add<RepairAssistant>`，每次召唤一台，不检查在场数和累计次数。随后自护 8，再在 `Attack` 第 20 帧发动群攻 6，循环执行。
- [迷茫的修理小助手](../BlackFlowSpireCode/Enemies/Definitions/RepairAssistant.cs) 对应 `enemy_10073_mpcar`。首动寻路，次动修复缺失生命最多的存活终端 6 点，同值按战斗 ID 排序。没有终端则自护 4。修复和冲撞使用 `Attack` 第 14 帧，冲撞 6 在 `AfterAttack` 中报废，完全格挡也会报废。
- [转译基底·α](../BlackFlowSpireCode/Enemies/Definitions/TranslationBaseAlpha.cs) 对应 `enemy_10081_mpplai`。按预制体 `ChangeToB/C/D` 选取 `A_Die_B/C/D` 切换动画。初始形态没有独立死亡动作，使用 `A_Die_C`。在 `AfterDamageReceived` 分开累计实际造成生命损失的攻击与非攻击段数，先达到 4 段的一类立即决定形态。B 形态连击 4×2，D 形态群攻 7，均在攻击第 20 帧命中。两动观察后到第三动仍未变形则进入 C 形态，自护 10，之后每动撞击 9。C 没有独立攻击动画，撞击播放一次 `C_Move`。

### 提亚卡乌、雷遁忍者、游击队与异质裂兽

下表的 ID 省略 `enemy_` 前缀。各自的战斗预制体关联到 [Enemies](../BlackFlowSpire/Animations/Enemies) 下同名的图集和网格。以 30 帧每秒采样 Spine 动作，攻击帧取自 `Attack` 的事件。[JungleVisuals.Attack](../BlackFlowSpireCode/Enemies/JungleVisuals.cs) 将起手特效放在施放者脚下，命中特效放在目标受击点。[Jungle](../BlackFlowSpire/Animations/Enemies/Jungle) 内的场景使用解包贴图和粒子参数，在 Godot 中近似还原原版效果。

| 预制体 ID | 实现 | 攻击帧 | 原特效 |
| --- | --- | --- | --- |
| `1093_ccsbr` | [提亚卡乌战士](../BlackFlowSpireCode/Enemies/Definitions/TiacauhWarrior.cs) | 24 | `enemy_ccsbr_attack_01_hit` |
| `1095_ccripr` | [提亚卡乌好战者](../BlackFlowSpireCode/Enemies/Definitions/TiacauhBrave.cs) | 10 | `enemy_ccripr_attack_01_start`、`hit` |
| `10113_ymgung` | [雷遁忍者](../BlackFlowSpireCode/Enemies/Definitions/LightningNinja.cs) | 14 | 空中动作取自 `Jump` |
| `1078_sotisc`、`1078_sotisc_2` | [游击队战士](../BlackFlowSpireCode/Enemies/Definitions/GuerrillaFighter.cs)、[组长](../BlackFlowSpireCode/Enemies/Definitions/GuerrillaLeader.cs) | 12 | `common_enemy_hit_01` |
| `1082_soticn` | [游击队迫击炮兵](../BlackFlowSpireCode/Enemies/Definitions/GuerrillaMortar.cs) | 16 | `mortar_attack_01_start`、`hit` |
| `10127_rkmbst` | [异质裂兽](../BlackFlowSpireCode/Enemies/Definitions/HeterogeneousBeast.cs) | 24 | `enemy_rkmbst_attack_start_01`、`hit_01` |

提亚卡乌战士沿 `spine/1` 的 SkeletonData 跨包引用解析骨骼与图集。雷遁忍者将 `Jump` 第 0–13 帧作为起跳，第 14–18 帧往返播放作为空中待机，第 14–59 帧用于落地，在原动作第 53 帧落地命中。[EnemyVisuals.SetAnchorOffset](../BlackFlowSpireCode/Enemies/EnemyVisuals.cs) 按空中脚底高度调整锚点，复用尖塔 `NCreature.UpdateBounds(Node)` 同步选中框、准星与意图。血条仍遵循尖塔布局，固定在地面。

完全格挡后的动作、力量追击和装填规则均为回合制适配。异质裂兽通过 `BreakShell` 播放 `Trans` 并切换到 `B_` 动作组，破壳条件留给矿工机制。外壳复用 [BlackFlowSpireShellPower](../BlackFlowSpireCode/Powers/BlackFlowSpireShellPower.cs) 的减伤与嘲讽，反伤仅属于异质源石虫。

### 二层追猎 · 易燃隐患

按各自 `prefab.json` 的 `Graphic`、`HeadPoint` 和 `HitPoint` 还原缩放、动作映射和挂点，结合 Spine 骨骼及分离透明通道，以 30 FPS 导出[敌人图集和网格](../BlackFlowSpire/Animations/Enemies/)。四个模型均使用 `Idle`、`Attack` 和 `Die`，命中帧取自 `OnAttack`。

| 模型 | 源 ID | 动作和接入位置 |
|---|---|---|
| [炽焰源石虫](../BlackFlowSpireCode/Enemies/Definitions/BlazingSlug.cs) | `enemy_1305_mhslim_2` | 使用 `enemy_1305_mhslim/spine/2`。第 20 帧命中，破防时调用 `BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>`。 |
| [高能源石虫·α](../BlackFlowSpireCode/Enemies/Definitions/VolatileSlugAlpha.cs) | `enemy_1021_bslime_2` | 使用 `enemy_1021_bslime/spine/2`。与普通型同在第 14 帧命中，复用 `SlugExplosionPower.AfterDeath`。 |
| [磐蟹](../BlackFlowSpireCode/Enemies/Definitions/RockCrab.cs) | `enemy_1016_diaman` | 第 12 帧命中，死亡动画 36 帧。`HardCarapacePower.ModifyDamageAdditive` 逐段减伤。 |
| [“庞贝”](../BlackFlowSpireCode/Enemies/Definitions/Pompeii.cs) | `enemy_1050_lslime` | 第 32 帧命中。岩浆爆发叠加尖塔 `NFireSmokePuffVfx.Create`，喷射使用独立的 `LavaBurnPower`。半血时通过 `MonsterModel.SetMoveImmediate` 更新意图。 |

坚硬甲壳、熔岩灼烧和熔岩沸腾分别复用尖塔 `HardenedShellPower`、`FlameBarrierPower` 和 `EnragePower` 的大小图标。

### 二层追猎 · 一视同仁

[撼地遗众](../BlackFlowSpireCode/Enemies/Definitions/Earthshaker.cs) 和 [狂躁异质裂兽](../BlackFlowSpireCode/Enemies/Definitions/FrenziedBeast.cs) 取各自 `prefab.json` 的 `Graphic` 动作映射、`HeadPoint` 和 `HitPoint`，按 30 FPS 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。

| 源 ID | 动作和事件 |
|---|---|
| `enemy_2136_shcolo` | 读取 Spine 二进制骨骼。`Attack` 第 74 帧命中，`Die` 长 75 帧。每段攻击独立计入崩解，完全格挡也计数。 |
| `enemy_1571_mirbst` | 读取 Spine JSON 骨骼。`Attack` 第 19、26 帧有命中事件，二连击只播放一次动画。逃窜使用 `Move_2_Begin` 和循环的 `Move_2`（导出为 `Run_Idle`），原地保留血条和受击区域。横扫使用 `Attack_2` 第 24 帧，落石使用 `Skill` 第 66 帧。 |

原关卡 `level_rogue6_c-4` 的 `RunController`、`HpRatioCtrl` 和 `M2LimitCrazyBonus` 分别提供第一形态的时间和半血阈值、20% 生命下限和第二形态强化时间。[BeastCycle](../BlackFlowSpireCode/Combat/HuntRules.cs) 按实际行动推进 6、2、3 次倒计时。空植体只使用第一形态攻击，揭露时清理其标记。

尖塔 `NCreature` 通过 `%HealthBar` 挂载 `NCreatureStateDisplay`，后者通过自己的 `%HealthBar` 获取 `NHealthBar`。`NHealthBar.SetHpBarContainerSizeWithOffsets` 控制血条宽度。[BeastRagePower.DrawTimer](../BlackFlowSpireCode/Powers/BeastRagePower.cs) 在 `HpBarContainer` 下沿添加随宽度变化的分段条，橙色表示狂怒、蓝色表示逃窜、红色表示极限狂怒。平静时移除。崩解、狂怒、猎物标记、眩晕分别使用尖塔 `ThornsPower`、`EnragePower`、`VulnerablePower`、`ChainsOfBindingPower` 的状态图标。

### 二层追猎 · 咩的朋友与外显尖牙

六个敌人的 `prefab.json` 提供 `Graphic` 动作映射、缩放、`HitPoint` 和 `HeadPoint`。按 30 FPS 采样对应 Spine 骨骼，生成[敌人动画](../BlackFlowSpire/Animations/Enemies/)中的同名图集与网格。下表命中帧取自 `OnAttack` 事件。

| 模型 | 源 ID | 动作与接入位置 |
|---|---|---|
| [角兽](../BlackFlowSpireCode/Enemies/Definitions/Hornbeast.cs) | `enemy_1303_mhshep` | 休憩时播放 `Idle`，冲撞 `Attack` 第 11 帧命中。`HerdRestPower` 在 `CreatureCmd.Damage` 的 `BeforeDamageReceived` 阶段唤醒同类，涵盖致命一击和完全格挡。 |
| [打手](../BlackFlowSpireCode/Enemies/Definitions/Brawler.cs)、[精干打手](../BlackFlowSpireCode/Enemies/Definitions/SkilledBrawler.cs) | `enemy_1056_ganwar`、`enemy_1056_ganwar_2` | 各自的 `Attack` 在第 4 帧命中，每一拳单独播放。 |
| [家族术师](../BlackFlowSpireCode/Enemies/Definitions/FamilyCaster.cs)、[家族精英术师](../BlackFlowSpireCode/Enemies/Definitions/EliteFamilyCaster.cs) | `enemy_1280_sgmag`、`enemy_1280_sgmag_2` | `Attack` 第 14 帧命中。煽动仇恨使用 `Skill_Begin` → `Skill_Loop`（导出为 `Skill_Idle`）→ `Skill_End`。空植体复用术师动作。 |
| [阿格尼尔神父](../BlackFlowSpireCode/Enemies/Definitions/AgnirPriest.cs) | `enemy_1284_sgprst` | 普通射击用 `Attack` 第 23 帧，清算齐射用 `Skill` 第 43 帧，`Die` 长 65 帧。 |

[血债账款](../BlackFlowSpireCode/BattleGauges/Definitions/BloodDebtGauge.cs)由关卡启用。`BattleGaugeRuntime.Enable` 监听清算切换，通过尖塔 `MonsterModel.SetMoveImmediate` 替换待执行动作。休憩、穿甲弹药、清算者分别复用尖塔 `AsleepPower`、`ArsenalPower`、`RitualPower` 的大小图标。

### 本性难移

三个模型均可由 `HollowPlant` 伪装。以各自 `prefab.json` 的 `Graphic`、`HitPoint`、`HeadPoint` 为准，按 30 FPS 采样本地 Spine 文件，输出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。三个模型共用 `EnemyBody.SetForm` 切换动作，保留各自的 `Idle` 和 `Die`。

| 模型 | 源 ID | 动作与接入位置 |
|---|---|---|
| [萨卡兹术师](../BlackFlowSpireCode/Enemies/Definitions/SarkazCaster.cs) | `enemy_1022_dmage` | `Attack` 第 30 帧命中。枷锁使用 `Skill_Begin`（26 帧）→ `Skill_Loop`（导出为 `Skill_Idle`）→ `Skill_End`。 |
| [萨卡兹穿刺手](../BlackFlowSpireCode/Enemies/Definitions/SarkazLancer.cs) | `enemy_1072_dlancer` | `Move` 导出为 `Run_Idle`，助跑期间循环。突刺只移动模型，`Attack` 第 4 帧命中。 |
| [稳定态萨卡兹术师结晶](../BlackFlowSpireCode/Enemies/Definitions/StableSarkazCasterCrystal.cs) | `enemy_10079_mpmage` | 蓄能使用 `Skill_Begin` → `Skill_Loop`（导出为 `Skill_Idle`），封锁时播放 `Skill_End`，每三次行动重复。 |

状态图标通过原版 `PowerModel.PackedIconPath` 和 `ResolvedBigIconPath` 复用，枷锁、冲锋、蓄能、能量封锁分别取自 `ChainsOfBindingPower`、`VigorPower`、`ExplosivePower`、`SlowPower`。

### 无主地和木本玉米

原始预制体取各敌人目录下的 `prefab.json`，按 `Graphic` 的骨骼、缩放和动作映射，结合 `HitPoint`、`HeadPoint` 导出到[敌人动画目录](../BlackFlowSpire/Animations/Enemies/)。下表命中帧来自 30 帧采样的 Spine `OnAttack`。

| 模型 | 源 ID | 动作与接入位置 |
|---|---|---|
| [提亚卡乌投矛手](../BlackFlowSpireCode/Enemies/Definitions/TiacauhSpearThrower.cs) | `enemy_1094_ccspm` | `Attack` 第 14 帧，双段投矛锁定同一目标 |
| [提亚卡乌破坏者](../BlackFlowSpireCode/Enemies/Definitions/TiacauhDestroyer.cs) | `enemy_1097_cclmbjk` | `Attack`、`Attack_Down` 第 43 帧，砸地在 `BeforeDamage` 移除格挡 |
| [暴走食虫花](../BlackFlowSpireCode/Enemies/Definitions/RampagingFlower.cs) | `enemy_10003_trwlpl` | `Attack_Begin` 第 24 帧吞食，消化期间使用 `Attack_Idle`、`Attack_Die`，完成时播放 `Attack_End` |
| [树盾](../BlackFlowSpireCode/Enemies/Definitions/TreeShield.cs) | `enemy_10069_ftlsj` | `Born` 映射 `Start`，首次损失生命后切换为 `Attack` 第 17 帧 |
| [幽灵](../BlackFlowSpireCode/Enemies/Definitions/ForestGhost.cs) | `enemy_1008_ghost` | `Move` 映射 `Move_Loop`。穿行、预告及突破复用[突破逻辑](../BlackFlowSpireCode/Combat/Breakthrough.cs) |
| [畸变体傀儡](../BlackFlowSpireCode/Enemies/Definitions/InfusedPuppet.cs) | `enemy_1130_infstr` | `Attack` 第 10 帧，真身按死亡天赋延迟 0.2 秒生成两只赘生物 |
| [畸变赘生物](../BlackFlowSpireCode/Enemies/Definitions/InfusedGrowth.cs) | `enemy_1137_plasm` | `Move` 蠕动一次后使用 `Attack` 第 12 帧，随后突破 |

[消化](../BlackFlowSpireCode/Powers/DigestionPower.cs) 的能力图标和卡牌悬浮提示参考尖塔 `SwipePower.ExtraHoverTips`、`HoverTipFactory.FromCard`。吞食暂存原战斗卡实例，提前击杀或空植体解除伪装时通过 `CardPileCmd.Add` 归还，手牌已满时进入弃牌堆。两次消化行动结束后仅移除战斗实例。三种伪装目标共用 `HollowPlant` 的揭露逻辑。

### 枝头陷阱

五个敌人使用各自预制体的 `Graphic` 骨骼和图集，按 `HitPoint`、`HeadPoint` 设置受击点和意图高度。[动画目录](../BlackFlowSpire/Animations/Enemies/) 按源 ID 存放 PNG 和 30 帧采样网格。攻击命中时刻取自 Spine 的 `OnAttack` 事件。

| 模型 | 源 ID | 命中帧 | 动作与接入位置 |
|---|---|---:|---|
| [巡游草叶](../BlackFlowSpireCode/Enemies/Definitions/RoamingLeaf.cs) | `enemy_10064_ftyzss` | 17 | 出场使用 `Attack` 意图。第三次受击后若存活，`Split` 播放 `Skill`，按天赋配置延迟 0.7 秒生成三只卷心籽并移除本体 |
| [卷心籽](../BlackFlowSpireCode/Enemies/Definitions/CabbageSeed.cs) | `enemy_10065_ftzlc` | 18 | 预制体 `Modes/OnFire` 对应 `Ignite`。用 `EnemyBody.SetForm` 播放 `Skill` 并切换至 `2_Idle`、`2_Attack` 和 `2_Die`，复用死亡爆破 |
| [卷心草](../BlackFlowSpireCode/Enemies/Definitions/CabbageGrass.cs) | `enemy_10065_ftzlc_2` | 18 | 取 `spine/1`，点燃时播放 `Skill`（`1to2`，20 帧），切换至 `2_Idle`、`2_Attack` 和 `2_Die`。两种形态的攻击命中帧相同，点燃后死亡爆破附加灼燃损伤 |
| [“襁褓”](../BlackFlowSpireCode/Enemies/Definitions/Swaddling.cs) | `enemy_10066_ftxjl_2` | 18 | [生长](../BlackFlowSpireCode/Powers/UnhinderedGrowthPower.cs) 在玩家回合结束时检查受击记录，成长时播放 `Bigger` |
| [灼藤](../BlackFlowSpireCode/Enemies/Definitions/ScorchVine.cs) | `enemy_10067_ftsjc` | 22 | `IgnitePlants` 选择未点燃的卷心籽。群攻与抽打共用 `Attack`，按穿透格挡的目标累积灼燃损伤 |
| [灼芯](../BlackFlowSpireCode/Enemies/Definitions/ScorchCore.cs) | `enemy_10067_ftsjc_2` | 22 | 取 `spine/1` 的 Idle、Attack、Die。蓄热时保持待机，由至多两株卷心草各自播放点燃动画。群攻与单攻共用 Attack |
| [灰烬造物](../BlackFlowSpireCode/Enemies/Definitions/AshConstruct.cs) | `enemy_10070_ftkbtt` | 16 | 取 `spine/1`。潜伏时按预制体 `Modes/Cute._replaceAnimPairs` 使用 A_Idle、A_Die。受攻击或首次射击前切回 Idle、Attack、Die，双目标射击共用一次 Attack |
| [帝国炮火中枢先兆者](../BlackFlowSpireCode/Enemies/Definitions/ImperialArtilleryHerald.cs) | `enemy_1112_emppnt_2` | 10 | 复用 `enemy_1112_emppnt/spine/2` 的 Idle、Attack、Die，网格和挂点同步上移 65 像素模拟悬浮。标记时保持待机，炮击和群攻共用 Attack |
| [恶狡兽](../BlackFlowSpireCode/Enemies/Definitions/ViciousBeast.cs) | `enemy_1311_mhkryk_2` | 18 | 复用 `enemy_1311_mhkryk/spine/2`。四层没有甲爪兽，按预制体 `Modes/Default` 使用 Idle_A、Attack_A、Die_A。首动与后续撕咬共用 Attack_A |
| [圣堂射手](../BlackFlowSpireCode/Enemies/Definitions/SanctumSniper.cs) | `enemy_10088_hlsnip` | 19 | 取 `spine/1` 的 Idle、Attack、Die。自行装填依次播放 Skill_Start、Skill_Loop、Skill_End。外部补弹只刷新待执行的装填意图。弹药状态复用 ArsenalPower 图标 |
| [圣堂保育员](../BlackFlowSpireCode/Enemies/Definitions/SanctumCaretaker.cs) | `enemy_10089_hlsprt` | 20 | 取 `spine/1` 的 Idle、Attack、Die、Skill。治疗与补弹共用 Skill，按第 25 帧的 OnAttack 事件结算 |
| [寻路者战士](../BlackFlowSpireCode/Enemies/Definitions/PathfinderWarrior.cs) | `enemy_1212_mtrfol` | 12 | 取 `spine/1` 的 Idle、Attack、Die。斩击与防御攻击共用 Attack，防御攻击在伤害结算前获得格挡 |
| [寻路者阵地破坏者](../BlackFlowSpireCode/Enemies/Definitions/PathfinderDemolisher.cs) | `enemy_1216_cansld` | 炮击 40，近战 25 | 取 `spine/1` 的 Idle、Attack_A、Attack_B、Die。炮击用 Attack_B，空弹近战用 Attack_A |
| [萨卡兹悖谬谍报官](../BlackFlowSpireCode/Enemies/Definitions/SarkazParadoxAgent.cs) | `enemy_1317_wdexg` | 11 | 取 `spine/1` 的 Idle、Attack_1、Die。有弹和空弹均用远程射击 Attack_1 |
| [莱茵生命防卫科成员](../BlackFlowSpireCode/Enemies/Definitions/RhineLabDefenseMember.cs) | `enemy_1249_lysdb` | 10 | 取 `spine/1` 的 Idle、Attack、Die。连击逐段播放 Attack |
| [特里蒙城防军](../BlackFlowSpireCode/Enemies/Definitions/TrimountsCityGuard.cs) | `enemy_1326_cbagen` | 15 | 取 `spine/1` 的 Idle、Attack、Die。攻击命中前按重力机关标记移除格挡 |
| [弧光锋卫](../BlackFlowSpireCode/Enemies/Definitions/ArclightVanguard.cs) | `enemy_1328_cbjedi` | 29 | 取 `spine/1` 的 Idle、Attack、Die。斩击用 Attack，自护保持待机，失衡用原版眩晕表现 |
| [弧光镜卫](../BlackFlowSpireCode/Enemies/Definitions/ArclightMirrorGuard.cs) | `enemy_1329_cbshld` | 27 | 取 `spine/1` 的 Idle、Attack、Die。每回合使用 Attack |
| [“肇事者”量产型](../BlackFlowSpireCode/Enemies/Definitions/MassProducedRoadroller.cs) | `enemy_1330_cbrush` | 32 | 取 `spine/1` 的 Idle、Move_2、Attack、Die。加速后循环 Fast 模式的 Move_2（Rush_Idle），碾压用 Attack，停机恢复 Idle |
| [霜锐](../BlackFlowSpireCode/Enemies/Definitions/FrostEdge.cs) | `enemy_1065_snwolf_2` | 16 | 取 `enemy_1065_snwolf/spine/2` 的 Idle、Attack、Die。冰刃与斩击共用 Attack |
| [冰原御法者](../BlackFlowSpireCode/Enemies/Definitions/IcefieldWarden.cs) | `enemy_1191_krgrg_2` | 冰箭 29，死亡爆炸 37 | 取 `enemy_1191_krgrg/spine/2` 的 Idle、Attack、Die。自护保持待机 |
| [“越长尘”](../BlackFlowSpireCode/Enemies/Definitions/YueChangchen.cs) | `enemy_1302_ymtro_2` | 17 | 取 `spine/1` 的 Idle、Attack、Die。装载时保持待机，碾压用 Attack |
| [雪怪小队破冰者](../BlackFlowSpireCode/Enemies/Definitions/YetiIcebreaker.cs) | `enemy_1069_icebrk_2` | 29 | 取 `enemy_1069_icebrk/spine/2` 的 Idle、Attack、Die。挥斧和破冰共用 Attack，蓄势保持待机 |
| [执拗的收音师](../BlackFlowSpireCode/Enemies/Definitions/StubbornSoundRecordist.cs) | `enemy_10094_crstf_2` | 11 | 取 `spine/1` 的 Idle、Attack、Die。收音与放大共用 Attack |
| [意识自由的假人](../BlackFlowSpireCode/Enemies/Definitions/FreeSpiritedDummy.cs) | `enemy_10100_crrol_2` | 无 | 取 `spine/1` 的 Idle、Freeze、Die。入镜用 Freeze（Frozen_Idle）替换待机。原素材没有攻击动作，群攻不播放起手动画 |
| [顺从内心的设计师](../BlackFlowSpireCode/Enemies/Definitions/IntuitiveDesigner.cs) | `enemy_10097_crshd_2` | 正面 25，转身 27（自定） | 取 `spine/1` 的 Idle、Move、Turn、Die。原素材无攻击事件，正面单次播放 Move（Advance），转身播放 Turn，均在动作中段结算 |
| [主角阵营角色](../BlackFlowSpireCode/Enemies/Definitions/ProtagonistActor.cs) | `enemy_10098_crhro` | 镜头外 13，入镜 20 | 取 `spine/1` 的 Idle、Attack、Attack_2、Die。镜头外使用 Default 模式的 Attack，入镜使用 Shooting 模式的 Attack_2 |
| [反派阵营角色](../BlackFlowSpireCode/Enemies/Definitions/AntagonistActor.cs) | `enemy_10099_crvln` | 18 | 取 `spine/1` 的 Idle、Attack、Die。Default 和 Shooting 模式共用 Attack，连射逐段播放 |
| [寒霜](../BlackFlowSpireCode/Enemies/Definitions/FrostDrone.cs) | `enemy_1042_frostd` | 10（自定） | 取 `spine/1` 的 Idle、Move_Begin、Move_End、Die，升空 90 像素。原素材无攻击动作，施寒和冰锥均在 Move_Begin 结束时结算，随后播放 Move_End |
| [烈酒级醒酒助手](../BlackFlowSpireCode/Enemies/Definitions/StrongLiquorAssistant.cs) | `enemy_1264_durgrd_2` | 13 | 取 `enemy_1264_durgrd/spine/2` 的 Idle、Attack、Die。拍击和连击共用 Attack，连击逐段播放 |
| [深池伙友卫队精英](../BlackFlowSpireCode/Enemies/Definitions/DublinnGuardElite.cs) | `enemy_1174_duholy_2` | 18 | 取 `enemy_1174_duholy/spine/2` 的 Idle、Attack、Die。嘲讽自护保持待机，挥击用 Attack |
| [深池伙友影刃精英](../BlackFlowSpireCode/Enemies/Definitions/DublinnShadowbladeElite.cs) | `enemy_1175_dushdo_2` | 17 | 取 `enemy_1175_dushdo/spine/2` 的 Idle、Attack、Die。隐匿时降低不透明度，背刺前显形，连击逐段播放 Attack |
| [聆风猎手](../BlackFlowSpireCode/Enemies/Definitions/WindHunter.cs) | `enemy_2135_shkrbt` | 13 | `Skills/Blink` 对应 `Blink`。播放 `Disappear` 和 `Appear`，以攻击者的战斗 ID 锁定强化攻击。只移动角色模型，保留战场席位 |

受击次数、成长轮数、闪现增伤和灼燃数值为回合制适配。能力图标复用尖塔的 `ThornsPower`、`ExplosivePower`、`RegenPower`、`FlameBarrierPower`、`DemonFormPower` 和 `EnragePower`。

### 虫虫游戏厅

七个模型从本地对应敌人预制体的 `Graphic`、`HitPoint`、`HeadPoint` 和 Spine 骨骼导出。[动画目录](../BlackFlowSpire/Animations/Enemies/) 使用源 ID 命名，包含图集和 30 帧采样的网格。各模型在 [Definitions](../BlackFlowSpireCode/Enemies/Definitions/) 通过 `WithAttackerAnim` 对齐 `Attack` 的 `OnAttack` 事件。

| 模型 | 源 ID | 命中帧 |
|---|---|---:|
| 黑水源石虫、α | `enemy_1246_aslime`、`enemy_1246_aslime_2` | 32 |
| 高能源石虫 | `enemy_1021_bslime` | 14 |
| 冰爆源石虫、α | `enemy_1067_snslime`、`enemy_1067_snslime_2` | 14 |
| 辐能源石虫 | `enemy_1352_eslime` | 12 |
| 压力舒缓帮手 | `enemy_10119_ymgbxm` | 18 |

[死亡爆破](../BlackFlowSpireCode/Powers/SlugExplosionPower.cs) 参考尖塔 `ExplosivePower.AfterDeath`，复用 `NFireSmokePuffVfx.Create` 和 `GasBomb` 的爆炸音效。爆破、寒冷和冻结分别借用尖塔 `ExplosivePower`、`SlowPower` 和 `ChainsOfBindingPower` 的图标。辐能只给实现 `IEnemyEnergyReceiver` 的存活友军充能。压力舒缓帮手采用三次待机后重击、再交替待机与重击的回合制设计。

### 萨卡兹哨兵、魔剑士和百夫长

三名敌人均使用对应预制体的 Spine 数据和 `OnAttack` 事件。[动作与特效入口](../BlackFlowSpireCode/Enemies/SarkazVisuals.cs) 通过 `AttackCommand.AfterAttackerAnim` 和 `WithHitVfxNode` 分别播放出手与命中特效。[粒子与贴图](../BlackFlowSpire/Animations/Enemies/Sarkaz) 从本地 `battle/prefabs/effects` 的 dscout、dmgswd、demonk 包提取，选择原版图层和颜色、尺寸曲线，用 Godot 二维粒子近似。未接入原版声音。

- [哨兵](../BlackFlowSpireCode/Enemies/Definitions/SarkazSentinel.cs) 的 `Mode/Normal/Skill/Awake` 触发警报，使用 `dscout_skill_01_range`。[警报](../BlackFlowSpireCode/Powers/SarkazAlarmPower.cs) 在尖塔 `AfterDamageReceived` 检查实际生命损失和存活状态。每名哨兵仅触发一次，原版攻防加成换算为全体敌人 2 力量和 6 格挡。
- [魔剑士](../BlackFlowSpireCode/Enemies/Definitions/SarkazMagicSwordsman.cs) 的 `Mode/Sleep` 和 `Mode/Normal` 下 `Talent/Revive` 分别指定 `dscout_skill_01_buff` 和 `dscout_skill_01_buff_02`。[待命](../BlackFlowSpireCode/Powers/SarkazStandbyPower.cs) 绑定实际作战单位，真身和空植体分别唤醒。攻击使用 `dmgswd_attack_01_start_02` 和 `dmgswd_attack_01_hit`。
- [百夫长](../BlackFlowSpireCode/Enemies/Definitions/SarkazCenturion.cs) 使用 `demonk_attack_01_start`、`demonk_attack_01_hit`。横扫锁定至多两名不同玩家，防御斩击只锁定一人。两套招式都可供空植体使用。

### 乌萨斯裂兽与异质源石虫

[乌萨斯裂兽](../BlackFlowSpireCode/Enemies/Definitions/UrsusBeast.cs) 使用 `enemy_1108_uterer/spine/1`，合并独立透明通道。[异质源石虫](../BlackFlowSpireCode/Enemies/Definitions/HeterogeneousSlug.cs) 使用 `enemy_10126_rkbomb/spine/1`。按预制体 `Modes/Default/Body/Combat` 与 `Modes/M1/Body/Combat` 的攻击动作、`M1Start` 的 Trans 配置，A 组作为默认动作，B 组保留前缀。[EnemyBody.SetForm](../BlackFlowSpireCode/Enemies/EnemyBody.cs) 切换动作前缀，转换结束返回新形态待机，死亡停在对应形态末帧。两形态共用初始选取框。保留 `BreakShell` 供后续机制调用，玩家攻击不会破壳。

[粒子场景](../BlackFlowSpire/Animations/Enemies/HeterogeneousSlug) 取自 `enemy_rkbomb_attack_start_01`、`attack_hit_01`、`hit_03`、`birth_01`，分别用于起手、命中、反击与形态转换。原贴图、颜色与尺寸曲线通过 Godot 二维粒子近似播放。[外壳](../BlackFlowSpireCode/Powers/HeterogeneousShellPower.cs) 沿用 Shield.damage_resistance 的 50% 攻击减伤，反击在 `AfterAttack` 按整次攻击结算，使用可格挡的 2 点非攻击伤害。[嘲讽](../BlackFlowSpireCode/Powers/TauntedPower.cs) 按来源分实例，通过尖塔 `CardModel.IsValidTarget` 限制受影响玩家的单体攻击牌。每只带壳虫每轮独立判定 20%，多来源同时生效时任选一个有效来源。

### 颂水贤者

[WaterSage](../BlackFlowSpireCode/Enemies/Definitions/WaterSage.cs) 使用 `enemy_2134_shrshep/spine/1` 的骨骼、图集与贴图。`AnimateWater` 在原版 Attack 的第 12 帧经 `AttackCommand.AfterAttackerAnim` 发射水弹，`WithHitVfxNode` 在每个目标处播放命中特效。[水弹资源](../BlackFlowSpire/Animations/Enemies/WaterSage) 来自 `enemy_shrshep_attack_01_start/trail/hit`，选取原版闪光、水滴、溅射等图层与颜色、尺寸曲线，用二维粒子和直线飞行近似原版材质与轨迹。

回合制改编由 `GenerateMoveStateMachine` 和 `AfterAttack` 实现。水弹 7 → 祷告 8 格挡 → 水涌群攻 9。攻击对每个损失生命的目标施加 350 狂躁损伤。每轮首次受攻击整组结算后获得 1 层原生缓冲，格挡也可触发。未使用传送动作或特效。

### 空植体伪装

[伪装目标基类](../BlackFlowSpireCode/Abstract/Combat/BlackFlowSpireDisguiseTarget.cs) 的 `CreateDisguiseVisuals` 在临时外观下挂载[伪装特效](../BlackFlowSpire/Animations/Enemies/HollowPlant/Disguise.tscn)。仅 `HollowPlant.TryCreateCreatureVisuals` 在伪装期间调用。参照 `Torappu.Battle.Entity.AddBuffEffect` 调用 `BattleController.CreateEffect`、`RemoveBuffEffect` 调用 `Effect.FinishMe` 的生命周期，`DisguiseVisuals.Reveal` 隐藏并释放旧外观时同步移除特效。

`enemy_shdopl_skill_01_buff` 随宿主循环，使用原七张贴图。将 `baodian_add_01` 和 `an_02` 的重叠粒子合成为流动材质与光晕，四组碎片使用原颜色曲线和 Godot CPU 粒子。材质混合、噪声运动及三维发射范围按二维画面近似。平民的 `NeutralTag` 身份标记不在此特效中。

### 狂热敬虔

以下五个敌人沿用上文的 Spine 采样与播放流程。攻击帧取自各自的 `OnAttack` 事件。

| 预制体 | 敌人定义 | 攻击帧 |
| --- | --- | ---: |
| `enemy_2143_shwksc` | `Elbert`，闪现另播 `Skill_Begin` 和 `Appear` | 23 |
| `enemy_1098_cchmpn` | `TiacauhChallenger`，与旧关卡的 `enemy_1093_ccsbr` 分开注册 | 32 |
| `enemy_1098_cchmpn_2` | `TiacauhChampion` | 32 |
| `enemy_1270_nhstlk` | `CarrionStalker` | 23 |
| `enemy_1335_bldrat` | `BloodRat` | 13 |

`enemy_2154_shdfb` 使用 `EmptyAnimator`。[火种表现](../BlackFlowSpireCode/Enemies/FirebrandVisuals.cs) 取 `enemy_shdfb_attack_01_trail_01` 和 `enemy_shdfb_attack_01_hit_01` 引用的纹理，用 [Godot 着色器](../BlackFlowSpire/Animations/Enemies/Elbert/Firebrand.gdshader) 和补间近似移动与爆炸。遗杖截取 `shwksc_weapon_01` 左侧图块。[火种能力](../BlackFlowSpireCode/Powers/FirebrandPower.cs) 负责目标、伤害和清理，特效节点不参与敌人编队。

### 冰冷流亡

沿用上文的 Spine 采样流程，按各预制体的 `Graphic._animations` 和骨骼事件 `OnAttack` 绑定动作。下表帧号从 0 起，每秒 30 帧。

| 预制体 | 敌人定义 | 动作与结算 |
| --- | --- | --- |
| `enemy_2144_shwks2` | `HereticElbert` | 攻击第 23 帧，闪现播放 20 帧 `Skill_Begin` 接 `Appear`。增幅火种复用上节特效。 |
| `enemy_1064_snsbr` | `YetiSquad` | 斩击第 12 帧。 |
| `enemy_1068_snmage` | `YetiCaster` | 冰弹与冰爆均在第 20 帧结算。 |
| `enemy_1191_krgrg` | `IcefieldGuard` | 寒击第 29 帧，殉爆取 `Die` 第 37 帧。 |
| `enemy_1193_krgbsk` | `IcefieldBerserker` | 重劈第 27 帧。 |
| `enemy_10144_xdelk_2` | `BlackhornLulu` | 蓄力由 `Skill_Begin` 转入 `Skill_Idle`，角力取 `Skill_End` 第 15 帧，打断使用 `Skill_Break`。 |

冰爆源石虫沿用 `FrostSlug`。角力推离在原生 `CombatManager` 的 `CardPileCmd.Draw` 后通过 [DisplacedPower.AfterPlayerTurnStartEarly](../BlackFlowSpireCode/Powers/DisplacedPower.cs) 结算。

## 动画与音效

| 界面 | 原资源与运行入口 | Mod 实现 |
| --- | --- | --- |
| 跨区与理想域 | `main_transition_view` 中的 `rl6_main_trans_enter`、`rl6_main_trans_exit`。`RL06MainTransitionView._RenderBgObj` 启动区域背景，`_GenerateEntryTween` 将天气片段接在共用入场之后。 `RL06TransitionWeatherView.Render` 绑定图标和文案。 | [共用曲线](../BlackFlowSpire/Data/Presentation/zone-transition.json)、[过场顺序](../BlackFlowSpireCode/Ui/Map/BlackFlowSpireZoneEntryUi.cs)、[好坏天气与树洞](../BlackFlowSpire/Scripts/Map/BlackFlowSpireTopiaTransition.gd)。巡游前五层共用背景、区域名和转场索引。 |
| 战果与战利品 | `RoguelikeRewardEntryView.EffectPart` 调度 `rl_reward_state_entry`、`show`、`show2`、`show3` 及生命变化分支。`RoguelikeRewardState.OnListClick` 检查演出完成，`RoguelikeRewardListView._ApplyAnimation` 播放 `showCard` 和弹出音效。 | [原曲线](../BlackFlowSpire/Data/Presentation/battle-settlement.json)、[数值演出](../BlackFlowSpireCode/Ui/Battle/BattleSettlementArt.cs)、[输入锁和卡片入场](../BlackFlowSpireCode/Ui/Battle/BlackFlowSpireBattleSettlementScreen.cs)。保留恢复战果时直接显示数值的入口。 |
| 进战与战后 | 原作由关卡 BGM 与战斗结果返回地牢的流程交接；商店通过 `RoguelikeShopState._TriggerBGMSignal` 和插件选曲。 | [音乐调度](../BlackFlowSpireCode/Audio/BlackFlowSpireMusicDirector.cs) 在尖塔战斗准备完成时进入战斗曲，在终局战利品界面建立时回到地区曲。商店跟随实际界面显隐。 |
| 地图与追猎 | `grid_zone_node_container_enter_anim`、`rl06_node_change_effect_show`、`grid_zone_path_finding_grow_anim`、`entry_node_detail_*`。移标音效来自 `RL06DungeonZoneNodeAspectBuilder.CustomRenderAspect`，追猎与离开奇境提示音来自 `RL06ResUtil.ShowStepZeroDialog`。 | [地图曲线](../BlackFlowSpire/Data/Presentation/map.json)、[节点触发](../BlackFlowSpireCode/Ui/Map/BlackFlowSpireMapUi.cs)、[寻路高亮](../BlackFlowSpire/Scripts/Map/BlackFlowSpireMapRoad.gd)、[提示窗](../BlackFlowSpireCode/Ui/Map/HuntUi.cs)。`panel_leave_hole` 的四条箭头填充在[奇境画面](../BlackFlowSpire/Scripts/Map/BlackFlowSpirePortalStepZeroArtwork.gd)中播放。 |
| 事件和商店 | `RoguelikeChoiceView._IntroCoroutine` 先等正文打字，再等待点击或超时，最后移动正文与选项。商店使用 `shop_switch`、`shop_batch_recycle_view_show`、`select_item_view_show` 和 `plant_tree_result`。 | [事件正文与选项](../BlackFlowSpire/Scripts/Events/BlackFlowSpireEventChoice.gd)、[事件退场](../BlackFlowSpire/Scripts/Events/BlackFlowSpireExitArtwork.gd)、[买卖切换](../BlackFlowSpireCode/Ui/Shop/BlackFlowSpireShopController.Sale.cs)、[批量出售](../BlackFlowSpireCode/Ui/Shop/BlackFlowSpireShopBatchSaleScreen.cs)、[培育结算](../BlackFlowSpireCode/Ui/Shop/BlackFlowSpireCultivationScreen.cs)。 |
| 零件、藏品与留存券 | `RL06ScrapDetailDialog._GenerateNextAnim` 和 `_GeneratePrevAnim` 调度详情切换，`RL06WarehouseEyeView._GenerateChangeAnim` 播放超载恢复。底栏与弹窗使用 `relic_object_show`、`popup_gain_relic`、`popup_stash_ticket` 和 `rl6_stashed_ticket_use_exit_check`。 | [零件详情](../BlackFlowSpire/Scripts/Ui/BlackFlowSpireWarehouseDetail.gd)、[零件箱球体](../BlackFlowSpire/Scripts/Ui/BlackFlowSpireWarehouseEye.gd)、[藏品底栏与获得提示](../BlackFlowSpireCode/Ui/Collectibles/CollectibleBar.cs)、[留存弹窗](../BlackFlowSpireCode/Ui/Rewards/BlackFlowSpireCardPackRarityScreen.cs)、[用券](../BlackFlowSpireCode/Ui/Rewards/StashedTicketUi.cs)。 |
| R-11突击动力装甲与两种汉科 | R-11 突击动力装甲使用 `enemy_1256_lyacpa`，汉科与“大总统”汉科分别使用 `enemy_2138_shdbjg` 和 `enemy_2139_shdbj2`。 | [R-11](../BlackFlowSpireCode/Enemies/Definitions/R11AssaultArmor.cs)、[汉科](../BlackFlowSpireCode/Enemies/Definitions/Hanko.cs)、[“大总统”汉科](../BlackFlowSpireCode/Enemies/Definitions/PresidentHanko.cs)。 |
| 军用猎狗与空植体 | 军用猎狗使用 `enemy_1325_cbgpro`。空植体使用伪装对象的外观，揭露后切换为 `enemy_2133_shdopl`。 | [军用猎狗](../BlackFlowSpireCode/Enemies/Definitions/MilitaryHound.cs)、[空植体](../BlackFlowSpireCode/Enemies/Definitions/HollowPlant.cs)、[揭露时的形象切换](../BlackFlowSpireCode/Integration/Adapters/DisguiseVisuals.cs)。 |
| 炮手与炮击组长 | 炮手与炮击组长分别使用 `enemy_1024_mortar` 和 `enemy_1024_mortar_2`，对应原骨骼的 `spine/1` 和 `spine/2`。 | [炮手](../BlackFlowSpireCode/Enemies/Definitions/MortarGunner.cs)、[炮击组长](../BlackFlowSpireCode/Enemies/Definitions/MortarLeader.cs)。 |

运行时从 Mod DLL 读取内嵌的敌人网格动画，从 PCK 加载贴图等 Godot 资源。界面代码也会加载《杀戮尖塔 2》原版的 UI 场景与图集。下表列出原作预制体、参考类及 Mod 内的编辑入口。

| 用途 | 原始资料 | Mod 中的入口 |
| --- | --- | --- |
| 战后二选一 | `battle-victory-ui/18_reward_relic_select_item`、`20_reward_scrap_select_item`：`RoguelikeRewardRelicSelectView.Render` / `RL06RewardScrapSelectView.Render` 使用固定入口图而非候选图。点选后，`RoguelikeRewardSelectView.OnRender` 和 `Adapter.RenderView` 按主题配置选择候选卡：藏品用 `11_reward_select_item` 的 `RenderCard`，零件（showType 33）用 `19_reward_scrap_item` 的 `RL06RewardScrapView.Render`，嵌入 `25_details_scrap`。 | [入口和候选数据绑定](../BlackFlowSpireCode/Ui/Battle/BlackFlowSpireBattleSettlementScreen.Choice.cs)；[选择页](../BlackFlowSpireCode/Ui/Battle/BlackFlowSpireBattleSettlementScreen.cs) 对应 `03_reward_select` 的居中横排、50 单位间距与 `05_reward_const_text` 分隔层。`RoguelikeRewardSelectState._InitIfNot` 启用 `28_navigation` 的 return（左上角退出图标），本项目返回时不领取奖励。 |
| 战利品领取与离开确认 | `battle-victory-ui/02_reward_list`、`09_reward_item_holder`、`10_reward_leave`。`RoguelikeRewardListLayout.InnerLayouter.RemoveViewTransition` 将领走的卡在 0.3 秒内上移 50 并淡出（正弦缓入缓出）；`GetMoveDelay/Duration/Ease` 让后续槽位延迟 0.2 秒，再线性移动 0.2 秒。`RoguelikeRewardLeaveView.OnClick/OnCancelClick/OnConfirmClick` 和 `RoguelikeRewardLeaveSwitch.GenerateTweenOfShow/Hide` 控制离开卡内的确认层（10 单位位移与 0.2 秒淡变）。 | [战利品界面](../BlackFlowSpireCode/Ui/Battle/BlackFlowSpireBattleSettlementScreen.cs) 的 `FadeClaimedCard`、`LayoutRewardRow`、`BuildLeaveCard` 与 `SetConfirmation`；指示三角、确认和取消都使用 `reward_leave` 的[原贴图](../BlackFlowSpire/Images/Ui/BattleSettlement/)。 |
| 区域背景与道路 | `map-background-lines/` 的 `backgrounds.json`、`01_backgrounds/`、`02_connections/`、`03_path_finding/` | [地图场景](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMapScreen.tscn)、[道路场景](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMapRoad.tscn)。道路纹理的 RGB 通道由 Shader 合成，`BlackFlowSpireMapRoad.gd` 播放原展开曲线。 |
| 当前位置与选中标记 | `map-node-markers/` 的原预制体与曲线；选中光圈使用原 Sprite，人体使用流体贴图与遮罩 | [当前位置](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMapCurrentMarker.tscn)、[选中标记](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMapSelection.tscn)、[动画数据](../BlackFlowSpire/Data/MapMarkers/) |
| 节点图标与详情 | `node-ui-catalog/` 的 `01_node_icons/`、`03_detail_ui/`、`08_map_parts/`；险路恶敌沿用尖塔 Boss 图标 | [详情场景](../BlackFlowSpire/Scenes/Map/BlackFlowSpireNodeDetails.tscn)、[节点视觉配置](../BlackFlowSpireCode/Map/Presentation/BlackFlowSpireNodeVisuals.cs) |
| 行动力和前往按钮 | `screenshot-assets/` 的 `rl06_zone_action_view_hierarchy.json`、`focus_view_hierarchy.json`；`movement-core-theme/native-dump/` 的 `RL06FocusConfirmButtonPlugin` 反编译记录 | [行动力](../BlackFlowSpire/Scenes/Map/BlackFlowSpireActionPoints.tscn)、[前往按钮](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMoveButton.tscn)、[旋涡特效](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMovementVfx.tscn) |
| 追猎 | `hunt-ui/` 的原层级、动画轨道及材质；[贴图来源清单](../BlackFlowSpire/Images/Map/Hunt/provenance.json) | [追猎场景](../BlackFlowSpire/Scenes/Map/Hunt/)、[入场轨道](../BlackFlowSpire/Data/Hunt/entry.json) |
| 失与得 | `event-choice-ui/` 的 `choice_view`、`choice_item`、`choice_scene_anim`；`sacrifice-ui/` 的 `sacrifice_view`、`sacrifice_item`、`sacrifice_item_icon` 和 `judge_dialog`；事件 CG 为 `pic_rogue_6_24` | [事件视图](../BlackFlowSpireCode/Ui/Events/BlackFlowSpireSacrificeUi.cs)、[交换场景](../BlackFlowSpire/Scenes/Events/BlackFlowSpireSacrificePicker.tscn)、[选物和确认绑定](../BlackFlowSpireCode/Ui/Events/SacrificePicker.cs) |
| 不期而遇 | `event-choice-ui/01_event_view` 的 `choice_view`、`02_scene_animation` 的 `choice_scene_anim` 和 `03_choice_card` 的 `choice_item`。对应 `RoguelikeChoiceView._RefreshView`、`_IsOnlyLeaveOption` 以及 `RoguelikeChoiceItemView.SetChoiceActive`、`OnActiveButtonPressed`、`OnSelectButtonPressed`。 | [地图事件绑定](../BlackFlowSpireCode/Ui/Events/BlackFlowSpireIncidentUi.cs)通过 [EventView](../BlackFlowSpireCode/Ui/Events/EventView.cs) 复用 [事件预制体](../BlackFlowSpire/Scenes/Events/BlackFlowSpireEventChoice.tscn)及其入场、展开和结果离开表现。 |
| 先行一步 | `rogue_6.ab` 的 `expedition_view`、`expedition_char_card`、`expedition_selecting_char`、`panel_exped_return_dialog` 和 `entry_expedition`。派遣贴图来自 `rglktp_rogue_6.ab`，事件 CG 为 `pic_rogue_6_22` | [事件视图](../BlackFlowSpireCode/Ui/Expedition/BlackFlowSpireExpeditionUi.cs)、[选牌场景](../BlackFlowSpire/Scenes/Events/BlackFlowSpireExpeditionPicker.tscn)、[归队场景](../BlackFlowSpire/Scenes/Events/BlackFlowSpireExpeditionReturn.tscn) |
| 诡意行商 | `shop-ui/`、`shop-extended-ui/`；零件按原 ID 取自 `images/05_entry/ui_roguelike_topic_item_h1_rogue_6_0/`（M 加工品、G 自然物、P 概念体） | [商店场景](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireShopScreen.tscn)、[零件图](../BlackFlowSpire/Images/Parts/) |
| 秘境行商 | `secret-merchant-ui/`；[贴图来源清单](../BlackFlowSpire/Images/Shop/Secret/source-catalog.json) | [商店场景](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireSecretShopScreen.tscn)、[种子培育曲线](../BlackFlowSpire/Animations/Shop/cultivation.json) |
| 应急助力 | `employ-ui/sprites/`，目标文件名保留 Sprite 名。背景、NPC、剪影、按钮、余量、刷新成本和候选遮罩对应 `rogue_6_employ_shop_controller.prefab`、`roguelike_employ_shop_char_card.prefab`、`cost_panel.prefab`。 | [贴图](../BlackFlowSpire/Images/Shop/Employ/)、[招募场景](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireEmployScreen.tscn)、[卡牌货位](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireEmploySlot.tscn) |
| 零件箱 | `scrap-box-ui/` 的底栏入口、仓库、球体、卡片、容量与详情分组 | [底栏](../BlackFlowSpire/Scenes/Ui/BlackFlowSpirePartsBar.tscn)、[仓库](../BlackFlowSpire/Scenes/Ui/BlackFlowSpireWarehouse.tscn) |
| 理想域（实托邦/乌托邦） | `panel_menu`、`panel_weather_window`、`weather_icon_item`、`weather_area_view`、`weather_clear_tip`、`main_transition_view`；对应 `RL06MenuWeatherWindow.Render`、`RL06MenuWeatherView.Render`、`RL06MenuVariationView.Render`、`RL06MainTransitionView._RenderWeatherView` | [顶栏](../BlackFlowSpire/Scenes/Ui/BlackFlowSpireTopBar.tscn)、[总览弹窗](../BlackFlowSpire/Scenes/Map/BlackFlowSpireTopiaHud.tscn)、[进层转场](../BlackFlowSpire/Scenes/Map/BlackFlowSpireTopiaTransition.tscn)、[素材目录](../BlackFlowSpire/Images/Map/Topia/)、[UI 绑定](../BlackFlowSpireCode/Ui/Hud/TopiaUi.cs) |

不期而遇的 CG 与下列本地解包 PNG 逐一一致。事件与场景 ID 参照 `node-ui-catalog/source/cn_roguelike_topic_table.json` 中 `details.rogue_6.choiceScenes` 和 `choices`，分支在 [各事件定义](../BlackFlowSpireCode/Incidents/Definitions/) 中定义。

| 事件 ID | 解包来源 | Mod 资源 |
| --- | --- | --- |
| `res1` | `images/01_story/pic_rogue_6_7/pic_rogue_6_7.png` | [pic_rogue_6_7.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_7.png) |
| `res2` | `images/01_story/pic_rogue_6_8/pic_rogue_6_8.png` | [pic_rogue_6_8.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_8.png) |
| `res3` | `images/01_story/pic_rogue_6_9/pic_rogue_6_9.png` | [pic_rogue_6_9.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_9.png) |
| `res4` | `images/01_story/pic_rogue_6_10/pic_rogue_6_10.png` | [pic_rogue_6_10.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_10.png) |
| `res5` | `images/01_story/pic_rogue_6_11/pic_rogue_6_11.png` | [pic_rogue_6_11.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_11.png) |
| `relic1` 血衣之下 | `images/01_story/pic_rogue_6_12/pic_rogue_6_12.png` | [pic_rogue_6_12.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_12.png) |
| `relic2` 擒与缚 | `images/01_story/pic_rogue_6_13/pic_rogue_6_13.png` | [pic_rogue_6_13.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_13.png) |
| `normal1` | `images/01_story/pic_rogue_6_14/pic_rogue_6_14.png` | [pic_rogue_6_14.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_14.png) |
| `normal4` 被歌颂的影子 | `images/01_story/pic_rogue_6_17/pic_rogue_6_17.png` | [pic_rogue_6_17.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_17.png) |
| `normal5` 愈创之心 | `images/01_story/pic_rogue_6_18/pic_rogue_6_18.png` | [pic_rogue_6_18.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_18.png) |
| `hire1` | `images/01_story/pic_rogue_6_19/pic_rogue_6_19.png` | [pic_rogue_6_19.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_19.png) |
| `task1` | `images/01_story/pic_rogue_6_20/pic_rogue_6_20.png` | [pic_rogue_6_20.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_20.png) |
| `task2` 独活 | `images/01_story/pic_rogue_6_21/pic_rogue_6_21.png` | [pic_rogue_6_21.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_21.png) |
| `surprise` | `images/01_story/pic_rogue_6_34/pic_rogue_6_34.png` | [pic_rogue_6_34.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_34.png) |

新增事件沿用上表的 `choice_view`、`choice_scene_anim` 和 `choice_item`。场景刷新、唯一离开选项及可用状态对应 `RoguelikeChoiceView._RefreshView`、`_IsOnlyLeaveOption` 和 `RoguelikeChoiceItemView.SetChoiceActive`，选项确认对应 `RoguelikeChoiceState._SelectChoice`。「愈创之心」的五项列表沿用 `choice_view/choice_scroll` 的纵向滚动、20 单位间距及 30 单位上下留白。实现见[共用事件脚本](../BlackFlowSpire/Scripts/Events/BlackFlowSpireEventChoice.gd)、[地图事件界面](../BlackFlowSpireCode/Ui/Events/BlackFlowSpireIncidentUi.cs)、[事件运行时](../BlackFlowSpireCode/Runtime/BlackFlowSpireRuntime.Incident.cs)和[事件存档](../BlackFlowSpireCode/Persistence/BlackFlowSpireGenerationService.Incident.cs)。

「被歌颂的影子」沿用原场景编号和八轮分支。可查资料列出随机结果及分支走向，Mod 使用确定性等权抽选。第六轮的携带上限奖励在尖塔中换算为战斗手牌上限 +1。 [原版调查记录](https://wiki.biligame.com/arknights/沉沦者的黑流树海/调查记录#被歌颂的影子)

[字体目录](../BlackFlowSpire/Fonts/) 中的 `.tres` 随 PCK 打包，由场景和 [UiFonts](../BlackFlowSpireCode/Ui/Common/UiFonts.cs) 共用：

| 资源 | 原字体与用途 |
| --- | --- |
| `Body` / `Title` | NotoSansHans-Medium 正文 / SourceHanSansCN-Bold 标题 |
| `Numbers` / `NumbersNormal` | Novecentowide-Medium 商品价格 / Novecentowide-Normal 仓库总估价 |
| `Bender` / `Estimate` | Bender 零件容量 / AEwide 底栏估价 |
| `ActionPoints` | NumFont 位图数字，字形指标从原 Unity fontsettings 转为 BMFont |

[音乐 bank 和 GUID 表](../BlackFlowSpire/Audio/) 由 FMOD Studio 2.03.06 生成；曲目分配在 [BlackFlowSpireMusicDirector](../BlackFlowSpireCode/Audio/BlackFlowSpireMusicDirector.cs)，沿用游戏音乐通道。

先行一步的事件正文对应 `scene_ro6_scout_enter`、`scene_ro6_scout_1`、`scene_ro6_scout_2` 和 `choice_ro6_scout_1/2`。`RoguelikeDungeonPage._JumpToExpeditionInChoiceScene` 对应从事件进入选牌页。`RoguelikeExpeditionModel.UpdateSelectingCharId` 在再次点击已选对象时清空选择，`RoguelikeExpeditionView.OnValueChanged` 与 `RoguelikeExpeditionConfirmView.Render` 按选择刷新详情和按钮。`ExpeditionPicker` 将这些状态绑定到尖塔牌组，保留原预制体的五列、105×105 槽位和 8 像素间距。升级预览复用尖塔 `NUpgradePreview.Reload` 的卡牌克隆与升级流程，选牌预览和归队结算均按 `CardModel.IsUpgradable` 判断能否再升一级。

原版 `RoguelikeExpeditionState._OnConfirmExpedition` 提交派遣，`RL06ExpeditionReturnDialog.RenderSingle` 绑定归队文本并播放入场动画。Mod 在 [派遣存档](../BlackFlowSpireCode/Persistence/BlackFlowSpireGenerationService.Expedition.cs) 暂存卡牌，在换层时归还并发放加工品。归队场景的主要图层和 23 条入场曲线来自 `panel_exped_return_dialog` 的 `entry_expedition`。奖励池采用原版物品表中七件标为 `NORMAL` 的加工品。

联机沿用 `expedition_view` 的选牌页和 `panel_exped_return_dialog` 的归队页，每台客户端绑定本人的牌组和归队结果。[事件交互](../BlackFlowSpireCode/Runtime/BlackFlowSpireRuntime.Expedition.cs)按玩家确认派遣或留下，[队伍派遣记录](../BlackFlowSpireCode/Persistence/BlackFlowSpireRunData.ExpeditionParty.cs)保存各自的卡牌，并在换层时统一结算奖励。

失与得的事件正文和选项对应原表 `scene_ro6_sacrifice*`、`choice_ro6_sacrifice*`。`RoguelikeChoiceState._SelectChoice` 和 `RoguelikeDungeonPage._JumpToSacrificeInChoiceScene` 对应事件页进入交换页；`RoguelikeSacrificeView.OnValueChanged`、`_UpdateSacrificeTypePanels` 和 `RoguelikeSacrificeConfirmView._RenderCost` 对应列表、选中详情及确认按钮的显隐；`RoguelikeSacrificeViewModel.SelectItem` 对应再次点击同一物品时取消选择。`RL06SacrificeModelParamBuilder.Build`、`RL06SacrificeSelectedView.RenderCustomInfo` 和 `RL06SacrificeConfirmBehaviour.OnConfirmClick` 对应可用零件、估价及卸下在用加工品前的确认。原版选物后由 `RoguelikeSacrificeState._OnConfirmSacrifice` 提交服务端。Mod 使用[本地交换规则](../BlackFlowSpireCode/Map/Exploration/SacrificeRules.cs)决定产物和深层分支条件；「焚毁文明」可获得，原作 Boss 专属效果未移植。

`sacrifice_item/img_icon` 的列表图标容器为 100×100，`sacrifice_view/left_part/panel_icon/item_icon_container` 的详情容器为 160×160。`RL06SacrificeListItem.RenderItemIcon` 和 `RL06SacrificeSelectedView.RenderSelectedItemIcon` 分别让 `RL06ItemIconWithScrap.RenderScrap` 显示 `sacrifice_item_icon` 的普通零件图或大图。Godot 在 `SacrificePicker.AddIcon` 按对应容器缩放原预制体的图层和剩余次数星标，详情场景沿用 `panel_sell_price` 的位置、字号和叠放顺序。


普通行商的藏品沿用原资源 `shop-ui/02_goods_card/prefab.json` 中的商品卡和售罄图层，图标来自 [藏品图集](../BlackFlowSpire/Images/Collectibles/)。原作 `RL06ScrapShopController._OnGoodsClicked` 调用 `RoguelikeShopDetailView.Render` 展示商品详情，购买入口为 `_OnBuyGoods`。Mod 复用[商品卡场景](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireShopGoodsTile.tscn)，由[商店界面](../BlackFlowSpireCode/Ui/Shop/BlackFlowSpireShopController.cs)绑定藏品名、图标、说明、价格和售罄状态。[藏品货位](../BlackFlowSpireCode/Shop/ShopCollectibleEntry.cs)沿用尖塔 `MerchantEntry.OnTryPurchaseUnsynchronized` 检查库存和金币，购买后登记到队伍藏品栏。

联机购买的删牌和升级复用尖塔 `NDeckCardSelectScreen.Create` 和 `NDeckUpgradeSelectScreen.ShowScreen`。卡包和药水包沿用现有选择页，[个人领取界面](../BlackFlowSpireCode/Ui/Shop/BlackFlowSpireShopClaims.cs)为每名玩家展示自己的候选项并提交选择。

应急助力的[招募绑定](../BlackFlowSpireCode/Ui/Employ/BlackFlowSpireEmployUi.cs)的选中切换、详情和按钮两态参考 `RL06EmployShopController._OnGoodsClicked/_OnCharDetailClicked` 与 `RL06EmployShopConfirmBtnView.OnRender`。刷新价格、余量和确认弹窗参考 `RoguelikeShopLineupBuyAddonView._RenderCostInfoPanel` 及 `RoguelikeShopControllerBase.OnRefreshBtnClick/OnConfirmShopRefresh`。[布局脚本](../BlackFlowSpire/Scripts/Shop/BlackFlowSpireEmployLayout.gd)在 1280×720 画布上等比缩放，按 `RoguelikeShopLeaveBtnView.OnBtnConfirmLeaveShow/OnBtnConfirmLeaveHide` 实现 0.20 秒离开确认过渡。界面使用独立构图和两列纵向滚动货位，卡面和详情采用 `NGridCardHolder` 与 `NInspectCardScreen`，金币图标沿用行商的 `currency-icon.png`。

「采样金色泉水」对应原表 `choice_ro6_rest_2` 和 `scene_ro6_rest_2`，沿用 `choice_view.prefab`、`choice_item.prefab`、`pic_rogue_6_33` 和 `rglktopic` 包内的 `member` 图标。原版 `RoguelikeChoiceItemView.Setup` 绑定功能图标，`RoguelikeChoiceState._SelectChoice` 提交选项。Mod 通过[休息点界面](../BlackFlowSpireCode/Ui/Events/BlackFlowSpireRestUi.cs)展示奖励，并在[巡游存档](../BlackFlowSpireCode/Persistence/BlackFlowSpireGenerationService.Rewards.cs)中累计泉水奖励。藏品的 `rogue_6_squad_capacity` 与 `level_char_limit_add` 都换算为战斗手牌上限。藏品、指挥等级和泉水的手牌加成合计最多 +10，由 [RitsuLib 手牌上限钩子](../BlackFlowSpireCode/Integration/Patches/BlackFlowSpireCollectiblePatches.cs)应用到本局每名玩家。

卡牌招募券留存取自 `rogue_6.ab` 的 `panel_stash_ticket_button`、`stash_ticket_dialog`、`panel_stashed_ticket_window`、`stashed_ticket_item`、`stashed_ticket_title_item`、`stashed_ticket_use_view`、`stashed_ticket_use_item` 和 `panel_menu`。`RoguelikeSelectCharStashTicketButton.Render` 通过 `CheckCanStashTicket` 切换可用和满额图层，`EventOnClickStash` 打开确认，`RoguelikeStashTicketDialog.EventOnConfirmClicked` 再检查容量。库存按 `RL06MenuStashedTicketObject._Render` 和 `RL06MenuStashedTicketWindow.Render` 绑定数量及券项。用券的选中、确认和取消对应 `RoguelikeStashedTicketUseState._OnItemClicked`、`_OnConfirmUseStashedTicket`、`_OnLeaveBtnClick` 和 `_OnCancelLeaveClick`。

Godot 界面沿用原图、确认区、库存列表和两列用券布局，采用 `popup_stash_ticket` 的主要淡入和位移关键帧，以及 `rl6_stashed_ticket_use_view_entry_anim` 的入场时序。弹窗背景采用原贴图图层。券面复用黑流尖塔战利品页的券图，最终候选牌由尖塔卡牌组件显示。[场景](../BlackFlowSpire/Scenes/Ui/StashedTickets/) · [战斗留存入口](../BlackFlowSpireCode/Ui/Rewards/BlackFlowSpireCardPackRarityScreen.cs) · [用券界面](../BlackFlowSpireCode/Ui/Rewards/StashedTicketUi.cs) · [用券结算](../BlackFlowSpireCode/Runtime/StashedTicketService.cs)

## 血债账款

黑流树海 `level_rogue6_c-1`、`c-3`、`c-6` 和 `t-12` 在预置单位中引用 `trap_092_vgctrl`。控制器本身不需要战场模型。横条由 [BloodDebtGauge](../BlackFlowSpireCode/BattleGauges/Definitions/BloodDebtGauge.cs) 挂在尖塔 `NCombatUi` 顶部，位置适配尖塔 HUD，具体数值通过 `NHoverTipSet` 显示。

- `battle/[pack]common/prefabs/ui/enemygiantbossinfo/vgctrl/` 的 `vgctrl_sp_slider`、`vgctrl_sp_cast_slider`、`vgctrl_sp_warning` 分别提供累计条、施放条与预警布局。[图集导出](../BlackFlowSpire/Images/BattleGauges/BloodDebt) 沿预制体的 Sprite 引用提取底框、白色填充、九宫格辉光及爪痕。辉光实际引用 `sprite_bar_glow`。
- IL2CPP 的 `UIEnemyGiantBossInfoPanel._UpdateInternal`、`_SetSkillCastingInternal` 切换蓄力和施放进度。`UIGiantEnemySpWarning.SetSpSliderStageWarningTweenByProgress` 与 `SetSpSliderWarningTween` 控制半条预警和施放爪痕。原始预制体在 60% 切橙，施放时切红。尖塔版按回合推进，进度过渡为 0.2 秒。
- `AnimateClaw` 按 `vgctrl_sp_warning_claw.anim` 的 60 Hz 曲线重建。第 0、30、60 帧分别对应收拢前、爪痕显现、外层消退，尺寸、透明度和位移使用零切线插值。
- 原版 `sktok_vgctrl` 的事件 `battle.ON_ABILITY_START.sktok_vgctrl` 指向 [e_skill_gunctrl_u.wav](../BlackFlowSpire/Audio/e_skill_gunctrl_u.wav)。按音频表使用 0.8 至 1.2 倍随机音高，清算开始时播放一次。

## 源石祭坛

「猎犬病原」普通和紧急共用 level_rogue6_1-1 的预置装置 trap_011_ore#1。原版资源来自 pkgrps/btl_pfb_tokens_0 的 trap_011_ore.prefab。Graphic/Mesh/S_curse_device 的 MeshFilter 指向 polySurface979，MeshRenderer 使用 MT_curse_device 的 TX_curse_device。解包后保留网格及 UV，以 OBJ 和原纹理导入 [Altar.tscn](../BlackFlowSpire/Animations/BattleDevices/OriginiumAltar/Altar.tscn)，用正交相机渲染。

反编译 Torappu.Battle.MeshAnimator.PlayAnimationInternal 通过 GetAnimationData 取配置后调用 PlayAnimation。该预制体的待机、出生与死亡片段引用 trap_006 系列，曲线指向本模型没有的 antidr_master 骨骼，故使用静态网格。
祭坛的 _startEffect 引用 icer_birth_01_start，CommonAbilies/Effect 引用 curse_buff_02_start，技能 sktok_ore 的 _castEffects 引用单次播放的 curse_buff_01_start。依次对应 [Born](../BlackFlowSpire/Animations/BattleDevices/OriginiumAltar/Born.tscn)、[Aura](../BlackFlowSpire/Animations/BattleDevices/OriginiumAltar/Aura.tscn) 和 [Pulse](../BlackFlowSpire/Animations/BattleDevices/OriginiumAltar/Pulse.tscn)。Torappu.Battle.Abilities.UberEffectEmitter.OnCastStart 遍历施法效果。按 Unity 的粒子发射数、延时、生命期、尺寸与颜色曲线以及动画片段采样至 Godot。二维投影、拖尾、随机轨迹与材质溶解为近似实现。技能 _preDelay 与闪光、烟尘和火星的延时同为 0.6 秒。

Torappu.Battle.AbilityStandard.DoEmitAudioSignalForSpellOn 通过 Ability.get_signalId 取信号，调用 BattleController.PlayAudioAtPos。cn_audio_data 的 battle.ON_ABILITY_ON.sktok_ore 指向 Ambience/a_bat/a_bat_volcano。原包 ambience.84265c.ab 中的 AudioClip 解码为单声道 44100 Hz WAV，音高范围 0.8 至 1.2。尖塔内沿用玩家主音量和音效音量。

[OriginiumAltar](../BlackFlowSpireCode/BattleDevices/Definitions/OriginiumAltar.cs) 在敌方轮末用 CreatureCmd.Damage 结算无施加者的可格挡伤害。普通偶数轮、紧急奇数轮。术师按预制体 Mode/Rage 的 Idle_2 切换姿态，吸收脉冲后下次群攻从 11 提升到 14，重复吸收不叠加。回合间隔、伤害和强化数值为尖塔化设定。

祭坛详情复用尖塔 NHoverTipSet.CreateAndShow 与 Remove。OriginiumAltar.BuildVisual 在模型范围内添加鼠标悬停区域，ShowDetails 使用本地化 HoverTip。鼠标离开即移除，停留时 UpdatePreview 根据下一轮的脉冲间隔刷新。NHoverTipSet.CreateAndRegister 注册的退出回调负责战斗节点释放时的清理。

## 开局选择分队

[页面](../BlackFlowSpire/Scenes/Map/InitialBandSelection.tscn) 和 [交互脚本](../BlackFlowSpire/Scripts/Map/InitialBandSelection.gd) 对照共用的 `roguelike_init_process_state.prefab`、主题 `init_style` 与 `roguelike_init_option`。[背景、图集、透明通道和图标](../BlackFlowSpire/Images/InitialBand/)由 Godot 导入，使用 [图集区域](../BlackFlowSpire/Data/InitialBandAtlas.json) 和 [四组动画曲线](../BlackFlowSpire/Animations/InitialBand/)。资源均随 PCK 发布。分队 4、6、15、17、19 使用本地可用的同系列图标 5、7、16、18、20。右侧滚动提示复用项目已有的 Collectibles/arrow.png。

| 原版方法 | BFS 实现 |
| --- | --- |
| RoguelikeInitBornRelicContext.Load、_AddRelic | [分队注册表](../BlackFlowSpireCode/Squads/BlackFlowSpireSquadRegistry.cs) 提供 17 个分队，全部可选并使用最高档效果。[选择页面](../BlackFlowSpireCode/Ui/Map/InitialBandSelection.cs) 从 squads.json 读取本地化名称与说明 |
| RoguelikeInitOption.Setup、SetupDescriptionAlignment | _build_card 展示所有分队的效果说明，单行居中、多行左对齐 |
| RoguelikeInitOption.EventActiveButtonPressed、EventSelectButtonPressed、SetOptionActive | _click 区分激活区和确认区，_animate_card 采样 init_option_active 和 init_option_disactive |
| RoguelikeInitOptionPanel._Adjust、Update、EventBackgroundPressed | _layout、_scroll_to 和 _select 处理横向排列、右侧提示和背景取消 |
| RoguelikeInitCardBase、RoguelikeInitOptionPanel._RecycleOption | _born 和 _recycle 采样 init_card_born 和 init_card_recycle，未移植粒子发射器 |
| RoguelikeInitBornRelicContext.OnSelect | [SquadService.Select](../BlackFlowSpireCode/Squads/Runtime/SquadService.cs) 保存分队 ID 与已进入的区域索引，联机由当前操作员确认并由主机验证 |

[交互测试](../tests/InitialBandSelection.gd) 使用 Godot 4.5.1 的 `--headless --path . --script res://tests/InitialBandSelection.gd` 运行。发布工作流会在独立项目挂载 PCK 并执行同一测试。测试覆盖 17 个图标、全分队可选、选中位移、取消、确认去重、旁观模式和拖动。

## 初始招募组合与逐券招募

[InitialRecruitPage](../BlackFlowSpireCode/Ui/Map/InitialRecruitPage.cs) 在分队确认后接管地图界面，复用 [InitialBandSelection 场景](../BlackFlowSpire/Scenes/Map/InitialBandSelection.tscn) 与 [脚本](../BlackFlowSpire/Scripts/Map/InitialBandSelection.gd)。本地对照文件位于 `artifacts/arknights-blackflow/init-ui/` 的场景树和 `native/asm/` 方法体，以及 `artifacts/unpacked/arknights-rogue6/` 的预制体、图集与贴图。

| 原版资源和方法 | BFS 实现 |
| --- | --- |
| `roguelike_init_option`、`init_style`、`RoguelikeInitRecruitSetContext.Load / _AddRecruitSet / OnSelect` | `Sets` 绑定六组名称、说明和 `rogue_6_start_1…6` 图标。沿用分队页的横滑、点选、背景取消、确认与回收动画。六组全部开放。 |
| `roguelike_init_process_state/recruit_panel`、`RoguelikeInitRecruitPanel.OnUpdateContext / _CreateRecruit / _EventOnConfirm` | `setup_tickets` 按 273×499 的槽位和 16 的间隔居中排列。右侧沿用 `btn_confirm` 的 `enter_btn_bg` 和 `enter_bubble`，增加二次确认放弃，最后一张券用完自动完成。飞鸟和光点随按钮预热、循环播放。 |
| `roguelike_init_recruit`、`RoguelikeInitRecruit.Setup / EventOnSelectPressed`、`RoguelikeInitManualRecruitContext.Load / OnSelect / _JumpToRoguelikeCharSelect` | 从 `InitAtlas_rl06` 读取 `recruit_bg1` 和 `recruit_btn`，攻击、技能、能力、无色分别绑定 `rogue_6_recruit_ticket_{warrior,tank,support,all}`。未开券和已开券分别显示招募与继续招募。临时券用金色提示。 |
| `RoguelikeInitManualRecruitContext._OnSelectRecruitResponse`、`RoguelikeInitChar.Setup` | 用尖塔稀有度选择和 [候选牌组件](../BlackFlowSpireCode/Ui/Rewards/StashedTicketUi.cs) 替代干员选择。已领取的槽位展示所选卡牌及勾选标记。 |

[页面测试](../tests/InitialBandSelection.gd) 同时覆盖六组图标、逐券点击、重复提交、放弃确认、已领取槽位和联机等待界面。

### 招募确认按钮粒子

[InitialConfirmParticles.gd](../BlackFlowSpire/Scripts/Map/InitialConfirmParticles.gd) 按 `btn_confirm/ui_fx_confirm` 的子节点顺序在背景和气泡之间绘制。核对 `RoguelikeInitRecruitPanel.OnUpdateContext` 和 `RoguelikeInitConfirmBtn._InitIfNot` 后，按预制体的 `playOnAwake` 与 `prewarm` 随按钮启动，独立于箭头动画和确认点击。资源取自主题包的 `textures` 原图，保留帧表边缘透明区域。

- `birds` 使用 `img_birds_sheet` 的 [4×2 帧表](../BlackFlowSpire/Images/InitialBand/enter_btn_bird_sheet.png)。预热 5 秒，每秒 1.22 只，寿命 7 秒。以每单位 100 设计像素换算，向左每秒移动 26 像素，纵向对速度曲线逐段积分。每只播放 5.97 轮振翅。
- `spot_01` 使用 `img_fx_spot` 的 [光点纹理](../BlackFlowSpire/Images/InitialBand/init_fx_light_spot.png)。预热 1 秒，每秒 5 个，在 152×140 范围内随机生成，寿命 2 至 4 秒。沿用尺寸曲线和透明度关键帧。Godot FastNoiseLite 单层三维 Perlin 近似 Unity NoiseModule，频率 1.16，强度 0.1，滚动速度 −0.05，启用阻尼。随机轨迹与 Unity 不逐帧相同。
