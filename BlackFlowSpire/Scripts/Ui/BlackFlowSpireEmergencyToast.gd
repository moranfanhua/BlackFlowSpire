extends Control

func _ready() -> void:
	var prefix: Label = $Panel/Prefix
	var title: Label = $Panel/Title
	var available := title.offset_right - prefix.offset_left
	for font_size in range(30, 15, -1):
		prefix.add_theme_font_size_override("font_size", font_size)
		title.add_theme_font_size_override("font_size", font_size)
		if prefix.get_minimum_size().x + title.get_minimum_size().x <= available:
			break
	resized.connect(_layout)
	_layout()
	var tween := create_tween()
	tween.tween_property(self, "modulate:a", 1.0, 0.2).from(0.0)
	tween.tween_interval(8.0)
	tween.tween_property(self, "modulate:a", 0.0, 0.2)
	tween.tween_callback(queue_free)

func _layout() -> void:
	# Leave the wave banner at 25% of the combat viewport unobstructed.
	var factor := minf(size.x / 1920.0, size.y / 1080.0)
	$Panel.scale = Vector2.ONE * factor
	$Panel.position = size * Vector2(0.5, 0.15) - $Panel.pivot_offset
