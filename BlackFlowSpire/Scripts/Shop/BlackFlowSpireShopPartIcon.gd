extends Control

const USED := preload("res://BlackFlowSpire/Images/Shop/part-use.png")
const EMPTY_USE := preload("res://BlackFlowSpire/Images/Shop/part-use-empty.png")

const CENTERS := [Vector2(29.4, -50.4), Vector2(39.7, -42.6), Vector2(44, -26.9), Vector2(42.4, -9.8), Vector2(40.5, 8.2)]
const ANGLES := [0.0, 26.634, 48.663, 90.488, -73.968]

func bind_part(icon_id: String, category: String, uses: int, max_uses: int, loaded: bool, detail := false) -> void:
	$Ring.texture = load("res://BlackFlowSpire/Images/Shop/part-%s-ring.png" % category)
	$Type.texture = load("res://BlackFlowSpire/Images/Shop/part-%s-type.png" % category)
	$Artwork.texture = load("res://BlackFlowSpire/Images/Parts/%s.png" % icon_id)
	$Loaded.visible = loaded and not detail
	var factor := 1.4 if detail else 1.0
	var center := Vector2(94.1, 75.7) if detail else Vector2(84.2, 82)
	for child in $Uses.get_children():
		$Uses.remove_child(child)
		child.queue_free()
	for index in mini(max_uses, CENTERS.size()):
		var star := TextureRect.new()
		star.texture = USED if index < uses else EMPTY_USE
		star.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
		star.size = Vector2(20, 22) * factor
		star.pivot_offset = star.size / 2
		star.position = center + CENTERS[index] * factor - star.pivot_offset
		star.rotation_degrees = ANGLES[index]
		star.mouse_filter = Control.MOUSE_FILTER_IGNORE
		$Uses.add_child(star)
