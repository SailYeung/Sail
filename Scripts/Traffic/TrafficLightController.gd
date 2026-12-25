extends Node3D
## Simple intersection signal cycle. Green -> yellow -> red -> green.
signal phase_changed(phase: String)
@export var green_seconds := 18.0
@export var yellow_seconds := 3.0
@export var red_seconds := 18.0
var phase := "GREEN"
var _timer := 0.0
var _lamps: Dictionary = {}

func _ready() -> void:
	for color_name in ["RED", "YELLOW", "GREEN"]:
		var lamp := MeshInstance3D.new()
		var sphere := SphereMesh.new()
		sphere.radius = 0.32
		sphere.height = 0.64
		lamp.mesh = sphere
		var material := StandardMaterial3D.new()
		material.albedo_color = Color(0.9, 0.04, 0.02) if color_name == "RED" else Color(1.0, 0.65, 0.02) if color_name == "YELLOW" else Color(0.04, 0.85, 0.16)
		material.emission_enabled = true
		material.emission = material.albedo_color
		lamp.material_override = material
		lamp.position = Vector3(0, 4.0 - ["RED", "YELLOW", "GREEN"].find(color_name) * 0.9, 0)
		add_child(lamp)
		_lamps[color_name] = lamp
	_update_lamps()

func _update_lamps() -> void:
	for color_name in _lamps.keys():
		_lamps[color_name].visible = color_name == phase

func _process(delta: float) -> void:
	_timer += delta
	var duration := green_seconds if phase == "GREEN" else yellow_seconds if phase == "YELLOW" else red_seconds
	if _timer >= duration:
		_timer = 0.0
		phase = "YELLOW" if phase == "GREEN" else "RED" if phase == "YELLOW" else "GREEN"
		phase_changed.emit(phase)
		_update_lamps()
