extends Control

signal confirmed(id: int)

const FONT = preload("res://BlackFlowSpire/Fonts/Body.tres")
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

func setup(directory: String, choices: Array, title: String, confirm: String) -> void:
	rows = choices
	$InitialBandSelection/StepHint.text = title
	var theme_found := FileAccess.file_exists(directory + "/atlases/InitAtlas_rl06.json")
	if theme_found:
		$Background.texture = _texture(directory + "/sprites/init_bg_rl06.png")
		_read_atlas(directory)
		for clip in ["card_born", "card_recycle", "option_active", "option_disactive"]:
			var path: String = directory + "/animations/init_" + clip + "/curves.json"
			if FileAccess.file_exists(path):
				clips[clip] = JSON.parse_string(FileAccess.get_file_as_string(path)).tracks
	else:
		push_warning("Missing external RL06 theme: " + directory)
		$Background.texture = load("res://BlackFlowSpire/Images/Map/Backgrounds/rogue_6_map_1.png")
	for row in rows:
		var icon_path := directory + "/sprites/rogue_6_band_%d.png" % int(row.icon)
		if not FileAccess.file_exists(icon_path):
			icon_path = icon_path.replace("/sprites/", "/textures/")
		_build_card(row, _texture(icon_path), confirm)
	resized.connect(_layout)
	_layout()
	born = _play("card_born", 0.5, _born)

func _texture(path: String) -> Texture2D:
	if not FileAccess.file_exists(path):
		return null
	var image := Image.load_from_file(path)
	return ImageTexture.create_from_image(image) if image != null else null

# Unity stores the atlas rectangles from the bottom left, with opacity in a separate page.
func _read_atlas(directory: String) -> void:
	var atlas: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(directory + "/atlases/InitAtlas_rl06.json"))
	var pages := {}
	var shader := Shader.new()
	shader.code = """shader_type canvas_item;
	uniform sampler2D opacity : filter_linear;
	void fragment() { COLOR.a *= texture(opacity, UV).r; }"""
	for s in atlas._sprites:
		if s.name not in ["option_bg", "option_bg_select", "select_check"]:
			continue
		if not pages.has(s.atlas):
			var base := directory + "/textures/InitAtlas_rl06#%d" % int(s.atlas)
			var material := ShaderMaterial.new()
			material.shader = shader
			material.set_shader_parameter("opacity", _texture(base + "a.png"))
			pages[s.atlas] = [_texture(base + ".png"), material]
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
	content.position.x = -page.position.x / page.scale.x + 40 - scroll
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

func _born(clip: String, t: float, fraction: float) -> void:
	content.modulate.a = _sample(clip, "m_Alpha", t, fraction)
	var offset := _sample(clip, "m_AnchoredPosition.x", t, 100 * (fraction - 1))
	for i in cards.size():
		cards[i].position.x = i * PITCH + offset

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
	if born.is_running():
		born.kill()
		_born("card_born", 0.5, 1.0)
	velocity = 0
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
	if submitting: return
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
