extends CharacterBody3D
class_name SuspectBehavior
## Lightweight suspect command/compliance state machine.

signal status_changed(status: String)
enum Status { CALM, COMPLIANT, FLEEING, DETAINED }
@export var move_speed: float = 3.8
var status: Status = Status.CALM
var target_position: Vector3
var _has_target := false

func command_stop() -> void:
	if status == Status.DETAINED: return
	status = Status.COMPLIANT
	velocity = Vector3.ZERO
	status_changed.emit("Compliant")

func command_follow(officer_position: Vector3) -> void:
	if status == Status.DETAINED: return
	target_position = officer_position
	_has_target = true
	status = Status.COMPLIANT
	status_changed.emit("Following")

func command_flee(from_position: Vector3) -> void:
	if status == Status.DETAINED: return
	var away := (global_position - from_position).normalized()
	target_position = global_position + away * 45.0
	_has_target = true
	status = Status.FLEEING
	status_changed.emit("Fleeing")

func detain() -> bool:
	if status == Status.DETAINED: return false
	status = Status.DETAINED
	velocity = Vector3.ZERO
	_has_target = false
	status_changed.emit("Detained")
	return true

func _physics_process(delta: float) -> void:
	if not _has_target or status == Status.DETAINED: return
	var offset := target_position - global_position
	offset.y = 0.0
	if offset.length() < 1.5:
		velocity = Vector3.ZERO
		if status == Status.FLEEING: _has_target = false
	else:
		var direction := offset.normalized()
		velocity.x = direction.x * move_speed * (1.4 if status == Status.FLEEING else 0.65)
		velocity.z = direction.z * move_speed * (1.4 if status == Status.FLEEING else 0.65)
		look_at(global_position + direction, Vector3.UP)
	if not is_on_floor(): velocity.y -= 20.0 * delta
	else: velocity.y = -0.1
	move_and_slide()
