extends Node
## Ground-unit LOS pursuit tracking; last-known-position search only after LOS loss.

signal pursuit_started(target: Node3D)
signal pursuit_updated(last_known_position: Vector3, has_visual: bool)
signal pursuit_ended(reason: String)

var active := false
var target: Node3D
var last_known_position := Vector3.ZERO
var has_visual := false
var lost_time := 0.0
@export var lost_target_search_seconds := 45.0

func begin_pursuit(suspect: Node3D) -> void:
	if not is_instance_valid(suspect): return
	target = suspect
	active = true
	last_known_position = suspect.global_position
	has_visual = true
	lost_time = 0.0
	pursuit_started.emit(target)

func update_visual_contact(observer: Node3D, max_distance := 180.0) -> bool:
	if not active or not is_instance_valid(target) or not is_instance_valid(observer):
		has_visual = false
		return false
	var from := observer.global_position
	var to := target.global_position
	if from.distance_to(to) > max_distance:
		has_visual = false
		return false
	var query := PhysicsRayQueryParameters3D.create(from + Vector3.UP, to + Vector3.UP)
	var observer_body := observer as CollisionObject3D
	if observer_body:
		query.exclude = [observer_body.get_rid()]
	var hit := observer.get_world_3d().direct_space_state.intersect_ray(query)
	has_visual = hit.is_empty() or hit.get("collider") == target
	if has_visual:
		last_known_position = to
		lost_time = 0.0
	else:
		lost_time += get_process_delta_time()
		if lost_time >= lost_target_search_seconds:
			end_pursuit("Target not reacquired")
	pursuit_updated.emit(last_known_position, has_visual)
	return has_visual

func end_pursuit(reason := "Resolved") -> void:
	if not active: return
	active = false
	target = null
	has_visual = false
	lost_time = 0.0
	pursuit_ended.emit(reason)
