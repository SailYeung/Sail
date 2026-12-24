extends CharacterBody3D

const SPEED := 7.0
const SPRINT_SPEED := 12.0
const JUMP_VELOCITY := 5.8
var gravity := 18.0
var visual: Node3D
var camera_pivot: Node3D

func _ready() -> void:
	var capsule := CapsuleMesh.new()
	capsule.radius = 0.42
	capsule.height = 1.85
	var mesh := MeshInstance3D.new()
	mesh.mesh = capsule
	var material := StandardMaterial3D.new()
	material.albedo_color = Color(0.12,0.34,0.72)
	material.roughness = 0.7
	mesh.material_override = material
	mesh.position.y = 0.95
	add_child(mesh)
	var shape := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.42
	cap.height = 1.85
	shape.shape = cap
	shape.position.y = 0.95
	add_child(shape)

func _physics_process(delta: float) -> void:
	if not is_on_floor():
		velocity.y -= gravity * delta
	else:
		if Input.is_action_just_pressed("jump"):
			velocity.y = JUMP_VELOCITY
	var input := Vector2(
		Input.get_action_strength("move_right") - Input.get_action_strength("move_left"),
		Input.get_action_strength("move_back") - Input.get_action_strength("move_forward")
	).normalized()
	var speed := SPRINT_SPEED if Input.is_action_pressed("sprint") else SPEED
	var direction := (global_transform.basis * Vector3(input.x,0,input.y)).normalized()
	if direction:
		velocity.x = direction.x * speed
		velocity.z = direction.z * speed
		rotation.y = lerp_angle(rotation.y, atan2(-direction.x,-direction.z), delta * 9.0)
	else:
		velocity.x = move_toward(velocity.x,0, SPEED * 5 * delta)
		velocity.z = move_toward(velocity.z,0, SPEED * 5 * delta)
	move_and_slide()
