extends CharacterBody3D

const SPEED := 7.0
const SPRINT_SPEED := 12.0
const JUMP_VELOCITY := 5.8
var gravity := 18.0

func _mat(color: Color, rough := 0.75) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = color
	m.roughness = rough
	return m

func _part(parent: Node3D, size: Vector3, pos: Vector3, material: Material, shape_type := "box") -> MeshInstance3D:
	var mesh_instance := MeshInstance3D.new()
	if shape_type == "sphere":
		var mesh := SphereMesh.new()
		mesh.radius = size.x
		mesh.height = size.x * 2.0
		mesh_instance.mesh = mesh
	else:
		var mesh := BoxMesh.new()
		mesh.size = size
		mesh_instance.mesh = mesh
	mesh_instance.position = pos
	mesh_instance.material_override = material
	parent.add_child(mesh_instance)
	return mesh_instance

func _ready() -> void:
	name = "PoliceOfficer"
	var uniform := _mat(Color(0.035, 0.075, 0.16))
	var pants := _mat(Color(0.025, 0.045, 0.095))
	var skin := _mat(Color(0.72, 0.49, 0.34))
	var black := _mat(Color(0.025, 0.03, 0.04))
	var gold := _mat(Color(0.88, 0.68, 0.18), 0.35)
	var white := _mat(Color(0.88, 0.9, 0.92))
	# Torso and duty uniform
	_part(self, Vector3(0.72,0.88,0.38), Vector3(0,1.35,0), uniform)
	_part(self, Vector3(0.22,0.82,0.24), Vector3(-0.2,0.43,0), pants)
	_part(self, Vector3(0.22,0.82,0.24), Vector3(0.2,0.43,0), pants)
	_part(self, Vector3(0.24,0.76,0.25), Vector3(-0.49,1.38,0), uniform)
	_part(self, Vector3(0.24,0.76,0.25), Vector3(0.49,1.38,0), uniform)
	_part(self, Vector3(0.17,0.17,0.18), Vector3(-0.49,0.96,0), skin, "sphere")
	_part(self, Vector3(0.17,0.17,0.18), Vector3(0.49,0.96,0), skin, "sphere")
	_part(self, Vector3(0.18,0.24,0.3), Vector3(-0.2,0.08,0.04), black)
	_part(self, Vector3(0.18,0.24,0.3), Vector3(0.2,0.08,0.04), black)
	# Head, cap and recognisable police details
	_part(self, Vector3(0.28,0.32,0.27), Vector3(0,2.0,0), skin, "sphere")
	_part(self, Vector3(0.34,0.15,0.34), Vector3(0,2.22,0), uniform)
	_part(self, Vector3(0.43,0.055,0.28), Vector3(0,2.17,-0.1), black)
	_part(self, Vector3(0.10,0.13,0.025), Vector3(0.0,1.55,-0.205), gold)
	_part(self, Vector3(0.09,0.13,0.025), Vector3(-0.31,1.55,-0.205), white)
	_part(self, Vector3(0.12,0.14,0.035), Vector3(0.39,1.55,-0.14), black)
	# Duty belt and radio
	_part(self, Vector3(0.76,0.12,0.42), Vector3(0,0.92,0), black)
	_part(self, Vector3(0.13,0.18,0.12), Vector3(0.42,1.03,0.02), black)
	_part(self, Vector3(0.10,0.16,0.08), Vector3(-0.43,1.04,0.02), black)
	# Collision capsule
	var shape := CollisionShape3D.new()
	var cap_shape := CapsuleShape3D.new()
	cap_shape.radius = 0.38
	cap_shape.height = 2.25
	shape.shape = cap_shape
	shape.position.y = 1.12
	add_child(shape)

func _physics_process(delta: float) -> void:
	if not is_on_floor():
		velocity.y -= gravity * delta
	elif Input.is_action_just_pressed("jump"):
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
