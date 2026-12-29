extends Control

const DESIGN_SIZE := Vector2(1422.222222, 800.0)
const Curves = preload("res://BlackFlowSpire/Scripts/Map/BlackFlowSpireMarkerAnimation.gd")

func _ready() -> void:
	resized.connect(_layout)
	_layout()

func _layout() -> void:
	var factor := minf(size.x / DESIGN_SIZE.x, size.y / DESIGN_SIZE.y)
	if factor <= 0.0:
		return
	$Canvas.scale = Vector2.ONE * factor
	$Canvas.size = size / factor

func play_mission(icon: Texture2D, message: String) -> void:
	# zone_mission_tip shares the reveal clip but has no weather dissolve layers.
	$Canvas/Banner/IconBg.hide()
	var image: TextureRect = $Canvas/Banner/MainIcon
	image.material = null
	image.self_modulate = Color.BLACK
	image.size = Vector2(120, 120)
	image.position = Vector2(53.4, -10)
	$Canvas/Banner/TextInfo.position.x = 178.66
	play_notice(icon, null, message)

func play_notice(main_texture: Texture2D, sub_texture: Texture2D, message: String) -> void:
	var banner: Control = $Canvas/Banner
	$Canvas/Banner/MainIcon.texture = main_texture
	$Canvas/Banner/MainIcon.visible = main_texture != null
	$Canvas/Banner/SubIcon.texture = sub_texture
	$Canvas/Banner/SubIcon.visible = sub_texture != null
	$Canvas/Banner/TextInfo.text = message
	if not is_inside_tree():
		return
	var clips: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/Presentation/map.json"))
	var clip: Dictionary = clips.rlg06_common_tips_show
	var off := $Canvas/Banner/ImgBkg.duplicate() as TextureRect
	banner.add_child(off)
	banner.move_child(off, 1)
	var targets := {
		"": banner, "img_bkg": $Canvas/Banner/ImgBkg, "img_bkg_off": off,
		"line": $Canvas/Banner/Line, "img_icon": $Canvas/Banner/MainIcon,
		"sub_weather_icon": $Canvas/Banner/SubIcon, "text_info": $Canvas/Banner/TextInfo,
	}
	if $Canvas/Banner/IconBg.visible:
		targets["img_icon_bg_dissolve_bad"] = $Canvas/Banner/IconBg
		targets["img_icon_bg_dissolve_bad/add"] = $Canvas/Banner/IconBg/Add
	var bindings: Array = []
	for track: Dictionary in clip.tracks:
		if not targets.has(track.path): continue
		var target: Control = targets[track.path]
		bindings.append([target, track, target.position])
	var sample := func(time: float) -> void:
		for binding in bindings:
			var target: Control = binding[0]
			var track: Dictionary = binding[1]
			var amount := float(Curves.sample(track, time))
			match track.attribute:
				"m_Alpha": target.modulate.a = clampf(amount, 0.0, 1.0)
				"m_Color.a": target.self_modulate.a = clampf(amount, 0.0, 1.0)
				"m_Color.r", "m_Color.g", "m_Color.b": Curves.apply_rgb(target, track.attribute, amount)
				"m_AnchoredPosition.x":
					var reference := float(track.keys[0].value) if track.path.is_empty() else float(track.keys[-1].value)
					target.position.x = binding[2].x + amount - reference
				"m_IsActive": target.visible = amount > 0.5
	var tween := create_tween()
	tween.tween_method(sample, 0.0, clip.last_key_time, clip.last_key_time)
	tween.tween_callback(queue_free)
	sample.call(0.0)
