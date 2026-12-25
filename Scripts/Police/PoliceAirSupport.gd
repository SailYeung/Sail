extends Node3D
## Helicopter search proxy: follows live target only with ground visual contact.

@export var search_speed := 22.0
@export var orbit_radius := 18.0
var deployed := false
var _orbit_angle := 0.0

func deploy(last_known: Vector3) -> void:
	deployed = true
	global_position = last_known + Vector3(0, 32, 0)
	visible = true

func recall() -> void:
	deployed = false
	visible = false

func _physics_process(delta: float) -> void:
	if not deployed or not PursuitManager.active:
		return
	var destination := PursuitManager.last_known_position
	if PursuitManager.has_visual and is_instance_valid(PursuitManager.target):
		destination = PursuitManager.target.global_position
	else:
		_orbit_angle += delta * 0.5
		destination += Vector3(cos(_orbit_angle), 0, sin(_orbit_angle)) * orbit_radius
	destination.y += 32.0
	global_position = global_position.move_toward(destination, search_speed * delta)
	look_at(Vector3(destination.x, global_position.y, destination.z) + Vector3.FORWARD, Vector3.UP)
