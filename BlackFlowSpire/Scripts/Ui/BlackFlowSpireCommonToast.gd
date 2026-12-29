extends CanvasLayer

var _lifetime: Tween

func _ready() -> void:
	get_viewport().size_changed.connect(_layout)
	_layout()

func _layout() -> void:
	var viewport_size := get_viewport().get_visible_rect().size
	var factor := minf(viewport_size.x / 1280.0, viewport_size.y / 720.0)
	$Panel.scale = Vector2.ONE * factor
	# A purchase can cross capacity and trigger both notices in the same frame.
	$Panel.position = viewport_size * Vector2(0.5, 0.53 if $Panel/Overload.visible else 0.32) - $Panel.pivot_offset

func present(message: String, overloaded: bool, part: Texture2D) -> void:
	if _lifetime:
		_lifetime.kill()
	$Panel/Tint.visible = not overloaded and part == null
	$Panel/Normal.visible = not overloaded
	$Panel/Overload.visible = overloaded
	_layout()
	$Panel/Part.texture = part
	$Panel/Part.visible = part != null
	# Plain validation messages have no item icon.
	$Panel/Message.offset_left = 116.0 if overloaded or part else 19.0
	$Panel/Message.text = message
	$Panel.modulate.a = 0.0
	_lifetime = create_tween()
	_lifetime.tween_property($Panel, "modulate:a", 1.0, 0.12)
	_lifetime.tween_interval(1.8)
	_lifetime.tween_property($Panel, "modulate:a", 0.0, 0.25)
	_lifetime.tween_callback(queue_free)
