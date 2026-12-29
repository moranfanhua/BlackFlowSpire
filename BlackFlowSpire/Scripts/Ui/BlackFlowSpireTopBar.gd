@tool
extends Control

const DESIGN_SIZE := Vector2(1422.222222, 800.0)
const ROW_HEIGHT := 64.0
const MASK_HEIGHT := 161.0

func _ready() -> void:
	if not Engine.is_editor_hint():
		_apply_scalable_fonts()
		set_process_input(false)
		$DismissStatus.pressed.connect(close_status)
		visibility_changed.connect(close_status)
	resized.connect(_layout)
	_layout()

func _apply_scalable_fonts() -> void:
	var fonts: Dictionary[FontVariation, FontVariation] = {}
	for node in $Canvas.find_children("*", "Label", true, false):
		var label := node as Label
		var source := label.get_theme_font("font") as FontVariation
		if source == null or not source.base_font is FontFile:
			continue
		if not fonts.has(source):
			# Raster glyphs are otherwise enlarged with the whole HUD canvas.
			var scalable := source.duplicate() as FontVariation
			var face := source.base_font.duplicate() as FontFile
			face.multichannel_signed_distance_field = true
			scalable.base_font = face
			fonts[source] = scalable
		label.add_theme_font_override("font", fonts[source])

func _layout() -> void:
	var factor := minf(size.x / DESIGN_SIZE.x, size.y / DESIGN_SIZE.y)
	if factor <= 0.0:
		return
	$Canvas.scale = Vector2.ONE * factor
	$Canvas.size = Vector2(size.x / factor, ROW_HEIGHT)
	$TopMask.offset_bottom = MASK_HEIGHT * factor

func show_status(level: bool, message: String) -> void:
	var panel := $Canvas/Status as PanelContainer
	panel.position.x = 299.8 if level else 146.0
	var label := panel.get_node("Text") as Label
	var width := 295 if level else 350
	label.size.x = width - 60
	var rows := $Canvas/Status/LevelRows
	label.visible = not level
	rows.visible = level
	if level:
		var parts := message.split("\n")
		rows.get_node("Heading").text = parts[0]
		rows.get_node("Hope").visible = parts.size() > 1
		rows.get_node("Hope/Value").text = parts[1] if parts.size() > 1 else ""
		rows.get_node("Hand").visible = parts.size() > 2
		rows.get_node("Hand/Value").text = parts[2] if parts.size() > 2 else ""
	else:
		label.text = message
	panel.size = Vector2(width, 0)
	panel.custom_minimum_size.x = width
	panel.reset_size.call_deferred()
	panel.show()
	$DismissStatus.show()
	set_process_input(true)

func _input(event: InputEvent) -> void:
	if not $Canvas/Status.is_visible_in_tree(): return
	if event.is_action_pressed("ui_cancel") or (InputMap.has_action("mega_back") and event.is_action_pressed("mega_back")):
		get_viewport().set_input_as_handled()
		close_status()

func close_status() -> void:
	set_process_input(false)
	$Canvas/Status.hide()
	$DismissStatus.hide()
