extends Button

const STAR := preload("res://BlackFlowSpire/Images/Map/Movement/move_mode_icon_times.png")
const EMPTY_STAR := preload("res://BlackFlowSpire/Images/Map/Movement/move_mode_icon_times_empty.png")
const STAR_POSITIONS := [Vector2(348.3, 4.9), Vector2(358.6, 12.7), Vector2(362.9, 28.4), Vector2(361.3, 45.5), Vector2(359.4, 63.5)]
const STAR_ANGLES := [0.0, 26.634, 48.663, 90.488, -73.968]

func bind_mode(title: String, description: String, icon: String, uses: int, maximum: int, remaining: String, equipped: String) -> void:
	var is_part := not icon.is_empty()
	$Walk.visible = not is_part
	$PartRing.visible = is_part
	$PartArt.visible = is_part
	$Remaining.visible = is_part
	$Name.text = title
	$Name.add_theme_font_size_override("font_size", 16 if is_part else 17)
	$Description.text = description
	$Description.offset_top = 40.0 if is_part else 9.0
	$Badge/Text.text = equipped
	tooltip_text = title
	if not is_part: return
	$PartArt.texture = load("res://BlackFlowSpire/Images/Parts/%s.png" % icon)
	var count := $Remaining/Count as Label
	count.text = remaining
	$Remaining/Pill.size.x = count.get_minimum_size().x + 65.0
	for index in mini(maximum, STAR_POSITIONS.size()):
		var star := TextureRect.new()
		star.texture = STAR if index < uses else EMPTY_STAR
		star.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
		star.size = Vector2(20, 22)
		star.position = STAR_POSITIONS[index]
		star.pivot_offset = star.size / 2.0
		star.rotation_degrees = STAR_ANGLES[index]
		star.mouse_filter = Control.MOUSE_FILTER_IGNORE
		$Stars.add_child(star)

func mark_selected(selected: bool) -> void:
	$Selected.visible = selected
	$Badge.visible = selected
