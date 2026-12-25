extends CharacterBody3D
## Third-person on-foot controller. Touch joystick and keyboard share one movement path.

@export var walk_speed: float = 4.2
@export var sprint_speed: float = 6.4
@export var acceleration: float = 18.0
@export var gravity: float = 20.0
@export var joystick: Control

var _camera: Camera3D

func _ready() -> void:
	_camera = get_viewport().get_camera_3d()

func _physics_process(delta: float) -> void:
	if _camera == null:
		_camera = get_viewport().get_camera_3d()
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
