extends Control

# rl06_zone_normal_node_view/name_bkg has a centered pivot and a 350-unit layout cap.
const MAX_WIDTH := 350.0
const CENTER := Vector2(40, 80.37)

func bind_caption(caption: String, completed: bool, reachable: bool) -> void:
	visible=not caption.is_empty()
	$Row/Name.text=caption
	$Row/Completed.visible=completed
	set_reachable(reachable)
	_fit_text()

func set_reachable(reachable: bool) -> void:
	$Row/Name.add_theme_color_override("font_color",Color.WHITE if reachable else Color("a5aca8"))

func _fit_text() -> void:
	var label := $Row/Name as Label
	var font := label.get_theme_font("font")
	var mark_width := 0.0
	if $Row/Completed.visible:
		mark_width = $Row/Completed.custom_minimum_size.x + $Row.get_theme_constant("separation")
	var padding: float = $Row.offset_left - $Row.offset_right + mark_width
	var width := ceilf(font.get_string_size(label.text, HORIZONTAL_ALIGNMENT_LEFT, -1, 20).x)
	size.x = clampf(width + padding, $Background.get_minimum_size().x, MAX_WIDTH)
	pivot_offset = size / 2.0
	position = CENTER - pivot_offset
	var available := size.x - padding
	var font_size := 20
	while font_size > 1:
		var bounds := font.get_multiline_string_size(label.text, HORIZONTAL_ALIGNMENT_LEFT, available, font_size,
			-1, TextServer.BREAK_MANDATORY | TextServer.BREAK_WORD_BOUND | TextServer.BREAK_ADAPTIVE)
		if bounds.y <= 64 and bounds.y <= 2 * font.get_height(font_size): break
		font_size -= 1
	label.add_theme_font_size_override("font_size", font_size)
	label.custom_minimum_size.x = minf(available, width)
