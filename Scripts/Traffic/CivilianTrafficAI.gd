extends CharacterBody3D
## Basic civilian traffic lane follower. Signal compliance is externally controlled.

@export var cruise_speed := 9.0
@export var stop_distance := 8.0
var route: Array[Vector3] = []
var route_index := 0
var obey_signal := true
var signal_is_red := false
var traffic_stop_requested := false

func request_traffic_stop() -> void:
	traffic_stop_requested = true

func release_traffic_stop() -> void:
	traffic_stop_requested = false

func set_route(points: Array[Vector3]) -> void:
	route = points
	route_index = 0

func _physics_process(delta: float) -> void:
	if route.is_empty(): return
	var destination := route[route_index]
	var offset := destination - global_position
	offset.y = 0.0
	if offset.length() < 3.0:
		route_index = (route_index + 1) % route.size()
		destination = route[route_index]
		offset = destination - global_position
	var blocked := traffic_stop_requested or (obey_signal and signal_is_red and offset.length() < stop_distance)
	var speed := 0.0 if blocked else cruise_speed
	var direction := offset.normalized()
	velocity.x = move_toward(velocity.x, direction.x * speed, 5.0 * delta)
	velocity.z = move_toward(velocity.z, direction.z * speed, 5.0 * delta)
	if direction.length() > 0.1: look_at(global_position + direction, Vector3.UP)
	if not is_on_floor(): velocity.y -= 20.0 * delta
	else: velocity.y = -0.1
	move_and_slide()
