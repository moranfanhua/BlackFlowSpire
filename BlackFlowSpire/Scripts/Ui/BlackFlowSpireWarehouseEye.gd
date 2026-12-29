extends Control

const ART := "res://BlackFlowSpire/Images/Ui/Warehouse/eye-%s.png"
const LAYERS := ["bg", "ball", "iris", "frame"]
const Curves = preload("res://BlackFlowSpire/Scripts/Map/BlackFlowSpireMarkerAnimation.gd")
var _phase := 0.0
var _overloaded := false
var _recovery: Tween
var _old_layers: Array[TextureRect] = []
@onready var _layers: Array[TextureRect] = [$Background, $Ball, $Iris, $Frame]

func _ready() -> void:
	$Background.material = $Roots.material.duplicate()
	$Background.material.set_shader_parameter("background", true)

func bind_box(icon: String, overloaded: bool) -> void:
	if _overloaded != overloaded:
		_finish_recovery()
		if _overloaded: _play_recovery()
		_overloaded = overloaded
		$Ball.position.x = 20.2 if overloaded else 19.7
		$Ball.size.x = 294 if overloaded else 293
		$Iris.position = Vector2(4.5, 86.6) if overloaded else Vector2(-1.9, 80.4)
		for index in _layers.size():
			_layers[index].texture = load(ART % (LAYERS[index] + ("-overflow" if overloaded else "")))
	var has_item := not icon.is_empty()
	$Item.visible = has_item
	if has_item:
		$Item.texture = load("res://BlackFlowSpire/Images/Parts/%s.png" % icon)
		if not $AnimationPlayer.is_playing(): $AnimationPlayer.play("item_float")
	else:
		$AnimationPlayer.stop()

func _play_recovery() -> void:
	var clips: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/Presentation/warehouse.json"))
	var clip: Dictionary = clips.warehouse_eye_overtonormal
	for layer in _layers + [$Roots, $Background, $Roots]:
		var previous := layer.duplicate() as TextureRect
		add_child(previous)
		move_child(previous, layer.get_index() + 1)
		_old_layers.append(previous)
	_old_layers[6].material = $Roots.material.duplicate()
	_old_layers[6].material.set_shader_parameter("recovery", true)
	_old_layers[5].texture = load(ART % "bg")
	$RecoveryFlash.modulate = Color.WHITE
	$RecoveryFlash.show()
	_sample_recovery(0.0, clip)
	_recovery = create_tween()
	_recovery.tween_method(_sample_recovery.bind(clip), 0.0, clip.last_key_time, clip.last_key_time)
	_recovery.tween_callback(_clear_previous_layers)

func _sample_recovery(time: float, clip: Dictionary) -> void:
	var overflow := 1.0
	var roots := 1.0
	for track: Dictionary in clip.tracks:
		var value := float(Curves.sample(track, time))
		match track.path:
			"part_overflow/group_eyes":
				for index in range(1, _layers.size()):
					_old_layers[index].self_modulate.a = value
			"part_overflow/group_bg": overflow = value
			"part_normal/group_eyes":
				for index in range(1, _layers.size()):
					_layers[index].self_modulate.a = value
			"part_normal/group_bg/dot": $Specks.self_modulate.a = value
			"part_overflow/group_bg/root": roots = value
			"part_normal/group_bg_change":
				_old_layers[5].visible = value > 0.5
				_old_layers[6].visible = value > 0.5
			"part_normal/group_bg_change/bg": _color_track(_old_layers[5], track.attribute, value)
			"part_normal/group_bg_change/root": _color_track(_old_layers[6], track.attribute, value)
			"eye_change/eye_change_02": _color_track($RecoveryFlash/Second, track.attribute, value)
			"eye_change":
				if track.attribute == "m_IsActive": $RecoveryFlash.visible = value > 0.5
				else: _color_track($RecoveryFlash, track.attribute, value)
	_old_layers[0].self_modulate.a = overflow
	_old_layers[4].self_modulate.a = overflow * roots

func _color_track(layer: TextureRect, attribute: String, value: float) -> void:
	if attribute.ends_with(".a"): layer.self_modulate.a = value
	else: layer.self_modulate["rgb".find(attribute.right(1))] = value

func _clear_previous_layers() -> void:
	for layer in _old_layers:
		layer.hide()
		layer.queue_free()
	_old_layers.clear()
	$RecoveryFlash.hide()

func _finish_recovery() -> void:
	if _recovery: _recovery.kill()
	_clear_previous_layers()
	for layer in _layers + [$Roots, $Background, $Roots]:
		layer.self_modulate.a = 1.0
	$Specks.self_modulate.a = 1.0

func _process(delta: float) -> void:
	if not is_visible_in_tree(): return
	_phase = fmod(_phase + delta, TAU)
	$Iris.modulate.a = 0.85 + 0.15 * sin(_phase)
	$Specks.modulate.a = 0.25 + 0.12 * sin(_phase * 0.7)
	$SpecksNear.modulate.a = 0.32 + 0.1 * cos(_phase * 0.65)
	$DownGlow.modulate.a = 0.35 + 0.1 * sin(_phase * 0.55)
