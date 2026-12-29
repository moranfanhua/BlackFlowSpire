extends Control
@export var details_entry := false
@export var side_panel_start: float = -1.0
var _side_title: Label
var _side_band: Control
var _side_info: Control
var _side_base: Dictionary
var _text_layout_queued := false
var _details_playback: Tween
var _clips: Dictionary
const Curves = preload("res://BlackFlowSpire/Scripts/Map/BlackFlowSpireMarkerAnimation.gd")
const THEME_ART := {1: "ThemeSpots", 2: "ThemeVine", 3: "ThemeBloom"}
const INFO_COLORS := {
	"grey": Color("444444"), "cyan": Color("7ecacc"),
	"green": Color("005c32"), "final_green": Color("698e00"),
	"purple": Color("6b4c88"), "red": Color("980000"), "yellow": Color("fab619")
}

func _ready() -> void:
	resized.connect(_layout)
	if side_panel_start >= 0.0:
		_side_title = get_node("%NodeTitle") as Label
		_side_band = get_node("Canvas/TitleBand") as Control
		_side_info = get_node("Canvas/InfoBand") as Control
		_side_base = {
			"title_height": _side_title.size.y,
			"band_height": _side_band.size.y,
			"info_y": _side_info.position.y,
		}
		_side_title.minimum_size_changed.connect(_queue_text_layout)
	_layout()
	if details_entry:
		play_node_details()

static func _detail_track(clip: Dictionary, path: String, attribute: String) -> Dictionary:
	for track: Dictionary in clip.tracks:
		if track.path == path and track.attribute == attribute:
			return track
	push_error("Missing node detail track %s/%s" % [path, attribute])
	return {}

func play_node_details() -> void:
	if _details_playback: _details_playback.kill()
	if _clips.is_empty():
		_clips = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/Presentation/map.json"))
	var content: Dictionary = _clips.entry_node_detail_content
	var background: Dictionary = _clips.entry_node_detail_bg
	var palette: Dictionary = _clips.entry_node_detail_color
	var button := get_node_or_null("%MoveToSelectedNode") as CanvasItem
	if not button: button = get_node_or_null("%StartHuntBattle") as CanvasItem
	var bg := get_node_or_null("Canvas/Background" if details_entry else "Background") as CanvasItem
	var button_alpha := _detail_track(content, "button_confirm", "m_Alpha")
	var bg_alpha := _detail_track(background, "group_bg/bg_right2", "m_Color.a")
	var accents := {}
	for number in THEME_ART:
		var item := get_node_or_null("Canvas/" + THEME_ART[number]) as CanvasItem
		if item:
			accents[item] = _detail_track(palette, "group_color_front/deco_color_%d" % number, "m_Color.a")
	var dust := get_node_or_null("Canvas/Dust") as CanvasItem
	if dust:
		accents[dust] = _detail_track(background, "particle_front_ctrl", "m_Alpha")
	var reveal := _detail_track(palette, "group_vine/main", "_floatProperty3.floatValue")
	var sweep := _detail_track(palette, "group_vine/main _sweep", "_floatProperty4.floatValue")
	var red := get_node_or_null("Canvas/RedEffect") as Node2D
	var sample := func(time: float) -> void:
		if red:
			var burst := red.get_node("particle_burst_smoke_color") as CPUParticles2D
			var was_active := burst.visible
			Curves.apply(red, palette, time)
			if burst.visible and not was_active:
				burst.restart()
			var grow := red.get_node("group_vine/main").material as ShaderMaterial
			grow.set_shader_parameter("threshold", Curves.sample(reveal, time))
			grow.set_shader_parameter("tail", Curves.sample(sweep, time))
		if button:
			button.modulate.a = float(Curves.sample(button_alpha, time))
		if bg:
			bg.modulate.a = clampf(float(Curves.sample(bg_alpha, time)), 0.0, 1.0)
		# Keep the authored opacity in modulate, including on repeated entries.
		for item: CanvasItem in accents:
			item.self_modulate.a = clampf(float(Curves.sample(accents[item], time)), 0.0, 1.0)
	_details_playback = create_tween()
	_details_playback.tween_method(sample, 0.0, palette.last_key_time, palette.last_key_time)
	sample.call(0.0)

func _layout() -> void:
	var canvas := get_node("Canvas") as Control
	var factor := minf(size.x/1280.0, size.y/720.0)
	canvas.scale = Vector2.ONE*factor
	canvas.position = (size-Vector2(1280,720)*factor)/2.0
	if side_panel_start >= 0.0:
		var background := get_node("Background") as Control
		var left := canvas.position.x + side_panel_start * factor
		background.position = Vector2(left, 0.0)
		background.size = Vector2(maxf(0.0, size.x-left), size.y)
		$Background/Paper.offset_left = -473.0 * factor
		_queue_text_layout()

# Shared by runtime C# binding and the scene preview. No translated text lives here.
func set_visual_theme(theme_name: String, has_description: bool) -> void:
	if side_panel_start < 0.0: return
	_side_info.modulate = INFO_COLORS[theme_name]
	_side_info.visible = has_description
	var artwork_theme := "green" if theme_name == "final_green" else theme_name
	for number in THEME_ART:
		var image := get_node("Canvas/" + THEME_ART[number]) as TextureRect
		image.texture = load("res://BlackFlowSpire/Images/Map/Details/Themes/deco_color%d_%s.png" % [number, artwork_theme])
	_queue_text_layout()

func _queue_text_layout() -> void:
	if _text_layout_queued: return
	_text_layout_queued = true
	_layout_side_content.call_deferred()

func _layout_side_content() -> void:
	_text_layout_queued = false
	if not is_inside_tree() or not is_instance_valid(_side_title): return
	_side_title.size.y = maxf(float(_side_base.title_height), _side_title.get_combined_minimum_size().y)
	var title_bottom := _side_title.position.y + _side_title.size.y
	var band_bottom := _side_band.position.y + float(_side_base.band_height)
	var extra := maxf(0.0, title_bottom+10.0-band_bottom)
	_side_band.size.y = float(_side_base.band_height)+extra
	_side_info.position.y = float(_side_base.info_y)+extra
	$Canvas/DetailsScroll.position.y = 201.0 + extra
	$Canvas/DetailsScroll.size.y = maxf(1.0, 263.0 - extra)
