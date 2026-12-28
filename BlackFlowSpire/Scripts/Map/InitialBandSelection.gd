extends Control

signal confirmed(id: int)

const FONT = preload("res://BlackFlowSpire/Fonts/Body.tres")
const CONFIRM_FX = preload("res://BlackFlowSpire/Scripts/Map/InitialConfirmParticles.gd")
const PITCH := 284.0
const WIDTH := 264.0
const HEIGHT := 562.0
const VIEW_HEIGHT := 720.0

@onready var page: Control = $InitialBandSelection
@onready var content: Control = $InitialBandSelection/Content
@onready var hint: Control = $InitialBandSelection/RightHint
var cards: Array[Control] = []
var rows: Array
var sprites := {}
var clips := {}
var selected := -1
var enabled := false
var submitting := false
var scroll := 0.0
var limit := 0.0
var pressed := false
var born: Tween
var dragged := false
var origin := Vector2.ZERO
var start_scroll := 0.0
var velocity := 0.0

const IMAGES := "res://BlackFlowSpire/Images/InitialBand/"

func setup(choices: Array, title: String, confirm: String, recruit_sets := false) -> void:
	rows = choices
	$InitialBandSelection/StepHint.text = title
	$Background.texture = load(IMAGES + "init_bg_rl06.png")
	_read_atlas()
	for clip in ["card_born", "card_recycle", "option_active", "option_disactive"]:
		var path := "res://BlackFlowSpire/Animations/InitialBand/%s.json" % clip
		clips[clip] = JSON.parse_string(FileAccess.get_file_as_string(path))
	var pattern := "rogue_6_start_%d.png" if recruit_sets else "rogue_6_band_%d.png"
	if recruit_sets: _step(1)
	for row in rows:
		_build_card(row, load(IMAGES + pattern % int(row.icon)), confirm)
	resized.connect(_layout)
	_layout()
	born = _play("card_born", 0.5 + maxf(0, cards.size() - 1) * 0.05, _born)

# Unity stores the atlas rectangles from the bottom left, with opacity in a separate page.
func _read_atlas() -> void:
	var atlas: Array = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/InitialBandAtlas.json"))
	var pages := {}
	var shader := Shader.new()
	shader.code = """shader_type canvas_item;
	uniform sampler2D opacity : filter_linear;
	void fragment() { COLOR.a *= texture(opacity, UV).r; }"""
	for s in atlas:
		if not pages.has(s.atlas):
			var base := IMAGES + "InitAtlas_rl06_%d" % int(s.atlas)
			var material := ShaderMaterial.new()
			material.shader = shader
			material.set_shader_parameter("opacity", load(base + "a.png"))
			pages[s.atlas] = [load(base + ".png"), material]
		var region := AtlasTexture.new()
		region.atlas = pages[s.atlas][0]
		if not region.atlas:
			continue
		var r: Dictionary = s.rect
		region.region = Rect2(r.x, region.atlas.get_height() - r.y - r.h, r.w, r.h)
		region.filter_clip = true
		sprites[s.name] = [region, pages[s.atlas][1]]

func _place(parent: Control, node: Control, key: String, rect: Rect2) -> Control:
	node.name = key
	node.mouse_filter = MOUSE_FILTER_IGNORE
	parent.add_child(node)
	node.position = rect.position
	node.size = rect.size
	return node

func _image(parent: Control, key: String, rect: Rect2) -> TextureRect:
	var node := TextureRect.new()
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	if sprites.has(key):
		node.texture = sprites[key][0]
		node.material = sprites[key][1]
	_place(parent, node, key, rect)
	return node

func _label(parent: Control, key: String, text: String, rect: Rect2, pixels: int) -> Label:
	var label := Label.new()
	label.add_theme_font_override("font", FONT)
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.add_theme_constant_override("line_spacing", -2)
	label.clip_text = true
	label.size = rect.size
	label.text = text
	while pixels > 10 and FONT.get_multiline_string_size(text, HORIZONTAL_ALIGNMENT_CENTER, rect.size.x, pixels).y > rect.size.y:
		pixels -= 1
	label.add_theme_font_size_override("font_size", pixels)
	_place(parent, label, key, rect)
	return label

func _build_card(row: Dictionary, icon: Texture2D, confirm: String) -> void:
	var card := _place(content, Control.new(), "Band%d" % int(row.id), Rect2(cards.size() * PITCH, 0, WIDTH, HEIGHT))
	cards.append(card)
	_image(card, "option_bg", Rect2(-7, -16, 278, 574))
	var glow := _image(card, "option_bg_select", Rect2(-14, 239.7, 292, 292))
	glow.modulate.a = 0
	var emblem := _image(card, "Icon", Rect2(32, 24, 200, 200))
	emblem.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	emblem.texture = icon
	_label(card, "Title", row.name, Rect2(13, 231.45, 238, 48.5), 25)
	var line := ColorRect.new()
	line.color = Color(1, 1, 1, 0.2)
	_place(card, line, "Separator", Rect2(22, 281.9, 220, 2))
	var desc := _label(card, "Description", row.description, Rect2(15, 288.6, 234, 86.8), 20)
	desc.vertical_alignment = VERTICAL_ALIGNMENT_TOP
	if desc.get_line_count() > 1: desc.horizontal_alignment = HORIZONTAL_ALIGNMENT_LEFT
	desc.modulate = Color("c6c6c6")
	var panel := _place(card, Control.new(), "Confirm", Rect2(-7, 359.5, 278, 105))
	_image(panel, "select_check", Rect2(106.5, 47.5, 65, 65))
	_label(panel, "Hint", confirm, Rect2(59, 9.4, 160, 30), 16).modulate = Color("c6c6c6")
	panel.modulate.a = 0
	panel.hide()

func _layout() -> void:
	var ratio := size.y / VIEW_HEIGHT
	if ratio <= 0: return
	page.scale = Vector2.ONE * ratio
	page.position.x = size.x / 2
	var width := size.x / ratio
	limit = maxf(0, 80 + cards.size() * PITCH - 20 - width)
	hint.position = Vector2(width / 2 - 64, VIEW_HEIGHT - 298.5)
	content.position.y = VIEW_HEIGHT + 94 - 40 - HEIGHT
	_scroll_to(scroll)

func _scroll_to(value: float) -> void:
	scroll = clampf(value, 0, limit)
	var total := cards.size() * PITCH - 20.0
	content.position.x = -total / 2 if limit <= 0 else -page.position.x / page.scale.x + 40 - scroll
	hint.visible = limit - scroll > 140

# Sample the unpacked Unity float keys as cubic Hermite segments (tangents are per second).
func _sample(clip: String, attribute: String, time: float, fallback: float) -> float:
	for track in clips.get(clip, []):
		if track.attribute != attribute: continue
		var keys: Array = track.keys
		if time <= keys[0].time: return keys[0].value
		for i in range(1, keys.size()):
			var a: Dictionary = keys[i - 1]
			var b: Dictionary = keys[i]
			if time > b.time: continue
			var dt: float = b.time - a.time
			var t: float = (time - a.time) / dt
			var u := 1.0 - t
			return lerpf(a.value, b.value, t * t * (3 - 2 * t)) + dt * t * u * (u * a.outSlope - t * b.inSlope)
		return keys.back().value
	return fallback

func _play(clip: String, duration: float, update: Callable) -> Tween:
	var apply := func(t: float): update.call(clip, t, t / duration)
	apply.call(0.0)
	var anim := create_tween()
	anim.tween_method(apply, 0.0, duration, duration)
	return anim

func _born(clip: String, t: float, _fraction: float) -> void:
	for i in cards.size():
		var local := clampf(t - i * 0.05, 0, 0.5)
		cards[i].modulate.a = _sample(clip, "m_Alpha", local, local * 2)
		cards[i].position.x = i * PITCH + _sample(clip, "m_AnchoredPosition.x", local, 100 * (local * 2 - 1))

func _animate_card(clip: String, t: float, fraction: float, card: Control) -> void:
	var active := clip == "option_active"
	var amount := fraction if active else 1 - fraction
	var alpha := _sample(clip, "m_Alpha", t, amount)
	card.position.y = -_sample(clip, "m_AnchoredPosition.y", t, amount * 54)
	card.get_node("option_bg_select").modulate.a = alpha
	var panel: Control = card.get_node("Confirm")
	panel.visible = t >= 1.0 / 60 if active else t < 1.0 / 6
	panel.modulate.a = alpha

func _activate(index: int, active: bool) -> void:
	var card := cards[index]
	var previous: Tween = card.get_meta("animation") if card.has_meta("animation") else null
	if previous: previous.kill()
	var anim := _play("option_active" if active else "option_disactive", 16.0 / 60, _animate_card.bind(card))
	card.set_meta("animation", anim)

func _select(index: int) -> void:
	if not enabled or submitting or selected == index: return
	if selected >= 0: _activate(selected, false)
	selected = index
	if selected >= 0: _activate(selected, true)

func _recycle(clip: String, t: float, fraction: float) -> void:
	var width := _sample(clip, "m_SizeDelta.x", t, WIDTH - fraction * PITCH)
	var card := cards[selected]
	card.modulate.a = _sample(clip, "m_Alpha", t, 1 - fraction)
	card.position.x = selected * PITCH + (width - WIDTH) / 2
	for i in range(selected + 1, cards.size()):
		cards[i].position.x = i * PITCH + width - WIDTH

func _confirm() -> void:
	if not enabled or submitting or selected < 0 or not cards[selected].get_node("Confirm").visible: return
	submitting = true
	if born != null and born.is_running():
		born.kill()
		_born("card_born", 0.5 + cards.size() * 0.05, 1.0)
	velocity = 0
	var burst := CPUParticles2D.new()
	burst.position = cards[selected].position + cards[selected].size / 2
	burst.one_shot = true
	burst.explosiveness = 1.0
	burst.amount = 60
	burst.lifetime = 0.65
	burst.spread = 180
	burst.gravity = Vector2.ZERO
	burst.initial_velocity_min = 90
	burst.initial_velocity_max = 370
	burst.scale_amount_min = 1.0
	burst.scale_amount_max = 4.0
	burst.color = Color(0.6, 1, 0.8, 0.9)
	content.add_child(burst)
	burst.finished.connect(burst.queue_free)
	burst.restart()
	await _play("card_recycle", 50.0 / 60, _recycle).finished
	confirmed.emit(int(rows[selected].id))

func reset_selection() -> void:
	submitting = false
	for i in cards.size():
		cards[i].position.x = i * PITCH
		cards[i].modulate.a = 1
	if selected >= 0: _activate(selected, false)
	selected = -1

func set_operator(value: bool) -> Control:
	if enabled != value and not submitting: reset_selection()
	enabled = value
	focus_mode = FOCUS_ALL if enabled else FOCUS_NONE
	return self if enabled else null

func _click(point: Vector2) -> void:
	for i in cards.size():
		var local := point - cards[i].position
		if i == selected and cards[i].get_node("Confirm").get_rect().has_point(local):
			_confirm()
			return
		if Rect2(0, -15, WIDTH, 430).has_point(local):
			_select(i)
			return
	_select(-1)

func _gui_input(event: InputEvent) -> void:
	if submitting or cards.is_empty() or (born and born.is_running()): return
	if event is InputEventMouseButton:
		if event.button_index == MOUSE_BUTTON_LEFT:
			var was_pressed := pressed
			pressed = event.pressed
			if pressed:
				if enabled: grab_focus()
				origin = event.position
				start_scroll = scroll
				velocity = 0
				dragged = false
			elif was_pressed and not dragged:
				_click((event.position - page.position) / page.scale - content.position)
		elif event.pressed:
			if event.button_index in [MOUSE_BUTTON_WHEEL_UP, MOUSE_BUTTON_WHEEL_LEFT]: velocity = -1200
			if event.button_index in [MOUSE_BUTTON_WHEEL_DOWN, MOUSE_BUTTON_WHEEL_RIGHT]: velocity = 1200
	elif event is InputEventMouseMotion and pressed:
		var dx: float = (event.position.x - origin.x) / page.scale.x
		dragged = dragged or absf(dx) > 6
		if dragged:
			_scroll_to(start_scroll - dx)
			velocity = -event.velocity.x / page.scale.x
	elif event.is_action_pressed("ui_accept"):
		if selected < 0: _select(0)
		else: _confirm()
	elif event.is_action_pressed("ui_cancel"):
		_select(-1)
	elif event.is_action_pressed("ui_left") or event.is_action_pressed("ui_right"):
		var direction := 1 if event.is_action_pressed("ui_right") else -1
		var next := selected + direction
		if next >= 0 and next < cards.size():
			_select(next)
			_scroll_to(next * PITCH - size.x / page.scale.x / 2 + 172)
	else: return
	accept_event()

func _process(delta: float) -> void:
	if pressed or absf(velocity) < 1: return
	_scroll_to(scroll + velocity * delta)
	velocity *= pow(0.135, delta)

func _step(index: int, animate := true) -> void:
	var bar := $InitialBandSelection/StepProgress
	var update := func(value: float):
		bar.get_node("Current").position.x = value
		bar.get_node("Completed").size.x = value
		bar.get_node("Middle").color = Color.WHITE if value >= 122 else bar.color
	if not animate:
		update.call(122.0 * index)
		return
	update.call(122.0 * (index - 1))
	create_tween().tween_method(update, 122.0 * (index - 1), 122.0 * index, 0.3)

func setup_tickets(items: Array, title: String, skip: String, confirm: String, wait: String, animate: bool) -> Control:
	$Background.texture = load(IMAGES + "init_bg_rl06.png")
	$InitialBandSelection/StepHint.text = title
	_step(2, animate)
	hint.hide()
	_read_atlas()
	resized.connect(_ticket_layout)
	_ticket_layout()
	if not wait.is_empty():
		_label(content, "Waiting", wait, Rect2(140, 315, 1000, 90), 28)
		return null
	var first: Button
	for i in items.size():
		var row: Dictionary = items[i]
		var slot := _place(content, Control.new(), "Slot%d" % (i + 1), Rect2(214.5 + 289 * i, 110.5, 273, 499))
		if row.has("taken"):
			_image(slot, "select_check", Rect2(104, 393, 65, 65))
			_label(slot, "Name", row.taken, Rect2(15, 331, 243, 60), 23)
			continue
		_image(slot, "recruit_bg1", Rect2(-7, -39.5, 273, 596))
		var icon := _image(slot, "Icon", Rect2(46.5, 41.5, 180, 180))
		icon.texture = load(IMAGES + "rogue_6_recruit_ticket_%s.png" % row.icon)
		_label(slot, "Title", row.name, Rect2(22, 204.2, 229, 30), 23)
		var line := ColorRect.new()
		line.color = Color(1, 1, 1, 0.2)
		_place(slot, line, "Line", Rect2(30, 246.6, 213, 2))
		_label(slot, "Description", row.description, Rect2(22, 252.9, 229, 65), 18).modulate = Color("b1b1b1")
		var tint := Color("26f4c6") if not row.temporary else Color("ffcc70")
		_image(slot, "recruit_btn", Rect2(36, 369.6, 201, 76)).modulate = tint
		_label(slot, "Hint", row.hint, Rect2(56.5, 381.6, 160, 52), 23)
		var button := _hotspot(slot, row.name, Rect2(0, -32, 273, 531))
		button.pressed.connect(_use_ticket.bind(i + 1))
		if first == null: first = button
	var leave := _place(content, Control.new(), "Leave", Rect2(1010, 0, 270, 720))
	_image(leave, "Background", Rect2(-33.3, 196.3, 354, 341)).texture = load(IMAGES + "enter_btn_bg.png")
	var fx := CONFIRM_FX.new()
	fx.name = "ConfirmParticles"
	fx.position = leave.size * 0.5 + Vector2(1.6, 13.16)
	leave.add_child(fx)
	_image(leave, "Bubble", Rect2(91.9, 438.2, 92, 120)).texture = load(IMAGES + "enter_bubble.png")
	var caption := _label(leave, "Caption", skip, Rect2(41, 525, 192, 54), 20)
	caption.add_theme_constant_override("outline_size", 5)
	var exit := _hotspot(leave, skip, Rect2(65, 255, 196, 328))
	exit.pressed.connect(func():
		if caption.text == confirm: _use_ticket(0)
		else: caption.text = confirm)
	exit.focus_exited.connect(func(): caption.text = skip)
	if animate:
		clips.card_born = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Animations/InitialBand/card_born.json"))
		_play("card_born", 0.5, func(clip, t, fraction):
			content.modulate.a = _sample(clip, "m_Alpha", t, fraction)
			content.position.x = -640 + _sample(clip, "m_AnchoredPosition.x", t, 0))
	return first

func _hotspot(parent: Control, title: String, rect: Rect2) -> Button:
	var button := Button.new()
	_place(parent, button, "Hotspot", rect)
	button.mouse_filter = MOUSE_FILTER_STOP
	button.flat = true
	button.accessibility_name = title
	return button

func _use_ticket(id: int) -> void:
	if submitting: return
	submitting = true
	content.focus_behavior_recursive = FOCUS_BEHAVIOR_DISABLED
	confirmed.emit(id)

func resume_tickets() -> void:
	submitting = false
	content.focus_behavior_recursive = FOCUS_BEHAVIOR_INHERITED

func _ticket_layout() -> void:
	var scale_factor := minf(size.x / 1280.0, size.y / VIEW_HEIGHT)
	page.scale = Vector2.ONE * scale_factor
	page.position = size / 2 - Vector2(0, VIEW_HEIGHT / 2) * scale_factor
	content.position = Vector2(-640, 0)
