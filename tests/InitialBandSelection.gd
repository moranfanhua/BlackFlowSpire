extends SceneTree

var ids := []

func _initialize() -> void:
	run.call_deferred()
	create_timer(8.0).timeout.connect(quit.bind(1))

func run() -> void:
	if OS.get_cmdline_user_args().size() > 0:
		if not ProjectSettings.load_resource_pack(OS.get_cmdline_user_args()[0]):
			quit(1)
			return
	root.size = Vector2i(1280,720)
	var page = load("res://BlackFlowSpire/Scenes/Map/InitialBandSelection.tscn").instantiate()
	root.add_child(page)
	var catalog: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/localization/zhs/squads.json"))
	var prefix := "BLACK_FLOW_SPIRE.SQUAD."
	var rows := []
	for id in [1, 3, 4, 6, 8, 9, 10, 11, 12, 13, 14, 15, 17, 19, 21, 23, 24]:
		var key := prefix + str(id)
		var icon: int = {4: 5, 6: 7, 15: 16, 17: 18, 19: 20}.get(id, id)
		rows.append({"id": id, "icon": icon, "name": catalog[key + ".name"], "description": catalog[key + ".description"]})
	page.setup(rows, catalog[prefix + "title"], catalog[prefix + "confirm"])
	assert(page.get_node("Background").texture)
	for sprite in page.sprites.values():
		assert(sprite[0].atlas and sprite[1].get_shader_parameter("opacity"))
	for tracks in page.clips.values():
		assert(not tracks.is_empty())
	page.confirmed.connect(func(id): ids.append(id))
	page.set_operator(true)
	await create_timer(0.6).timeout
	for i in page.cards.size():
		assert(not page.cards[i].has_node("Locked"))
		assert(not page.cards[i].get_node("Description").text.is_empty())
		page._select(i)
		assert(page.selected == i)
	page._select(-1)
	assert(page.cards.size()==17 and page.sprites.size()==5 and page.clips.size()==4)
	for down in [true,false]:
		var ev := InputEventMouseButton.new()
		ev.position = Vector2(130,302)
		ev.button_index = MOUSE_BUTTON_LEFT
		ev.pressed = down
		root.push_input(ev,true)
	await create_timer(0.32).timeout
	assert(page.selected==0 and abs(page.cards[0].position.y+54)<0.01)
	page._click(Vector2(4*284+60,90))
	assert(page.selected==4)
	page._click(Vector2(-20,90))
	assert(page.selected==-1)
	page._click(Vector2(4*284+60,90))
	await create_timer(0.31).timeout
	page.born = null # Confirmation must also work without an entrance tween.
	page._click(Vector2(4*284+60,365))
	page._confirm()
	await create_timer(0.9).timeout
	assert(ids==[8])
	page.reset_selection()
	page.set_operator(false)
	page._click(Vector2(90,90))
	assert(page.selected==-1)
	for card in page.cards:
		assert(card.get_node("Icon").texture)
	page.set_operator(true)
	for down in [true,false]:
		var ev := InputEventMouseButton.new()
		ev.position = Vector2(1040 if down else 140,310)
		ev.button_index = MOUSE_BUTTON_LEFT
		ev.pressed = down
		root.push_input(ev,true)
		if down:
			var drag := InputEventMouseMotion.new()
			drag.button_mask = MOUSE_BUTTON_MASK_LEFT
			drag.position = Vector2(140,310)
			drag.relative = Vector2(-900,0)
			root.push_input(drag,true)
	assert(page.scroll>850 and page.selected==-1)
	page._scroll_to(page.limit)
	assert(not page.hint.visible)
	page.free()
	var scene = load("res://BlackFlowSpire/Scenes/Map/InitialBandSelection.tscn")
	page = scene.instantiate()
	root.add_child(page)
	rows.clear()
	for id in range(1, 7):
		rows.append({"id": id, "icon": id, "name": str(id), "description": "Attack · Skill · Power"})
	page.setup(rows, "Select", "Confirm", true)
	page.set_operator(true)
	assert(page.cards.size() == 6)
	for card in page.cards:
		assert(card.get_node("Icon").texture.resource_path.contains("rogue_6_start_"))
	page.free()
	page = scene.instantiate()
	root.add_child(page)
	var items := []
	for icon in ["warrior", "tank", "support"]:
		items.append({"name":"攻击招募券", "description":"随机展示4张攻击牌，选择1张加入牌组。", "icon":icon, "hint":"招募", "temporary":icon=="tank"})
	var focus = page.setup_tickets(items, "初始招募", "放弃剩余招募", "确认放弃", "", true)
	var fx = page.content.get_node("Leave/ConfirmParticles")
	assert(fx.BIRDS.get_size() == Vector2(128, 64) and fx.LIGHT.get_size() == Vector2(44, 44))
	assert(fx._birds.size() == 6 and fx._spots.size() == 5)
	assert(fx.get_index() > page.content.get_node("Leave/Background").get_index())
	assert(fx.get_index() < page.content.get_node("Leave/Bubble").get_index())
	for frame in range(300):
		fx._process(1.0 / 30.0)
	assert(fx._birds.size() in [8, 9])
	assert(fx._spots.size() >= 10 and fx._spots.size() <= 20)
	for spot in fx._spots:
		assert(spot.age >= 0 and spot.age < spot.life and spot.life >= 2 and spot.life <= 4)
	page.confirmed.connect(func(id): ids.append(id))
	await create_timer(0.6).timeout
	assert(focus == page.content.get_node("Slot1/Hotspot"))
	for i in range(1,4):
		assert(page.content.get_node("Slot%d/Icon" % i).texture)
		assert(page.content.get_node("Slot%d/recruit_btn" % i).texture)
	var third = page.content.get_node("Slot3/Hotspot")
	for down in [true, false]:
		var click := InputEventMouseButton.new()
		click.position = Vector2(915, 400)
		click.button_index = MOUSE_BUTTON_LEFT
		click.pressed = down
		root.push_input(click, true)
	assert(ids == [8,3])
	third.pressed.emit()
	assert(ids == [8,3])
	page.resume_tickets()
	for attempt in range(2):
		for down in [true, false]:
			var click := InputEventMouseButton.new()
			click.position = Vector2(1140, 345)
			click.button_index = MOUSE_BUTTON_LEFT
			click.pressed = down
			root.push_input(click, true)
		assert(ids == ([8,3] if attempt == 0 else [8,3,0]))
	page.free()
	page = scene.instantiate()
	root.add_child(page)
	items[0] = {"taken":"Strike"}
	items[2].icon = "all"
	page.setup_tickets(items, "Recruit", "Skip", "Confirm", "", false)
	assert(not page.content.has_node("Slot1/Hotspot"))
	assert(page.content.get_node("Slot3/Icon").texture)
	page.free()
	page = scene.instantiate()
	root.add_child(page)
	assert(page.setup_tickets([], "Recruit", "Skip", "Confirm", "Waiting", false) == null)
	assert(page.content.has_node("Waiting") and not page.content.has_node("Leave"))
	print("BAND_OK")
	quit()
