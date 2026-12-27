extends Node2D

# btn_confirm/ui_fx_confirm. Simulate in the button's coordinate space so the
# parent can scale and animate without leaving a trail in screen space.
const BIRDS = preload("res://BlackFlowSpire/Images/InitialBand/enter_btn_bird_sheet.png")
const LIGHT = preload("res://BlackFlowSpire/Images/InitialBand/init_fx_light_spot.png")
const PIXELS := 100.0
const BIRD_ORIGIN := Vector2(93.2, 95.1)
const BIRD_PREWARM := 5.0
const BIRD_RATE := 1.22
const BIRD_LIFE := 7.0
const BIRD_CYCLES := 5.97
const BIRD_SIZE := 0.32 * PIXELS
const SPOT_ORIGIN := Vector2(0, -28.1)
const SPOT_PREWARM := 1.0
const SPOT_RATE := 5.0
const NOISE_FREQUENCY := 1.16

# Normalized lifetime, upward speed. All tangents in VelocityModule.y are zero.
const VELOCITY := [
	Vector2(0, 0), Vector2(0.186943606, 0.109090909), Vector2(0.469137758, -0.148480058),
	Vector2(0.78822875, 0.148544967), Vector2(1, -0.072723389)
]

class Spot:
	var age: float
	var life: float
	var origin: Vector2
	var velocity: Vector3
	var start_size: float
	var opacity: float
	var rotation: float

var _birds: Array[float] = []
var _spots: Array[Spot] = []
var _elapsed := 0.0
var _rng := RandomNumberGenerator.new()
var _noise := FastNoiseLite.new()
var _size := Curve.new()

func _ready() -> void:
	_rng.randomize()
	_noise.noise_type = FastNoiseLite.TYPE_PERLIN
	_noise.fractal_type = FastNoiseLite.FRACTAL_NONE
	_noise.frequency = NOISE_FREQUENCY
	_size.add_point(Vector2(0, 0.654544652))
	_size.add_point(Vector2(0.189381137, 0.968663156))
	_size.add_point(Vector2(0.500509858, 0.9633196), -0.026367787, -0.026367787)
	_size.add_point(Vector2(1, 0.66666913))
	# Unity prewarms one emission cycle, not the full particle lifetime.
	_emit(0, 0, 0)

func _emit(bird_start: int, spot_start: int, now: float) -> void:
	var bird_time := now + BIRD_PREWARM
	var spot_time := now + SPOT_PREWARM
	for i in range(bird_start + 1, floori(bird_time * BIRD_RATE) + 1):
		_birds.append(bird_time - i / BIRD_RATE)
	for i in range(spot_start + 1, floori(spot_time * SPOT_RATE) + 1):
		var spot := Spot.new()
		spot.age = spot_time - i / SPOT_RATE
		spot.life = _rng.randf_range(2, 4)
		spot.origin = Vector2(_rng.randf_range(-0.76, 0.76), _rng.randf_range(-0.7, 0.7))
		spot.velocity = Vector3(0, _rng.randf_range(0.02, 0.1), _rng.randf_range(0, 0.05))
		spot.start_size = _rng.randf_range(0.08, 0.4)
		spot.opacity = _rng.randf_range(96.0 / 255.0, 1)
		spot.rotation = _rng.randf_range(0, PI)
		_spots.append(spot)

func _process(delta: float) -> void:
	if not is_visible_in_tree(): return
	for i in range(_birds.size() - 1, -1, -1):
		_birds[i] += delta
		if _birds[i] >= BIRD_LIFE: _birds.remove_at(i)
	for i in range(_spots.size() - 1, -1, -1):
		var spot := _spots[i]
		spot.age += delta
		if spot.age >= spot.life: _spots.remove_at(i)
	var previous := _elapsed
	_elapsed += delta
	_emit(floori((previous + BIRD_PREWARM) * BIRD_RATE), floori((previous + SPOT_PREWARM) * SPOT_RATE), _elapsed)
	queue_redraw()

static func _rise(t: float) -> float:
	# Integrate each cubic Hermite segment exactly to avoid frame-rate drift.
	var integral := 0.0
	for i in range(1, VELOCITY.size()):
		var a: Vector2 = VELOCITY[i - 1]
		var b: Vector2 = VELOCITY[i]
		var width := b.x - a.x
		var u := minf(1, (t - a.x) / width)
		integral += width * (a.y * u + (b.y - a.y) * u * u * u * (1 - 0.5 * u))
		if t <= b.x: break
	return integral * BIRD_LIFE

static func _alpha(t: float, start: int, end: int) -> float:
	var key := t * 65535.0
	return clampf(minf(key / start, (65535.0 - key) / (65535 - end)), 0, 1)

func _draw() -> void:
	for age in _birds:
		var t := age / BIRD_LIFE
		var center := BIRD_ORIGIN - Vector2(0.26 * age, _rise(t)) * PIXELS
		var frame := floori(t * BIRD_CYCLES * 0.9999 * 8) % 8
		var region := Rect2((frame % 4) * 32, floorf(frame / 4.0) * 32, 32, 32)
		var rect := Rect2(center - Vector2.ONE * BIRD_SIZE / 2, Vector2.ONE * BIRD_SIZE)
		draw_texture_rect_region(BIRDS, rect, region, Color(1, 1, 1, _alpha(t, 9830, 55777)))
	for spot in _spots:
		var t := spot.age / spot.life
		var p := Vector3(spot.origin.x, spot.origin.y, 0) + spot.velocity * spot.age
		# One octave, damped position noise. Sample independent channels in 3D.
		var z := p.z - 0.05 * _elapsed
		var jitter := Vector2(_noise.get_noise_3d(p.x, p.y, z), _noise.get_noise_3d(p.y, z, p.x + 31))
		var offset := Vector2(p.x, p.y) + jitter * (0.1 / NOISE_FREQUENCY)
		var center := SPOT_ORIGIN + offset * Vector2(PIXELS, -PIXELS)
		var size := Vector2.ONE * spot.start_size * PIXELS * _size.sample(t)
		draw_set_transform(center, -spot.rotation)
		draw_texture_rect(LIGHT, Rect2(-size / 2, size), false, Color(1, 1, 1, spot.opacity * _alpha(t, 21180, 33156)))
	draw_set_transform(Vector2.ZERO)
