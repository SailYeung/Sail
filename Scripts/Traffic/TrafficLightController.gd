extends Node3D
## Simple intersection signal cycle. Green -> yellow -> red -> green.
signal phase_changed(phase: String)
@export var green_seconds := 18.0
@export var yellow_seconds := 3.0
@export var red_seconds := 18.0
var phase := "GREEN"
var _timer := 0.0

func _process(delta: float) -> void:
	_timer += delta
	var duration := green_seconds if phase == "GREEN" else yellow_seconds if phase == "YELLOW" else red_seconds
	if _timer >= duration:
		_timer = 0.0
		phase = "YELLOW" if phase == "GREEN" else "RED" if phase == "YELLOW" else "GREEN"
		phase_changed.emit(phase)
