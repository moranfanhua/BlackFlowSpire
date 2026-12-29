extends TextureRect

@export var icons: Array[Texture2D]
const HALF_SWITCH := 0.6
const STAY := 1.5

func _ready() -> void:
	if icons.is_empty():
		hide()
		return
	modulate.a = 0.0
	$Icon.texture = icons[0]
	var playback := create_tween()
	# RL06NodeBuoyView.SetShow stops on the first hold for a single item.
	if icons.size() == 1:
		playback.tween_property(self, "modulate:a", 1.0, HALF_SWITCH)
		return
	playback.set_loops()
	for icon in icons:
		playback.tween_callback($Icon.set_texture.bind(icon))
		playback.tween_property(self, "modulate:a", 1.0, HALF_SWITCH)
		playback.tween_interval(STAY)
		playback.tween_property(self, "modulate:a", 0.0, HALF_SWITCH)
