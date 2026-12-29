extends CanvasLayer

@onready var art: Control = $Passage
@onready var player: AnimationPlayer = $Passage/AnimationPlayer

func _ready() -> void:
	get_viewport().size_changed.connect(_resize)
	_resize()
	player.animation_finished.connect(_finish)
	player.play("show_portal")
	player.advance(0.0)

func _resize() -> void:
	var area := get_viewport().get_visible_rect().size
	art.scale = Vector2.ONE * minf(area.x / art.size.x, area.y / art.size.y)
	art.position = (area - art.size) * 0.5

func _input(event: InputEvent) -> void:
	get_viewport().set_input_as_handled()
	if (event.is_action_pressed("ui_cancel") or event.is_action_pressed("ui_accept")
			or event.is_action_pressed("ui_select")
			or (InputMap.has_action("mega_back") and event.is_action_pressed("mega_back"))):
		queue_free()
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and event.pressed:
		if art.get_node("btn_continue/hotspot").get_global_rect().has_point(event.position):
			queue_free()
	elif event is InputEventScreenTouch and event.pressed:
		if art.get_node("btn_continue/hotspot").get_global_rect().has_point(event.position):
			queue_free()

func _finish(_animation: StringName) -> void:
	queue_free()
