extends CharacterBody3D
## Third-person on-foot controller. Touch joystick and right-side drag camera look.

@export var walk_speed: float = 4.2
@export var sprint_speed: float = 6.4
@export var acceleration: float = 18.0
@export var gravity: float = 20.0
@export var joystick: Control
@export_range(0.0005, 0.02, 0.0005) var look_sensitivity: float = 0.0035

var _camera: Camera3D
var _look_touch_index: int = -1

func _ready() -> void:
	_camera = get_node_or_null("Camera3D") as Camera3D

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		if event.pressed and _look_touch_index == -1 and event.position.x > get_viewport_rect().size.x * 0.42:
			_look_touch_index = event.index
		elif not event.pressed and event.index == _look_touch_index:
			_look_touch_index = -1
	elif event is InputEventScreenDrag and event.index == _look_touch_index:
		rotate_y(-event.relative.x * look_sensitivity)
		if _camera:
			_camera.rotation.x = clampf(_camera.rotation.x - event.relative.y * look_sensitivity, deg_to_rad(-58.0), deg_to_rad(-7.0))
		get_viewport().set_input_as_handled()

func _physics_process(delta: float) -> void:
	if _camera == null:
		_camera = get_node_or_null("Camera3D") as Camera3D
	var input_vector := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	if joystick and joystick.has_method("get_output"):
		var touch_vector: Vector2 = joystick.call("get_output")
		if touch_vector.length() > 0.08:
			input_vector = touch_vector
	var direction := Vector3(input_vector.x, 0.0, input_vector.y)
	if _camera:
		var forward := -_camera.global_basis.z
		var right := _camera.global_basis.x
		forward.y = 0.0
		right.y = 0.0
		direction = right.normalized() * input_vector.x + forward.normalized() * -input_vector.y
	direction = direction.normalized()
	var target_speed := sprint_speed if Input.is_action_pressed("sprint") else walk_speed
	velocity.x = move_toward(velocity.x, direction.x * target_speed, acceleration * delta)
	velocity.z = move_toward(velocity.z, direction.z * target_speed, acceleration * delta)
	if not is_on_floor():
		velocity.y -= gravity * delta
	else:
		velocity.y = -0.1
	if direction.length() > 0.1:
		look_at(global_position + direction, Vector3.UP)
	move_and_slide()
	GameState.set_player_position(global_position)
