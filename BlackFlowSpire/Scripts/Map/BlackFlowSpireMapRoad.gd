extends ColorRect

const Curves = preload("res://BlackFlowSpire/Scripts/Map/BlackFlowSpireMarkerAnimation.gd")
static var _route_clip: Dictionary
var _grow_tween: Tween
var _route_tween: Tween
var _selected := false
var _weather_kind := 0
var _forward := true
var _delay := 0.0
var _active_branch: Node = null
var _layers: Dictionary

@onready var _route: Control = $Route
@onready var _bad: Control = $BadWeather
@onready var _vertical: Control = $GoodWeatherVertical
@onready var _horizontal: Control = $GoodWeatherHorizon

func _ready() -> void:
	material = material.duplicate()
	# Mirror the prefab hierarchy so child strips inherit the parent length.
	_layers = {
		_route: {"normal": _route},
		_bad: {
			"bad_weather": $BadWeather/Bg,
			"bad_weather/add": $BadWeather/Bg/Add,
			"bad_weather/arrow": $BadWeather/Bg/Arrow,
			"bad_weather/arrow/add": $BadWeather/Bg/Arrow/ArrowAdd,
		},
		_vertical: {
			"good_weather_vertical": $GoodWeatherVertical/Bg,
			"good_weather_vertical/add": $GoodWeatherVertical/Bg/Add,
		},
		_horizontal: {
			"good_weather_horizon": $GoodWeatherHorizon/Main,
			"good_weather_horizon/bg": $GoodWeatherHorizon/Main/Bg,
			"good_weather_horizon/add": $GoodWeatherHorizon/Main/Add,
		},
	}
	for branch in _layers.values():
		for child: TextureRect in branch.values():
			child.material = child.material.duplicate()
	material.set_shader_parameter("grow_b", 1.0)
	_grow_tween = create_tween()
	_grow_tween.tween_method(_grow, 0.0, 0.5, 0.5)

# The base road draws below nodes. Its highlighted branches share a separate
# world-space layer above the nodes, below both cursors and the detail panel.
func attach_path(layer: Control) -> void:
	var overlay := Control.new()
	overlay.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(overlay)
	overlay.size = size
	overlay.pivot_offset = pivot_offset
	overlay.position = position
	overlay.rotation = rotation
	for branch in [_route, _bad, _vertical, _horizontal]:
		branch.reparent(overlay, false)

func _branch_for(weather_kind: int) -> Control:
	if weather_kind == 2:
		return _bad
	if weather_kind == 1:
		return _horizontal if absf(sin(rotation)) > absf(cos(rotation)) else _vertical
	return _route

func configure(is_passable: bool, shape_index: int, phase: float) -> void:
	set_passable(is_passable)
	material.set_shader_parameter("flow_phase", phase)
	material.set_shader_parameter("shape_texture", load("res://BlackFlowSpire/Images/Map/Roads/lava_line_%d.png" % shape_index))

func set_passable(is_passable: bool) -> void:
	material.set_shader_parameter("passable", is_passable)

# Original blue control-channel keys and Hermite slopes from grid_zone_line_grow_anim.
func _grow(time: float) -> void:
	var a := Vector3(0.0, 1.0, 0.0)
	var b := Vector3(0.16666667, 0.87577337, -0.99381304)
	var c := Vector3(0.5, 0.43921569, 0.0)
	if time > b.x: a = b; b = c
	var duration := b.x - a.x
	var f := clampf((time - a.x) / duration, 0.0, 1.0)
	var value := (2 * f * f * f - 3 * f * f + 1) * a.y + (f * f * f - 2 * f * f + f) * duration * a.z + (-2 * f * f * f + 3 * f * f) * b.y + (f * f * f - f * f) * duration * b.z
	material.set_shader_parameter("grow_b", value)

func _reset_branch(branch: Control) -> void:
	if branch == _route:
		branch.material.set_shader_parameter("opacity", 0.0)
		branch.material.set_shader_parameter("threshold", 1.0)
		return
	branch.visible = false
	for child: TextureRect in _layers[branch].values():
		if child is CanvasItem and child.material is ShaderMaterial:
			child.material.set_shader_parameter("opacity", 0.0)
			child.material.set_shader_parameter("threshold_one", 1.0)

func set_selected(selected: bool, weather_kind: int = 0, forward: bool = true, delay: float = 0.0) -> void:
	if selected == _selected and (not selected or (weather_kind == _weather_kind and forward == _forward and is_equal_approx(delay, _delay))):
		return
	_selected = selected
	_weather_kind = weather_kind
	_forward = forward
	_delay = delay
	if _route_tween:
		_route_tween.kill()

	var target := _branch_for(weather_kind) if selected else (_active_branch as Control)
	if target == null:
		target = _route

	if selected:
		for other in [_route, _bad, _vertical, _horizontal]:
			if other != target:
				_reset_branch(other)
		_active_branch = target
		# Use the full road height even while the normal strip is growing.
		target.pivot_offset = size / 2.0
		target.scale.y = 1.0 if forward else -1.0
		target.visible = delay <= 0.0
		_play_route_entry(target)
		return

	_route_tween = create_tween().set_parallel(true)
	if target == _route:
		_route.material.set_shader_parameter("weather_tint", Color(1.0, 1.0, 1.0, 1.0))
		_route_tween.tween_property(_route.material, "shader_parameter/opacity", 0.0, 0.2)
		_route_tween.tween_property(_route.material, "shader_parameter/threshold", 1.0, 0.2).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	else:
		for child: TextureRect in _layers[target].values():
			if not (child is CanvasItem and child.material is ShaderMaterial):
				continue
			var mat := child.material as ShaderMaterial
			_route_tween.tween_property(mat, "shader_parameter/opacity", 0.0, 0.2)
			_route_tween.tween_property(mat, "shader_parameter/threshold_one", 1.0, 0.2).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
		_route_tween.chain().tween_callback(func():
			if not _selected:
				target.visible = false
				_active_branch = null
		)

func _play_route_entry(target: Control, freeze := false) -> void:
	if _route_clip.is_empty():
		var clips: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/Presentation/map.json"))
		_route_clip = clips.grid_zone_path_finding_grow_anim
	var paths: Dictionary = _layers[target]
	for layer: Control in paths.values():
		layer.material.set_shader_parameter("opacity", 1.0)
		if layer != _route: layer.material.set_shader_parameter("threshold_one", 0.348)
	var sample := func(time: float) -> void:
		for track: Dictionary in _route_clip.tracks:
			if not paths.has(track.path): continue
			var layer: Control = paths[track.path]
			var value := float(Curves.sample(track, time))
			match track.attribute:
				"m_Color.a": layer.material.set_shader_parameter("opacity", value)
				"m_Color.g":
					layer.material.set_shader_parameter("threshold" if layer == _route else "threshold_one", value)
				"m_Color.b": layer.material.set_shader_parameter("threshold_two", value)
				"m_SizeDelta.y":
					# Local +Y follows the path from its start. Unity's bottom
					# pivot fixes this edge and animates the opposite end.
					layer.offset_bottom = layer.offset_top + value
	if freeze:
		sample.call(_route_clip.last_key_time)
		return
	_route_tween = create_tween()
	if _delay > 0.0:
		_route_tween.tween_interval(_delay)
		_route_tween.tween_callback(target.show)
	_route_tween.tween_method(sample, 0.0, _route_clip.last_key_time, _route_clip.last_key_time)
	sample.call(0.0)

func freeze_preview(time: float, selected: bool, weather_kind: int = 0) -> void:
	if _grow_tween: _grow_tween.kill()
	if _route_tween: _route_tween.kill()
	material.set_shader_parameter("animate", false)
	material.set_shader_parameter("preview_time", time)
	material.set_shader_parameter("grow_b", 0.43921569)
	for other in [_route, _bad, _vertical, _horizontal]:
		_reset_branch(other)
	var target := _branch_for(weather_kind)
	if selected: _play_route_entry(target, true)
	if target == _route:
		_route.visible = true
		_route.material.set_shader_parameter("opacity", 1.0 if selected else 0.0)
		_route.material.set_shader_parameter("threshold", 0.348 if selected else 1.0)
	else:
		target.visible = selected
		for child: TextureRect in _layers[target].values():
			if child is CanvasItem and child.material is ShaderMaterial:
				var mat := child.material as ShaderMaterial
				mat.set_shader_parameter("animate", false)
				mat.set_shader_parameter("preview_time", time)
				mat.set_shader_parameter("opacity", 1.0 if selected else 0.0)
				mat.set_shader_parameter("threshold_one", 0.348 if selected else 1.0)
				if target == _vertical and child.name == "Bg":
					mat.set_shader_parameter("threshold_two", 0.621)
