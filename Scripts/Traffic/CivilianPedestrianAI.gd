extends CharacterBody3D
## Lightweight pedestrian sidewalk navigation proxy.

@export var walk_speed := 1.35
var route: Array[Vector3] = []
var route_index := 0
var waiting := false
var _wait_time := 0.0

func set_route(points: Array[Vector3]) -> void:
	route = points
	route_index = 0

func _physics_process(delta: float) -> void:
	if route.is_empty(): return
	if waiting:
		_wait_time -= delta
		if _wait_time <= 0.0:
			waiting = false
			route_index = (route_index + 1) % route.size()
		velocity = Vector3.ZERO
	else:
		var offset := route[route_index] - global_position
		offset.y = 0.0
		if offset.length() < 1.0:
			waiting = true
			_wait_time = randf_range(0.8, 2.4)
			velocity = Vector3.ZERO
		else:
			var direction := offset.normalized()
			velocity.x = direction.x * walk_speed
			velocity.z = direction.z * walk_speed
			look_at(global_position + direction, Vector3.UP)
	if not is_on_floor(): velocity.y -= 20.0 * delta
	else: velocity.y = -0.1
	move_and_slide()
