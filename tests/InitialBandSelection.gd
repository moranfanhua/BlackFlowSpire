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
	assert(page.cards.size()==17 and page.sprites.size()==3 and page.clips.size()==4)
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
	print("BAND_OK")
	quit()
