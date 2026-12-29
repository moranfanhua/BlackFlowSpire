# 黑流尖塔 UI 对齐复核

## 视觉差异复测

以下 13 组更新下文同编号的视觉结论。原版入口用于核实触发和显隐，材质及粒子参数取自相应预制体。项目以 Godot 着色器、CPU 粒子和补间实现，随机分布、混合及缓动仍可能与 Unity 有差别。

| 编号 | 原版依据 | 项目实现与验证位置 | 提交 |
|---|---|---|---|
| 21 | focus_scene_effect/panel_red、RL06DungeonFocusEffectPlugin._TriggerColorEffect | HuntDetails 和 HuntLayout 接入循环烟雾、突发烟雾、红尘及主藤蔓。生长和扫光共用遮罩，读取 entry_node_detail_color 两条进度轨道。 | 9def8165 |
| 24 | 两种 step_zero_dialog、RL06GridZoneStepZeroDialog.OnRender | HuntEntryParticles 复用同图 detail-dust，左右大光晕使用 particle_glow2。未启用原版默认隐藏的 fx_circle2。 | 21b0a067 |
| 39 | panel_menu/panel_next_level、RoguelikeStatusBarLevelWindow.Render | TopBar 将升级标题、希望和可选手牌上限分行展示，保留尖塔的手牌增益与现有箭头图标。 | 3930de4b |
| 41 | panel_menu 的 flow_line1、flow_line2 和 RL06MenuScrapObject._RenderPanelBack | PartsBar 双层采样 test_flowline，区分波幅、相位、噪声和淡出。 | e3f90f6a |
| 44 | scrap_card_item_view/frame_*、RL06ScrapValueShowView.Render | WarehouseCard 保留装载显隐，按四边方向、速度和寿命生成渐变光条。 | c306f0f0 |
| 47、49 | warehouse_eye、RL06WarehouseEyeView._GenerateChangeAnim | WarehouseEye 分别扰动背景和根系。恢复时绑定 root_dissolve，去掉原先叠加的静态烟图。中断时检查临时层清理。 | a9b43b4f |
| 58 | reward_scrap_item/scrap_bg、RL06RewardScrapView.Render 调用 LoadUnderTex | HarvestCard 用项目已有的零件内衬替代静态光斑，尺寸 309 × 653。 | ad5e1ab6 |
| 67 | choice_item/select_panel、RoguelikeChoiceView._ChoiceActived | EventOption 确认区使用 up1、up2 两组预热的上升光点，跟随选项展开。 | 0ec28b91 |
| 74 | panel_exped_return_dialog、UIRoguelikeExpeditionReturnDialogBase.OnRender | entry_expedition 的 64 条鹿影和 3 条底环轨道与 popup_gain_relic 相同。DeerBackdrop 区分首只鹿、普通鹿及两类心脏遮罩。 | fb3e35e2 |
| 81 | stash_ticket_dialog、RoguelikeStashTicketDialog.OnRender | StashTicketDialog、RecruitScreen.Stash 与 DialogRing 将底环和中心底纹分离，按 ui_mesh_bg 轨道控制双层极坐标材质与入场扩散。 | 15042320 |
| 82 | stashed_ticket_use_view/panel_title_deco、RoguelikeStashedTicketUseInfoView.Render | StashedTicketUse 和 StashedTicketUi 将标题夹在 deco2、deco3 之间。中英文实测总宽 241 和 276，容器宽 277.02。 | 5324f9e3 |
| 88 | 01_result、RoguelikeRewardEntryView.EffectPart | BattleSettlementArt 复用 197 × 137 的 lose_hp_light 精灵。升级时分批发射星点、光环和烟雾，位置按等级圈适配。 | 186b8452 |
| 92 | panel_relic_confirm_dialog 和 popup_gain_relic，零件页共用背景见 RL06ScrapGainDialog.OnRender | DeerBackdrop 和 DialogRing 使用藏品专用双层底图、鹿背遮罩与六组前景粒子。 | a6ce450c |

验证包括 .NET 构建、315 项自动测试、场景实例化及 10 个场景的 Godot OpenGL 独立渲染。战斗结算仅检查代码、资源和构建，尚未实机触发。未验证完整跑局及联机。

## 现有玩法的六项 UI 补充复核

本节更新下文同项的结论，包括第 36、87、91 项。核验范围为本机原版方法、预制体、项目构建、自动测试和 Godot 无窗口资源检查，未在尖塔中实机联调。

| 项目 | 原版依据与项目实现 | 提交 |
| --- | --- | --- |
| 零件获得弹窗 | RL06ScrapGainDialog._RenderSingle / _GenerateEnterAnim / _GenerateNextAnim 对应 BlackFlowSpireCollectibleScreen.Parts.cs 的 PlayPartDialog。按 entry_gain_item 和 next_gain_item 的 30 fps 时序实现位移、渐显和按钮缩放。popup_common_back 的 73 条背景轨道与已有背景一致，独立播放一次。每次展示时检查并播放 g_ui_popup_rl6.wav。 | 1afd0bad、99574920 |
| 消耗确认 | panel_cost_item_dialog 与 RoguelikeDungeonCostDefaultPanel.HandleOnOpenCost / GetConsumableItemCount / OnCancel / EventOnConfirm 对应 BlackFlowSpireCostItemDialog.tscn。BlackFlowSpirePartsSelectionScreen.ConfirmDiscard 在丢弃装载零件时再次核实库存和操作权限。 | 9e3933b0 |
| 获得提示 | TriggerRL06CommonToast 的直接调用只查到损坏和超载。BlackFlowSpireShopController.Buy 在购买成功后用 BlackFlowSpireCommonToast.gd 显示零件图和名称。商店触发属于尖塔适配，探索获得只弹全屏。 | b834a497 |
| 结算救援 | 01_result 的 panel_const_fail 与 panel_const_success 同位。RoguelikeRewardEntryView._RenderInitPart 互斥切换两个面板。BattleSettlementArt 用 Rescued 选择中文 const_fail 或 victory，英文沿用本地化标题，共用现有入场轨道。 | 7ccc7703 |
| 结算额外掉落 | RoguelikeRewardItem._TryToRenderExDropTag 与 RoguelikeRewardItemExDropTagView.Render 对应 23_reward_item_ex_drop_tag。BlackFlowSpireBattleRewardPatches 按尖塔实际发奖点标记黑诞、特殊敌人、希望的沃土，BattleRewardData 写入奖励存档。AddExtraDropTag 先按玩家和奖励实例核对 ExtraRewards，再显示来源。未知来源保留通用标签。 | 2cb5f7ea 及本次来源细分 |
| 结算诅咒样式 | RoguelikeRewardRelicView.Render 按展示类型 3 和 5 切换 17_reward_relic_item 的 img_normal_bg 与 img_curse_bg。BlackFlowSpireCollectibleReward 分开注册两种奖励，AddCard 使用 #26f4c6 与 #e22b2b。当前发奖点均为普通类型，未将负面效果自动判为诅咒。 | fca6025b |
| 理想域过场 | RL06MainTransitionView.TransitionContent._LoadWeatherContent 将乌托邦变体 ID 写入 WeatherContent 的 +0x20，RL06TransitionWeatherView.Render 将此值传给 RL06ResUtil.LoadTransitionWeatherIconSprite，后者直接调用 _LoadSpriteFromMiscHub。仅 GetVariationTransitionIconId 自身引用 {0}_trans，未见此路径调用。variationData 九项的 id 均等于 iconId，TopiaUi.cs 现有加载正确。 | 无需改动 |
| 培育数量 | rogue_6_scrap_shop_controller/panel_plant_entry/count_part 的图集引用与 RL06ScrapShopSeedEntryView.AddCount / MinusCount / MinCount / MaxCount / _CheckNumAndRender 对应 BlackFlowSpireCultivation.tscn。接入 add_button、minus_button、max_back、img_detail_bg，保留操作热区。 | 8cadfd15 |

## 追加核验原版触发点

以下结果更新前两轮记录。核对本机 GameAssembly.dll 与 global-metadata.dat 的 SHA-256，两者均匹配 portal-research/native/source-sha256.json。下列地址为该版本的 RVA。原表取自 roguelike_topic_table.rogue_6.json 的 modules.rogue_6.gridZone。运行时方法按本机二进制复查，未以贴图名称判定触发时机。

| 场景 | 原版调用与条件 | 项目处理 |
|---|---|---|
| 派遣卡 expedition_char_card | RoguelikeExpeditionCharCardViewModel.FillViewModel 取角色当前阶段，RenderCard（0x220ABA6 附近）测试 get_upgradePhase 的返回值大于 0，再调用 SetActiveIfNecessary。 | 34d25ecf 修正 cef1afc4。ExpeditionPicker 的标记改看 IsUpgraded。升级预览和回归仍看 IsUpgradable。 |
| 区域目标 zone_mission_tip | RL06ZoneMissionModule._HandleShowZoneMissionBanner（0x232A470）检查普通模式、难度上限、区域 ID 和 RoguelikeLocalCache，按 zoneMissionBannerData 选择图文。maxBannerDifficulty 为 3。RL06CustomZoneMissionNotify.Render 加载图标并播放 ON_ROGUELIKE_STAGETARGET_RL6。 | 0c8a7f72 在 ZoneEntryUi 退场后复用 TopiaClearTip 动画与音效。映射为 STS2 Standard 进阶 0–3。按实际出口、第三层首领、其他首领、普通奇境选择四张图。NRun 按区域 ID 记录，读档过场跳过。去重记录只在当前 NRun 内保留。 |
| 战斗偷取提示（4 张，共用背景） | RoguelikeShowToastRL06.Execute（0x11CF750）调用 UIToastController.Show。UIGoldStealBattleToastPanelRL06.OnShow（0x138E850）按类型选择 STEAL_GOLD、STEAL_MODEL、STEAL_STEP。string_map 确认对应源石锭、零件、行动力被盗。 | 未找到三类被盗消息。现有 GoldBarProgressPower 涉及赤金装置与战后奖励，消费和一般资源扣除也无法判定被盗。 |
| 紧急战斗提示（图标及共用背景） | UIRoguelikePluginRL06.OnGameStart（0x1397ED0）要求 foresightType 为 HIDE_BATTLE（2）且 CheckIsRoguelikeEliteStage（0xDC4110）为真。向 UIToastController.Show 传入 ROGUE_EMERGENCY_ALERT（5）、8 秒和优先级 1000。UIEmergencyBattleToastPanelRL6.OnUpdate 在进度满时关闭。 | 已接入。MoveCore 在整条路线开始前记录目标视野，EmergencyBattleToast 在 CombatBegan 核对待结算节点与实际关卡 Emergency 变体。已知精英、追猎、居民占领和普通战不触发。 |
| 特殊浮标（1 张） | RoguelikeSpecialBuoyAppearTrigger._HandleMessage（0x17454D0）逐条处理专用消息并经 GetItemName、TriggerRl06SpecialBuoyAppearBanner 展示。buoyItemDatas 的 01、07 可见，分别对应流窜居民、藏果地。 | ResidentRules.Populate 和居民每步移动均未产生等价的特殊出现消息。不能从可见状态推断首次出现事件。 |
| 装置死亡（1 张） | RoguelikeBattleEventSimpleTrigger._HandleMessage（0x173BB80）检查事件和装置。配置中死亡事件为 killed，shadvrTrapIds 为 trap_345_shadvt、trap_349_shadvt2，首次死亡另查 trap_344_shadvr、trap_345_shadvt。 | 未找到对应装置事件。终局藏品说明中的探险者不足以触发。 |
| 对决开场（5 张） | RoguelikeDuelUIBattlePanel.PlayBattleStartAnimation（0xDC9940）播放专用动画，回调进入对决与选择计时。RoguelikeDuelUIBattleFinishState.OnEnter（0xDC8F70）读取对决胜负平。 | 无对应模式，敌人能力 DuelPower 没有上述流程。 |
| 结局和报告（4 张） | UIRoguelikeEndingDialog.OnRender（0x21BA320）读取主题结局数据，RoguelikeEndingState.OnEnter（0x22098C0）加载主题页，RoguelikeClassicEndingController._TryToOpenReport（0x21EC5D0）另开 roguelike_report。 | 现有流程走 STS2 结局。缺少原主题结局及报告数据，未覆盖原生 GameOver。 |

紧急提示补查时从 UIToastController.Show 的调用方回溯到原版开战插件。关卡判定排除首领及 NORMAL 难度，主题表 184 条中满足条件的 67 条均为 FOUR_STAR。RoguelikeShowToastRL06.Execute 的枚举仅包含三种偷取提示。battle_toast_emergency 使用 toastbg.png 和 toastbgicon.png，原文案来自 main_text 的两个文本 ID。项目由战斗房间承载提示，位置避开波次横幅，沿用原图尺寸与中文 30 号字，英文按宽度缩放。项目没有原版战斗提示优先级队列，战斗结束时提前清理。

四张目标图标已逐文件比对。Godot 无窗口抽查四种图标的 120 × 120 布局、文字高度和 4.45 秒退场。紧急提示另测双语间距、缩放、鼠标穿透与计时退场。含五项紧急提示判定测试的全套 313 项测试通过。这些测试未覆盖实机过场联动。

## 素材补齐后的复测

下表更新 a10b4211 时的核对结果。原始逐项记录保留在下方，便于追溯当时的判断。

| 项 | 提交 | 本次处理 |
|---|---|---|
| 21 | 839ac531 | HuntDetails、HuntLayout 对照 focus_scene_effect/panel_red 和 RL06DungeonFocusEffectPlugin.RenderView。补 17 张后景、藤蔓和叶片图并复用 entry_node_detail_color 曲线。烟雾粒子与扫光仍有差异。 |
| 40 | f866f432 | BattleSettlementArt 的升级分支直接播放 g_ui_tick。Godot 载入约 0.727 秒，未循环。 |
| 52 | 910659cf | 两店 SaleEmpty 共用 137 × 152 的 img_empty，沿用 ShopController.Sale 的出售模式和空清单判断。 |
| 58 | 2a720038 | HarvestCard 按 reward_scrap_item/img_title_bg 的 Sprite 引用使用 title_bg.png（272 × 47），与 archive_scrap 的 img_title_bg.png 区分。 |
| 62 | bae8d3f5 | EmployScreen 对照 rogue_6_employ_shop_controller 的 panel_left_deco、panel_name_deco，补五种装饰、镜像与姓名牌纹饰。 |
| 63 | 9c44e5e2 | EmploySlot 的 panel_cant_afford 保留 mask_cant_afford，另按 img_mask 补 mask_card，随 EmployUi 的可负担状态一起切换。 |
| 73 | cef1afc4 | ExpeditionPicker 按 expedition_char_card/upgrade_flag 还原 44 × 70 标记。显隐沿用 STS2 预览和回归时的 IsUpgradable，原版显隐方法尚未核实。 |
| 第四节 | fff326b0 | CommonToast 接入七处普通提示，PartsBar 在容量从正常转为超载时提示。RoguelikeScrapBreakTrigger._HandleMessage 调用 RL06ResUtil.TriggerRL06CommonToast，明确有单件损坏提示。Runtime 在移动零件耗尽并结束过场后显示。位置与停留时长为项目适配，未推断通用获得零件事件。 |

战斗提示、地图横幅、对决开场及结局素材已在工作区。未证实对应事件入口，未将居民移动当作特殊浮标首次出现，也未将精英战或敌方对决能力当作对决模式。back_shadow 属于 panel_battle_start。

按 ui_alignment_audit.md 第三节的二级条目连续编号。第 20 项提交 e2884826 为本轮基线。表中“成立”指基线问题成立且已处理，“部分成立”包含旧提交已覆盖的子项、原文判断偏差或仍有差异。“已修复”指已有提交覆盖，无重复改动。未证实的运行分支不按静态节点名推断。

原始证据取自本地 artifacts/unpacked/arknights-rogue6/prefabs 和 artifacts/arknights-blackflow 下各域 prefab、动画、native/asm 或 native-code/asm。表中省略项目文件名前缀 BlackFlowSpire。场景在 BlackFlowSpire/Scenes，脚本在 BlackFlowSpire/Scripts，C# 入口主要在 BlackFlowSpireCode/Ui。每行提交可用 `git show --stat <提交>` 定位完整改动。

## 已处理范围

原文第二节实际列出 18 项 P0。以下按原顺序索引已有提交，本轮仅补查重复条目中的独立差异。

- P0 1–6　b96dd8da、b86daacd、0fcf568f、cf939b28、c3e3bf5f、10bcba21。
- P0 7–12　f32e6e85、1d41bb14、6e54cadd、9d0d3426、8b77a50b、c586fa84 / 1f65a87a / bec08326。
- P0 13–18　55ba18a2、5dcb750c（光柱另见 78）、7dc6d978、8c6d9f84、7c26a4de、cc79b1eb。
- 分域 1–5　0f75601b、201f5f9f、fac3b8f7、2d041556、e6961c98。
- 分域 6–10　15973935、1d41bb14 / 7c5950f1、00c19467、60b021c3、888db1af。
- 分域 11–15　02da9914、2b9f0899、f85fb2e7、8222acb4、a1f1a9f2。
- 分域 16–20　16、17 对照 6e54cadd，18 对照 7c26a4de，19 的按下音效与排序见 acb16194，20 的追猎图层见 e2884826。

## 分域 21–94

| 项 | 判定 | 原版依据、项目处理与验证要点 | 提交 |
|---|---|---|---|
| 21 | 部分成立 | focus_view、focus_scene_effect 的 panel_red 与 RL06DungeonFocusEffectPlugin.RenderView / _TriggerColorEffect 对应 HuntDetails 和 HuntLayout。补标题底板、红色前景，情报字号 14。后景及红粒子仍有差异。 | 09e6d89f |
| 22 | 成立 | RL06GridZoneStepZeroDialog.OnRender / OnConfirmClicked 未要求等待整段入场。HuntUi 取消定时锁，进入详情时清除开场图。 | cf7aa630 |
| 23 | 已修复 | PortalStepZero 的兔子遮罩已有裁剪。 | 8b77a50b |
| 24 | 部分成立 | PortalStepZeroArtwork 按入口背景和字体调整，HuntEntryParticles 对应 17 组中启用的 15 组，金尘与大光晕用现有纹理近似。 | 3bfd557c |
| 25 | 部分成立 | 同 22 的确认逻辑。PortalStepZero 保留已有溯源、离开音效与提交后禁用，去掉入场硬锁。 | 9fd35121 |
| 26 | 部分成立 | weather_clear_tip 对应 TopiaClearTip，恢复纵坐标 107、左对齐和独立 add 层，保留已修曲线。 | 56004eb0 |
| 27 | 部分成立 | RL06GridZoneNodeView._SetWeatherAndIconView 只对负面源显示眼眸。TopiaEye 双层改为 200.55 × 190.36 并校正中心。 | 3d290098 |
| 28 | 成立 | TopiaIconItem 恢复 68 × 68 副图标、247.82 眼眸尺寸和正面底图。 | 974c5814 |
| 29 | 成立 | TopiaHud 依天气窗口移至水平偏移 30、纵向 72，去掉空层。长说明滚动高度上限 512。 | 95042309 |
| 30 | 成立 | RL06FocusViewDetailPanel.WeatherInput.OnRender / SetShow 对应 NodeTopiaOverlay，恢复高 226、滚动和可中断的 0.16 秒淡变。 | 0272b12f |
| 31 | 部分成立 | TopiaTransition 三组主体偏移改为 -220，树洞遮罩改为 622.23，保留既有溶解修复。 | cc8452c4 |
| 32 | 部分成立 | weather_area_view、dungeon_custom_zone_container 与 RL06DungeonWeatherAreaAspectBuilder.CustomOnDungeonShow、TileView.OnRender 对应 TopiaUi、MapUi、WeatherArea。仅新区域淡入 1.5 秒，未采用推测的距离延时。 | 18ed55a1 |
| 33 | 已修复 | RL06WeatherClearNotify.Render 的天气消除音效已接入用户导入资源。 | bec08326 |
| 34 | 已修复 | _SetWeatherAndIconView 正负面分支同 27。 | b86daacd |
| 35 | 成立 | RL06MenuWeatherWindow.Render 按 isInPortal 选择图标，TopiaUi 和 TopiaHud 同步。 | e671ad57 |
| 36 | 待确认 | RL06ResUtil.GetVariationTransitionIconId 确实生成 {0}_trans，但 RL06TransitionWeatherView.Render 调用 LoadTransitionWeatherIconSprite，尚未证实当前分支使用该键。项目也缺对应变体图，保留常规图。 | — |
| 37 | 部分成立 | panel_menu 对应 TopBar 和 NativeHud，固定护盾，按天气显隐居中区域标题。未找到所述左上退出按钮绑定，未新增操作。 | 9aac8e9b |
| 38 | 部分成立 | HopeBar 三角缩放恢复 0.6，条纹理已有颜色，移除重复调色。 | f40d5626 |
| 39 | 部分成立 | RoguelikeStatusBarLevelWindow.Render 对应 TopBar 和 NativeHud。补生命、护盾和下一级手牌上限与希望提示，面板用现有样式。招募保留独立希望预览。 | 0d0350cc |
| 40 | 部分成立 | RoguelikePopBarView.RenderTween、RoguelikeRewardEntryView.EffectPart 对应 BattleSettlementArt。固定消耗量，同步补间上限和余额 1 秒。数字事件已接，缺 g_ui_tick.wav。 | 4cb6aebe |
| 41 | 部分成立 | panel_menu 的 PartsBar 恢复九宫格、箭头文字、连接流线和四组 CPU 粒子。流线材质近似。 | 85370667 |
| 42 | 原判断误报 | fold_out 作用于留存券、藏品和分队等宿主节点，仓库页没有这些目标。WarehouseLayout 移除额外压暗。 | ecaf871f |
| 43 | 部分成立 | RL06WarehouseMainView._RefreshTipPartShow / OnClickTipPartBtn、RL06WarehouseScrapDialog.OnClickBackBtn 对应 WarehouseLayout、PartsSelectionScreen。补容量字、视口、超载、说明和返回，使用项目本地化简版说明。 | 71c8275d |
| 44 | 部分成立 | RL06ScrapValueShowView.Render、get_forecastValue / get_originValue 对应 WarehouseCard、ShopSaleItem。补估价方向与原价删除线，校正装载标签，四边光效近似。 | 809f4228 |
| 45 | 部分成立 | simple_scrap_view 和 detail_scrap_view 有别。ShopPartIcon 与 WarehouseDetail 校准五颗星的弧度和旋转，详情不重复装载贴条。 | 642e10e8 |
| 46 | 成立 | detail_scrap_view 对应 WarehouseDetail，调整使用次数、说明、分类尘粒、左右植被轨道及背景关闭，装载透明度 0.7。 | 646ec9bc |
| 47 | 部分成立 | RL06WarehouseEyeView.Render / _GenerateChangeAnim 的静态中心原已正确，item_float 覆盖了位置。WarehouseEye 修正纵坐标至 136.1，补双闪光及超载位移，烟与根系用近似材质。 | cf20777d |
| 48 | 部分成立 | _ScrapTypeSortFunc / _ScrapValueSortFunc 和 _SortSmallScrapList 对应 PartsSelectionScreen、WarehouseLayout。类别、估价与圆点分别排序，实例 ID 代替取得时间。偏好仅局内保持，商店外只读提示。 | 4bb8f2e5 |
| 49 | 成立 | WarehouseEye 采样 warehouse_eye_overtonormal 全部 22 轨。中断恢复时旧图层由 7 清至 0，材质差异同 47。 | 8d9d3b7f |
| 50 | 部分成立 | 独立获得页和通用消耗页缺失，已装载零件有 ConfirmDiscard 二次确认。见第四节前两行。 | — |
| 51 | 部分成立 | ShopGoodsTile 按 simple_scrap_view 校正 55 × 55 分类图标、贴条和星标。售罄已修，当前商品无实际折扣数据。 | 151d19b1 |
| 52 | 部分成立 | roguelike_common_shop_controller 对应 ShopScreen、ShopLayout。补刷新禁用、123 × 62 费用底图、对话框拉伸和批量入口偏移。仍缺 img_empty。 | ff5a1de0 |
| 53 | 成立 | shop_batch_recycle_view 和 select_item_view_show 对应 ShopBatchSale、ShopBatchSaleItem。恢复 427 × 800 面板、蒙版、按钮与上下分隔线动画。 | 54001bd2 |
| 54 | 已修复 | ShopController.Sale 的 shop_switch 与阴影已改绑。 | c3e3bf5f |
| 55 | 成立 | RoguelikeShopControllerBase.OnRefreshBtnClick、RoguelikeShopLeaveBtnView.OnBtnConfirmLeaveShow 对应 ShopController、ShopCostPanel。两店离开滑动 71，支持背景取消。刷新确认后复核价格和余额。 | 533138a0 |
| 56 | 成立 | rogue_6_scrap_shop_controller、RL06ScrapShopGoodsSeedModeView._RenderSeedEntryView 对应 SecretShopScreen、ShopLayout，校准 448 × 112 和 198 × 82 区域及付费状态。 | 1ee5ddbd |
| 57 | 已修复 | SeedGrowth 的粒子上下限和容器已修。 | 10bcba21 |
| 58 | 部分成立 | 培育及收获页对应 Cultivation、HarvestCard。树为 332 × 350，确认以中心缩放，光环近似，数量按钮仍缺原图。 | e5fc1985 |
| 59 | 成立 | RL06ScrapShopDialogViewModelPlugin.OverrideDialogData 与主题表 scrapShopDialogData 对应 ShopDialogue、ShopController.Dialogue。按 10 组轮换，中英文各 39 条，文案为适配改写。 | c0a4ab2c |
| 60 | 成立 | RL06ScrapShopSeedEntryView.SetShow 从 (165,-30) 到 (165,30)。按 _RenderDarkCanvas 和 RL06ScrapShopSeedGrowDialog.OnClickBackdrop 补顶部暗化、无种子提示及收获背景确认。 | c76ae0eb |
| 61 | 已修复 | RL06EmployShopController 余量颜色已按可用状态区分。 | cc79b1eb |
| 62 | 部分成立 | rogue_6_employ_shop_controller 的 cost_panel 对应 EmployScreen、EmployLayout 和共用 ShopCostPanel。补提示、阴影、渐变尘粒和 111 滑距，仍缺部分装饰与名称图。 | 55ff148b |
| 63 | 部分成立 | roguelike_employ_shop_char_card 对应 EmploySlot，选框 350 × 160，价格字号 38。218 × 90 不可负担遮罩用色块近似。 | d35e799c |
| 64 | 成立 | RL06EmployShopController._OnGoodsClicked / _OnConfirmClicked、_RenderCostInfoPanel 对应 EmployUi。免费隐藏价格，提示未选与余额不足。 | 7f74a603 |
| 65 | 成立 | PotionPackSelection 按 STS2 NChooseACardSelectionScreen 从中心展开 340，0.5 秒指数缓出，黑幕用三次缓动。 | d8deeb38 |
| 66 | 成立 | choice_view 对应 EventChoice。恢复原比例与底部阴影，按标题和正文定位。长文测试打字前后内容高均为 176。 | 559dfa86 |
| 67 | 部分成立 | choice_item 对应 EventOption、EventChoice、EventView、WishUi。区分物品与功能图，恢复 140 遮罩、217 × 175 热区、提示与四次缓动，火花近似。 | 13a20f76 |
| 68 | 已修复 | EventChoice 直达结果页可离开。 | b96dd8da |
| 69 | 成立 | RoguelikeChoiceView._RefreshView 对应 EventChoice，结果居中，故事发生变化才重播打字，禁用底板亮度 0.6。 | dee7edff |
| 70 | 成立 | FloorExitUi 复用 EventView.ShowResult 与选项说明，等待 leave_pressed 再提交，取消时清除选择。 | 399aaf40 |
| 71 | 部分成立 | sacrifice_item_icon、judge_dialog 对应 SacrificePicker 和判定页。校正星标与装载标签，Tips 无数据时留空。 | ae95d79f |
| 72 | 成立 | RL06SacrificeConfirmBehaviour.OnConfirmClick、RoguelikeSacrificeListItem.Render 对应 SacrificePicker，未选提示，选框与确认渐变。 | 40574050 |
| 73 | 部分成立 | expedition_view 对应 ExpeditionPicker、ExpeditionCard。恢复网格边距、150 高选框与尘粒。upgrade_flag 触发条件和图未核实，保留卡牌升级预览。 | d4820cba |
| 74 | 部分成立 | panel_exped_return_dialog 的 _lastPanel 为 tip_certain，_nonLastPanel 为 tip_continue。单次通知保留确认。ExpeditionReturn 和藏品弹窗共享 DeerBackdrop 八组鹿影，动画近似。 | e24ed4ce |
| 75 | 部分成立 | group_tip/hotspot 绑定 UIRoguelikeExpeditionReturnDialogBase.OnConfirmed。ExpeditionUi 恢复 572.29 × 145.51 热区，未发现全屏依据。0.4 秒锁定，1.1 秒可点。 | 4fff9822 |
| 76 | 部分成立 | roguelike_init_process_state、roguelike_init_option 对应 InitialBandSelection。恢复步骤灰度、微光和回收粒子，方向与三菱形原已具备。 | 9683cf30 |
| 77 | 部分成立 | RoguelikeInitOptionPanel._Adjust 对应 InitialBandSelection，补居中、错峰、滚动锁和 0.3 秒步骤补间。与 OnUpdateContext 有别，项目 SkipInitial 消耗剩余券，故保留跳过，耗尽自动结束。 | ef5fcbf1 |
| 78 | 成立 | RecruitUpgradeFx 的 group_ready 在 PlayReadyUpgrade 时显示 loop_ascend_ready 所需 glow_1。 | 4580449d |
| 79 | 成立 | rogue_6_char_select_menu_button_recruit 对应 RecruitButtons 和 RecruitScreen，校准锚点与希望标记 0.6 缩放。 | b69fe2a6 |
| 80 | 成立 | RoguelikeCharCardPopulationPluginContext.CheckCharSelectValid 对应 RecruitScreen.Grid。希望不足提示并保留原选择，右键仍可查看。 | 0f442e84 |
| 81 | 部分成立 | popup_stash_ticket 对应 StashTicketDialog，补装饰条擦除、中心底纹缩放、尘粒与近似极坐标底环。 | ce55c99e/5e3cfc9b |
| 82 | 部分成立 | stashed_ticket_use_view 及票面对应 StashedTicketUse，校准字号、离开字色与双渐变尘粒，标题装饰仍有差异。 | a70d48a2 |
| 83 | 成立 | stashed_ticket_title_item 和 stashed_ticket_item 对应 StashedTicketInventory，分开显示数量与容量，字号 52 / 36，说明透明度 0.298 / 0.4。 | f7c2e6e5 |
| 84 | 已修复 | StashTicketDialog 已拦截内部点击并在动画解锁后接受操作。 | 0fcf568f |
| 85 | 部分成立 | RoguelikeStashedTicketUseView.OnLeaveClick 对应 StashedTicketUi。已有取消层，补 g_ui_btn_n 和剩余次数，按 TryGetEvent 继续使用或退出。 | 30271fa8 |
| 86 | 成立 | RL06MenuStashedTicketObject._RenderShowStatus 对应 StashedTicketInventory，无券时隐藏并关闭清单。 | b826365d |
| 87 | 部分成立 | BattleSettlementScreen.AddCard 单普通藏品改用 #26f4c6。19_reward_scrap_item 已接，完成态见 91。当前藏品类型未区分诅咒。 | 384a4925 |
| 88 | 部分成立 | 01_result 和 10_reward_leave 对应 BattleSettlementArt、BattleSettlementScreen。补受损闪光、希望指示图与升级扩散，确认纵坐标 362.2，粒子近似。 | 4b34e08c |
| 89 | 已修复 | BattleSettlementArt 已读取 PerfectChain。 | 7dc6d978 |
| 90 | 成立 | RoguelikeRewardEntryLevelAndExpView.DealWithAnimation 对应 BattleSettlementArt。比较战前战后 CommandLevel，按 show / show2 / show3 切位移并展示手牌上限奖励。 | 86bd2174 |
| 91 | 部分成立 | RoguelikeRewardListView._CheckIfFinish / _Dismiss 对应 BattleSettlementScreen。NRewardsScreen.IsComplete 触发 08_reward_btn_complete 与遮罩。救援已有文案，未完整复刻失败面板。_TryToRenderExDropTag 缺掉落来源，诅咒同 87。 | 2e0e9d4f |
| 92 | 部分成立 | panel_relic_confirm_dialog 与 relic_panel 已由 8c6d9f84 接入。CollectibleDialog 补底环和鹿影尘粒，材质近似。 | 5e3cfc9b |
| 93 | 成立 | relic_menu_item_obj、relic_item_obj 与 RelicPart.Render 对应 CollectibleBar、PartsBar。54 宽槽容纳 63 图标，补溢出、堆叠与消耗标记、长说明提示。 | 80e1b6a1 |
| 94 | 部分成立 | RoguelikeMenuRelicObject._RenderNewRelic 的计数高亮、阴影、音效、空栏隐藏与详情已接入。CollectibleBar 补 104 宽和激活轨道。 | 8d2d09c9 |

## 第四节独立预制体

| 原资源 | 复核结论 |
|---|---|
| panel_gain_scrap_dialog、gain_scrap_dialog_item | 成立。原页两个入口绑定 OnNextClicked。战利品有卡片，事件与探索没有独立全屏页。未找到能确认何时合并展示、何时阻塞流程的调用方。 |
| panel_cost_item_dialog | 部分成立。独立页绑定 OnCancel / EventOnConfirm。PartsSelectionScreen.ConfirmDiscard 复用 SacrificeJudge，确认后复核装载状态和实例 ID。丢弃已装载零件无确认的说法为误报。 |
| panel_relic_confirm_dialog、relic_panel | 已接入，见 92–94。 |
| door_anim_dialog | 已接入，见 888db1af 的 PassageUi 与跳过处理。 |
| common_toast | 部分成立。项目使用 RitsuToastService，未统一实现普通、超重、获得零件三分支。 |
| battle_toast_emergency、gold_steal、model_steal、step_steal | 紧急战斗提示已接入，详见开头的开战判定。其余三个偷取提示缺少对应战斗事件。 |
| special_buoy_appear_tip、zone_mission_tip、shadvr_die_tip | 三个独立横幅未接入。天气消除提示不能证明这三类的触发条件。 |
| panel_ending_dialog、topic_ending_view、ending_report | 独立结局及统计页未接入。沿用 STS2 终局流程，区别于第 87–91 项单场战利品。 |
| panel_battle_start、29_duel_result | 对决模式待定。后者位于 battle-victory-ui，现有 TiacauhDuelist 的 DuelPower 属敌人机制，不能作为模式入口。 |

## 第五节 STS2 适配

- 保留原生入口与交互。EnemyIntelModal 使用 NVerticalPopup 和 monster.CreateVisuals()，ModeMenu 使用 NSubmenuButton，PotionPackSelectionScreen 参照原生选卡。TeamEventUi、BugPopup、EmployInventory 分别承接多人镜像、错误和已雇佣列表。保留 NHoverTipSet 和手柄焦点。
- 保留玩法裁剪。塔防地形预览、干员立绘与气泡、职业筛选和佣兵装饰、派遣冲突标识、分队强化锁态与结局章、构想及探索工具分支均不因预制体存在而添加。战斗继续用 STS2 角色表现。
- 核对已有 ZoneEntry00–07、BlackFlowSpire_map_road.gdshader、cultivation.json（121 条 tracks）、StashTicketButton 和 BloodDebtGauge。此处记录对应实现，不代表逐帧一致。

## 验证范围

本轮以 e2884826 为基线。检查 .NET 9 构建、变更场景在 Godot 4.5.1 无窗口下加载并实例化、双语 JSON 解析及提交差异。交互抽查包括长文本布局、仓库恢复中断、派遣确认锁定与事件退出信号。无窗口测试不覆盖着色器最终画面、音频实播、STS2 完整跑局或联机同步。待补资源、未证实的调用关系和玩法取舍保留在对应行。
