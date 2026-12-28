extends Control

const SMOKE = preload("res://BlackFlowSpire/Images/Map/Hunt/img_uifx_smoke_03.png")
const BEHIND = preload("res://BlackFlowSpire/Images/Map/Hunt/particle_behind.png")
const GLOW = preload("res://BlackFlowSpire/Images/Map/Hunt/particle_glow1.png")
const RAINBOW = preload("res://BlackFlowSpire/Images/Map/Hunt/t_rainbow.png")
const SHINY = preload("res://BlackFlowSpire/Images/Events/Exit/uifx_particle_point_1__-3530555679136046623.png")

const DUST = preload("res://BlackFlowSpire/Images/Map/Hunt/paeri_dust.png")
const LARGE_GLOW = preload("res://BlackFlowSpire/Images/Map/Passage/particle_glow_1__04aae6857a72.png")
@export var portal := false

# Common and portal step-zero dialogs. Time in seconds, distances in local units.
const EMITTERS := {
	"smoke1": {
		"texture": SMOKE, "seed": -36102436, "limit": 13, "rate": Vector2(10, 10),
		"life": Vector2(3, 5), "size": Vector2(2, 4.5), "speed": Vector2(0.4, 0.15),
		"from": Color(0.169811, 0, 0, 0.384314), "to": Color(0.222641, 0, 0, 0.329412),
		"alpha": [[0.0, 0.0], [0.5, 1.0], [1.0, 0.0]],
		"growth": [[0.0, 0.7414], [0.426, 0.9286], [1.0, 1.0]],
	},
	"smoke2": {
		"texture": SMOKE, "seed": 1010388531, "limit": 13, "rate": Vector2(10, 10),
		"life": Vector2(3, 5), "size": Vector2(2, 4.5), "speed": Vector2(0.4, 0.15),
		"from": Color(0.169811, 0, 0, 0.384314), "to": Color(0.222641, 0, 0, 0.329412),
		"alpha": [[0.0, 0.0], [0.5, 1.0], [1.0, 0.0]],
		"growth": [[0.0, 0.7414], [0.426, 0.9286], [1.0, 1.0]],
	},
	"smoke_down": {
		"texture": SMOKE, "seed": 1010388531, "limit": 16, "rate": Vector2(10, 10),
		"life": Vector2(3, 5), "size": Vector2(3.5, 6), "speed": Vector2(0.4, 0.15),
		"from": Color(0.169811, 0, 0, 0.294118), "to": Color(0.222641, 0, 0, 0.243137),
		"alpha": [[0.0, 0.0], [0.5, 1.0], [1.0, 0.0]],
		"growth": [[0.0, 0.7414], [0.426, 0.9286], [1.0, 1.0]],
	},
	"behind1": {
		"texture": BEHIND, "seed": -1505882758, "limit": 6, "interval": 1, "count": Vector2(0.5, 2),
		"life": Vector2(13, 18), "size": Vector2(0.5, 1.2), "speed": Vector2(0, 0),
		"from": Color(1, 0.352941, 0.352941, 0.427451), "to": Color(1, 0.352941, 0.352941, 0.427451),
		"alpha": [[0.0, 0.0], [0.1215, 1.0], [0.2816, 0.4627], [0.4338, 0.8863], [0.5919, 0.3333], [0.7441, 1.0], [0.8725, 0.0]],
		"growth": [[0.0, 0.0], [0.1274, 1.0], [0.2607, 0.5665], [0.3721, 0.9173], [0.4559, 0.3899], [0.5727, 0.743], [0.6427, 0.2972], [0.7511, 0.6146], [0.8116, 0.1279], [0.9135, 0.4453], [1.0, 0.0]],
	},
	"behind2": {
		"texture": BEHIND, "seed": -1505882758, "limit": 15, "interval": 1, "count": Vector2(0.5, 2),
		"life": Vector2(13, 18), "size": Vector2(0.5, 1.2), "speed": Vector2(0, 0),
		"from": Color(1, 0.352941, 0.352941, 0.427451), "to": Color(1, 0.352941, 0.352941, 0.427451),
		"alpha": [[0.0, 0.0], [0.1215, 1.0], [0.2816, 0.4627], [0.4338, 0.8863], [0.5919, 0.3333], [0.7441, 1.0], [0.8725, 0.0]],
		"growth": [[0.0, 0.0], [0.1274, 1.0], [0.2607, 0.5665], [0.3721, 0.9173], [0.4559, 0.3899], [0.5727, 0.743], [0.6427, 0.2972], [0.7511, 0.6146], [0.8116, 0.1279], [0.9135, 0.4453], [1.0, 0.0]],
	},
	"shiny1": {
		"texture": SHINY, "seed": -1628477224, "limit": 10, "rate": Vector2(10, 10),
		"life": Vector2(1.2, 1.8), "size": Vector2(0.04, 0.08), "speed": Vector2(0, 0),
		"from": Color(1, 0.35283, 0.35283, 0.407843), "to": Color(1, 0.660567, 0.215686, 0.666667),
		"alpha": [[0.0, 0.0], [0.5, 1.0], [1.0, 0.0]],
	},
	"shiny2": {
		"texture": SHINY, "seed": 258903792, "limit": 10, "rate": Vector2(10, 10),
		"life": Vector2(1.2, 1.8), "size": Vector2(0.04, 0.08), "speed": Vector2(0, 0),
		"from": Color(1, 0.35283, 0.35283, 0.407843), "to": Color(1, 0.660567, 0.215686, 0.666667),
		"alpha": [[0.0, 0.0], [0.5, 1.0], [1.0, 0.0]],
	},
	"particle_burst": {
		"texture": SMOKE, "seed": 988255698, "limit": 15, "interval": 0.01, "count": Vector2(15, 15),
		"life": Vector2(0.8, 1.5), "size": Vector2(3, 7), "speed": Vector2(10, 10),
		"alpha": [[0.0, 0.0], [0.1294, 1.0], [1.0, 0.0]],
		"growth": [[0.0, 0.7414], [0.426, 0.9286], [1.0, 1.0]],
	},
	"big1": {
		"texture": GLOW, "seed": -1505882758, "limit": 5, "interval": 4, "count": Vector2(1, 1),
		"life": Vector2(17, 22), "size": Vector2(0.8, 1.2), "speed": Vector2(0, 0),
		"from": Color(1, 0, 0, 0.262745), "to": Color(1, 0.305882, 0.305882, 0.254902),
		"alpha": [[0.0, 0.0], [0.169, 1.0], [0.3607, 0.4627], [0.5998, 0.8863], [0.8271, 0.0]],
		"growth": [[0.0, 0.18], [0.0553, 0.9268], [0.1162, 0.6697], [0.1869, 0.9669], [0.2748, 0.5286], [0.3361, 0.8262], [0.4256, 0.6324], [0.5072, 1.0], [0.6157, 0.4989], [0.7241, 1.0], [0.8209, 0.6609], [0.9177, 0.933], [1.0, 0.0]],
	},
	"small1": {
		"texture": GLOW, "seed": 719313760, "limit": 15, "interval": 2, "count": Vector2(1, 1),
		"life": Vector2(17, 22), "size": Vector2(0.3, 0.6), "speed": Vector2(0, 0),
		"from": Color(1, 0, 0, 0.262745), "to": Color(1, 0.305882, 0.305882, 0.254902),
		"alpha": [[0.0, 0.0], [0.169, 1.0], [0.3607, 0.4627], [0.5998, 0.8863], [0.8271, 0.0]],
		"growth": [[0.0, 0.0], [0.0693, 1.0], [0.1377, 0.5865], [0.1892, 0.8707], [0.2153, 0.4199], [0.2945, 0.8097], [0.3325, 0.3372], [0.4023, 0.7412], [0.4523, 0.2612], [0.5004, 0.642], [0.5493, 0.2276], [0.6159, 0.509], [0.6753, 0.1297], [0.7572, 0.4177], [0.8321, 0.0886], [0.9139, 0.2837], [1.0, 0.0]],
	},
	"up1": {
		"texture": RAINBOW, "seed": -1219822398, "limit": 4, "rate": Vector2(4, 7),
		"life": Vector2(2, 4), "size": Vector2(0.15, 0.25), "speed": Vector2(0.05, 0.15),
		"from": Color(1, 0.188235, 0.188235, 0.278431), "to": Color(1, 0, 0, 0.203922),
		"alpha": [[0.0, 0.0], [0.5, 1.0], [1.0, 0.0]],
	},
	"up2": {
		"texture": GLOW, "seed": 2084688372, "limit": 10, "rate": Vector2(4, 7),
		"life": Vector2(3, 6), "size": Vector2(0.25, 0.4), "speed": Vector2(0.05, 0.15),
		"from": Color(1, 0.466038, 0.466038, 0.623529), "to": Color(1, 0.722641, 0.722641, 0.741176),
		"alpha": [[0.0, 0.0], [0.2322, 1.0], [0.4773, 0.3333], [0.7243, 1.0], [1.0, 0.0]],
		"growth": [[0.0, 0.0], [0.2217, 1.0], [0.4487, 0.3896], [0.7005, 0.7469], [1.0, 0.0]],
	},
	"dust_1": {
		"texture": DUST, "seed": -1126738308, "limit": 20, "rate": Vector2(15, 10),
		"life": Vector2(1.2, 2), "size": Vector2(1.2, 0.7), "speed": Vector2(0.3, 0.6),
		"alpha": [[0.0, 0.0], [0.2, 1.0], [0.6, 1.0], [1.0, 0.0]],
	},
	"dust_2": {
		"texture": DUST, "seed": 844162807, "limit": 20, "rate": Vector2(15, 10),
		"life": Vector2(1.2, 2), "size": Vector2(1.2, 0.7), "speed": Vector2(0.3, 0.6),
		"alpha": [[0.0, 0.0], [0.2, 1.0], [0.6, 1.0], [1.0, 0.0]],
	},
	"right1": {
		"texture": LARGE_GLOW, "seed": -292892132, "limit": 2, "rate": Vector2(4, 7),
		"life": Vector2(4, 6), "size": Vector2(0.3, 0.6), "speed": Vector2(0.1, 0.2),
		"alpha": [[0.0, 0.0], [0.1215, 1.0], [0.2816, 0.4627], [0.4338, 0.8863], [0.5919, 0.3333], [0.7441, 1.0], [1.0, 0.0]],
		"growth": [[0.0, 0.1515], [0.2217, 1.0], [0.7005, 0.8635], [1.0, 0.3961]],
	},
	"left1": {
		"texture": LARGE_GLOW, "seed": -142010287, "limit": 2, "rate": Vector2(4, 7),
		"life": Vector2(4, 6), "size": Vector2(0.3, 0.6), "speed": Vector2(0.1, 0.2),
		"alpha": [[0.0, 0.0], [0.1215, 1.0], [0.2816, 0.4627], [0.4338, 0.8863], [0.5919, 0.3333], [0.7441, 1.0], [1.0, 0.0]],
		"growth": [[0.0, 0.1515], [0.2217, 1.0], [0.7005, 0.8635], [1.0, 0.3961]],
	},
	"right2": {
		"texture": GLOW, "seed": 481877073, "limit": 3, "rate": Vector2(4, 7),
		"life": Vector2(4, 6), "size": Vector2(0.2, 0.3), "speed": Vector2(0.1, 0.2),
		"alpha": [[0.0, 0.0], [0.1215, 1.0], [0.2816, 0.4627], [0.4338, 0.8863], [0.5919, 0.3333], [0.7441, 1.0], [1.0, 0.0]],
		"growth": [[0.0, 0.1515], [0.2217, 1.0], [0.7005, 0.8635], [1.0, 0.3961]],
	},
	"left2": {
		"texture": GLOW, "seed": -333521568, "limit": 3, "rate": Vector2(4, 7),
		"life": Vector2(4, 6), "size": Vector2(0.2, 0.3), "speed": Vector2(0.1, 0.2),
		"alpha": [[0.0, 0.0], [0.1215, 1.0], [0.2816, 0.4627], [0.4338, 0.8863], [0.5919, 0.3333], [0.7441, 1.0], [1.0, 0.0]],
		"growth": [[0.0, 0.1515], [0.2217, 1.0], [0.7005, 0.8635], [1.0, 0.3961]],
	},
}

const PORTAL_COLORS := {
	"dust_1": [Color(1, 0.878721, 0, 1), Color(1, 0.621236, 0, 1)],
	"dust_2": [Color(1, 0.878721, 0, 1), Color(1, 0.621236, 0, 1)],
	"right1": [Color(1, 1, 1, 0.623529), Color(1, 1, 1, 1)],
	"left1": [Color(1, 1, 1, 0.623529), Color(1, 1, 1, 1)],
	"right2": [Color(1, 1, 1, 0.623529), Color(1, 1, 1, 1)],
	"left2": [Color(1, 1, 1, 0.623529), Color(1, 1, 1, 1)],
	"behind1": [Color(1, 0.710314, 0.35283, 0.427451), Color(1, 0.710314, 0.35283, 0.427451)],
	"behind2": [Color(1, 0.710314, 0.35283, 0.427451), Color(1, 0.710314, 0.35283, 0.427451)],
	"shiny1": [Color(1, 0.905649, 0.533962, 0.407843), Color(1, 0.660567, 0.215686, 0.666667)],
	"shiny2": [Color(1, 0.905649, 0.533962, 0.407843), Color(1, 0.660567, 0.215686, 0.666667)],
	"big1": [Color(1, 0.599743, 0, 0.262745), Color(1, 0.796045, 0.307547, 0.254902)],
	"small1": [Color(1, 0.599743, 0, 0.262745), Color(1, 0.796045, 0.307547, 0.254902)],
	"up1": [Color(1, 0.637159, 0.186792, 0.278431), Color(1, 0.824138, 0, 0.203922)],
	"up2": [Color(1, 1, 1, 0.623529), Color(1, 1, 1, 1)],
}

class Particle:
	var life: float
	var age := 0.0
	var origin: Vector2
	var velocity: Vector2
	var tint: Color
	var diameter: float
	var angle := 0.0
	var spin := 0.0
	var frame: int
	var variation: float

var _particles: Array[Particle] = []
var _rng := RandomNumberGenerator.new()
var _clock := 0.0
var _next := 0.0
var _growth := Curve.new()
var _noise := FastNoiseLite.new()
@onready var _spec: Dictionary = EMITTERS[String(name)]
@onready var _texture: Texture2D = _spec.texture

func _ready() -> void:
	_rng.seed = _spec.seed
	_noise.seed = _spec.seed
	_noise.noise_type = FastNoiseLite.TYPE_PERLIN
	_noise.fractal_type = FastNoiseLite.FRACTAL_NONE
	_noise.frequency = {"up1": 2.0, "up2": 3.0, "small1": 0.3}.get(String(name), 0.5)
	if _texture != BEHIND and not name.begins_with("smoke"):
		var additive := CanvasItemMaterial.new()
		additive.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
		material = additive
	if _texture == DUST: _noise.frequency = 0.2
	if name.begins_with("left") or name.begins_with("right"): _noise.frequency = 0.8
	for key in _spec.get("growth", []):
		_growth.add_point(Vector2(key[0], key[1]))
	if name == "particle_burst":
		set_process(false)
		visibility_changed.connect(_restart_burst)
		if visible: _restart_burst()
		return
	if _spec.has("rate"): _next = 1.0 / _range(_spec.rate)
	if _texture != SHINY and _texture != DUST: _advance(10.0)

func _restart_burst() -> void:
	_particles.clear()
	if visible: _emit()
	set_process(visible)
	queue_redraw()

func _range(bounds: Vector2) -> float:
	return lerpf(bounds.x, bounds.y, _rng.randf())

func _emit() -> void:
	var count := roundi(_range(_spec.count)) if _spec.has("count") else 1
	for i in mini(count, _spec.limit - _particles.size()):
		var p := Particle.new()
		p.life = _range(_spec.life)
		p.diameter = _range(_spec.size)
		p.variation = _rng.randf()
		p.frame = _rng.randi_range(0, 3)
		var direction := Vector2.from_angle(_rng.randf() * TAU)
		var speed := _range(_spec.speed)
		if _texture == SMOKE or _texture == RAINBOW:
			p.angle = _rng.randf_range(-PI, PI)
			p.spin = deg_to_rad(_rng.randf_range(-1, 1) * (15 if _texture == SMOKE else 20))
		if name == "particle_burst":
			p.origin = direction * Vector2(1.04, 0.7) * 2.67
			p.velocity = direction * speed
			var red := Color(0.2453, 0, 0, 0.314) if portal else Color(0.3585, 0, 0, 0.314)
			var gold := Color(0.08694, 0.17736, 0, 0.502) if portal else Color(0.3057, 0.0712, 0, 0.502)
			var end_color := Color(0.366, 0.197, 0, 0.502) if portal else Color(0.2453, 0, 0, 0.502)
			p.tint = red.lerp(gold, p.variation / 0.4595) if p.variation < 0.4595 else gold.lerp(end_color, (p.variation - 0.4595) / 0.5405)
		else:
			if portal:
				var colors: Array = PORTAL_COLORS[String(name)]
				p.tint = colors[0].lerp(colors[1], _rng.randf())
			else:
				p.tint = _spec.from.lerp(_spec.to, _rng.randf())
			match String(name):
				"dust_1", "dust_2":
					p.origin.y = direction.y * sqrt(_rng.randf()) * 0.5
					p.velocity = Vector2(speed, 0).rotated(direction.y * deg_to_rad(7.98))
				"left1", "left2", "right1", "right2":
					p.origin.y = direction.y * sqrt(_rng.randf()) * 0.18
					p.velocity.x = -speed if name.begins_with("left") else speed
				"smoke1", "smoke2":
					p.origin.y = direction.y * sqrt(_rng.randf()) * 1.17
					p.velocity = Vector2(-speed if name == "smoke1" else speed, 0).rotated(direction.y * deg_to_rad(9))
				"smoke_down", "up1", "up2":
					var radius := 8.0 if name == "smoke_down" else 1.72
					p.origin.x = direction.y * radius * sqrt(_rng.randf_range(0 if name == "smoke_down" else 0.62 * 0.62, 1))
					p.velocity.y = -speed
				"shiny1", "shiny2":
					p.origin = Vector2(_rng.randf_range(-0.965, 0.965), _rng.randf_range(-0.835, 0.835))
				_:
					p.origin = direction * (0.7 if _texture == BEHIND else 0.3)
		_particles.append(p)

func _process(delta: float) -> void:
	_advance(delta * (0.7 if _texture == BEHIND else 1.0))
	queue_redraw()
	if name == "particle_burst" and _particles.is_empty(): set_process(false)

func _advance(delta: float) -> void:
	var end := _clock + delta
	while name != "particle_burst" and _next <= end:
		_age(_next - _clock)
		_clock = _next
		_emit()
		if _spec.has("rate"):
			_next += 1.0 / _range(_spec.rate)
		else:
			# Repeating bursts restart on the ten-second cycle boundary.
			_next = minf(_next + _spec.interval, (floorf(_clock / 10) + 1) * 10)
	_age(end - _clock)
	_clock = end

func _age(delta: float) -> void:
	for i in range(_particles.size() - 1, -1, -1):
		var p := _particles[i]
		p.age += delta
		if p.age >= p.life: _particles.remove_at(i)

# VelocityModule keys (time, value, tangent). Integrate Hermite segments so
# prewarming and live playback travel the same distance at any frame rate.
const BACK_X := [[0, 0.938, 0], [1, 0.281, -1.392]]
const BACK_Y_MIN := [[0, 0.56, 0], [0.5, 0.157, -1.26], [1, -0.744, -1.816]]
const BACK_Y_MAX := [[0, 0.119, -0.14], [0.483, -0.18, -1.098], [1, -1, -1.86]]
const BACK_Y := [[0, -0.254, -0.14], [1, -1, -1.307]]
const FRONT_X := [[0, -0.8, 0.055], [1, -0.425, 0.955]]
const FRONT_Y := [[0, -0.612, 0.477], [0.326, -0.286, 1.616], [0.687, 0.468, 1.175], [1, 0.6, 0]]

func _integral(keys: Array, t: float) -> float:
	var distance := 0.0
	for i in range(1, keys.size()):
		var a: Array = keys[i-1]
		var b: Array = keys[i]
		var span: float = b[0] - a[0]
		var u := minf(1, (t - a[0]) / span)
		var u2 := u*u
		var u3 := u2*u
		var u4 := u3*u
		var blend := u3 - 0.5*u4
		distance += span * (a[1]*(u-blend) + b[1]*blend + span * (
			a[2]*(0.5*u2 - 2*u3/3 + 0.25*u4) + b[2]*(0.25*u4 - u3/3)))
		if t <= b[0]: break
	return distance

func _position(p: Particle, t: float) -> Vector2:
	var pos := p.origin + p.velocity * p.age
	match String(name):
		"particle_burst":
			# Limit velocity to 1 with 25% damping per reference frame.
			return p.origin + p.velocity.normalized() * (p.age + 0.6 * (1 - pow(0.75, 60 * p.age)))
		"behind1":
			var x := lerpf(_integral(BACK_X, t), t, p.variation)
			var y := lerpf(_integral(BACK_Y_MIN, t), _integral(BACK_Y_MAX, t), p.variation)
			pos += Vector2(0.4*x, -0.5*y) * p.life
		"behind2":
			pos += Vector2(0.4*t, -0.5*_integral(BACK_Y, t)) * p.life
		"big1", "small1":
			pos += Vector2(0.6*_integral(FRONT_X, t), -0.5*_integral(FRONT_Y, t)) * p.life
		"up1":
			pos.y -= 0.014715 * p.age * p.age
		"up2", "dust_1", "dust_2", "left1", "left2", "right1", "right2": pass
		_: return pos
	var phase := p.variation * TAU
	var drift := Vector2(_noise.get_noise_2d(p.age, phase), _noise.get_noise_2d(phase, p.age))
	return pos + drift * lerpf(0.07 if name == "up2" else 0.05, 0.15, p.variation)

func _alpha(t: float) -> float:
	var keys: Array = _spec.alpha
	for i in range(1, keys.size()):
		if t <= keys[i][0]:
			return remap(t, keys[i-1][0], keys[i][0], keys[i-1][1], keys[i][1])
	return 0.0

func _draw() -> void:
	for p in _particles:
		var t := p.age / p.life
		var color := p.tint
		color.a *= _alpha(t)
		var diameter := p.diameter * (_growth.sample(t) if _growth.point_count else 1.0)
		draw_set_transform(pivot_offset + _position(p, t), p.angle + p.spin * p.age, Vector2.ONE * diameter)
		var rect := Rect2(-0.5, -0.5, 1, 1)
		if _texture == BEHIND or _texture == RAINBOW:
			var tile := _texture.get_size() * 0.5
			draw_texture_rect_region(_texture, rect, Rect2(Vector2(p.frame % 2, p.frame >> 1) * tile, tile), color)
		else:
			draw_texture_rect(_texture, rect, false, color)
