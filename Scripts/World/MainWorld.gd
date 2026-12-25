extends Node3D
## Temporary playable greybox. Production district GLBs will replace these primitives.
## All Android packaging is performed by the GitHub cloud workflow.
## Patrol car remains a placeholder until the production vehicle asset pass.

const PLAYER_SCRIPT = preload("res://Scripts/Player/ThirdPersonPlayer.gd")
const JOYSTICK_SCRIPT = preload("res://Scripts/UI/VirtualJoystick.gd")
const VEHICLE_SCRIPT = preload("res://Scripts/Vehicles/PatrolVehicleController.gd")
var _callout_label: Label
var _active_callout_label: Label
var _player: CharacterBody3D
var _vehicle: RigidBody3D
var _in_vehicle: bool = false
var _drive_throttle: float = 0.0
var _drive_steering: float = 0.0
var _drive_brake: float = 0.0

func _ready() -> void:
	_build_environment()
	_build_player()
	_build_patrol_vehicle()
	_build_hud()
	DispatchManager.callout_created.connect(_on_callout_created)
	DispatchManager.callout_updated.connect(_on_callout_updated)
	DispatchManager.callout_removed.connect(_on_callout_removed)
	DispatchManager.create_callout("Speeding complaint")

func _build_environment() -> void:
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48.0, -32.0, 0.0)
	sun.light_energy = 1.1
	add_child(sun)
	var world_env := WorldEnvironment.new()
	var environment := Environment.new()
	environment.background_mode = Environment.BG_SKY
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color(0.52, 0.58, 0.68)
	environment.ambient_light_energy = 0.65
	world_env.environment = environment
	add_child(world_env)
	_add_box("Ground", Vector3(0, -0.6, 0), Vector3(240, 1, 220), Color(0.16, 0.2, 0.17))
	_add_box("MainRoad", Vector3(0, -0.02, 0), Vector3(16, 0.08, 220), Color(0.075, 0.08, 0.09))
	_add_box("CrossRoad", Vector3(0, 0.0, 0), Vector3(240, 0.09, 12), Color(0.075, 0.08, 0.09))
	for x in [-82.0, -48.0, 48.0, 82.0]:
		for z in [-78.0, -38.0, 38.0, 78.0]:
			var height := randf_range(9.0, 24.0)
			_add_box("ExteriorBuilding", Vector3(x, height * 0.5, z), Vector3(randf_range(15.0, 24.0), height, randf_range(14.0, 22.0)), Color(0.32, 0.34, 0.36))
	for z in range(-96, 100, 12):
		_add_box("LaneDash", Vector3(0, 0.06, z), Vector3(0.22, 0.025, 5.0), Color(0.88, 0.78, 0.42))

func _add_box(node_name: String, position: Vector3, dimensions: Vector3, color: Color) -> void:
	var body := StaticBody3D.new()
	body.name = node_name
	body.position = position
	var mesh := BoxMesh.new()
	mesh.size = dimensions
	var visual := MeshInstance3D.new()
	visual.mesh = mesh
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	visual.material_override = material
	body.add_child(visual)
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = dimensions
	collision.shape = shape
	body.add_child(collision)
	add_child(body)

func _build_player() -> void:
	_player = CharacterBody3D.new()
	_player.name = "PlayerOfficer"
	_player.position = Vector3(0, 1.2, 18)
	_player.set_script(PLAYER_SCRIPT)
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.38
	capsule.height = 1.8
	var collider := CollisionShape3D.new()
	collider.shape = capsule
	_player.add_child(collider)
	var body_mesh := MeshInstance3D.new()
	var mesh := CapsuleMesh.new()
	mesh.radius = 0.38
	mesh.height = 1.8
	body_mesh.mesh = mesh
	var uniform := StandardMaterial3D.new()
	uniform.albedo_color = Color(0.08, 0.12, 0.2)
	body_mesh.material_override = uniform
	_player.add_child(body_mesh)
	add_child(_player)
	var camera := Camera3D.new()
	camera.position = Vector3(0, 4.2, 7.5)
	camera.rotation_degrees = Vector3(-18, 180, 0)
	_player.add_child(camera)
	camera.current = true

func _build_patrol_vehicle() -> void:
	_vehicle = RigidBody3D.new()
	_vehicle.name = "PatrolSedan"
	_vehicle.position = Vector3(3.0, 1.0, 15.0)
	_vehicle.set_script(VEHICLE_SCRIPT)
	var chassis_shape := BoxShape3D.new()
	chassis_shape.size = Vector3(2.0, 0.85, 4.4)
	var collider := CollisionShape3D.new()
	collider.shape = chassis_shape
	_vehicle.add_child(collider)
	var chassis_mesh := BoxMesh.new()
	chassis_mesh.size = chassis_shape.size
	var body_visual := MeshInstance3D.new()
	body_visual.mesh = chassis_mesh
	var paint := StandardMaterial3D.new()
	paint.albedo_color = Color(0.055, 0.09, 0.16)
	paint.metallic = 0.55
	paint.roughness = 0.32
	body_visual.material_override = paint
	_vehicle.add_child(body_visual)
	for x in [-0.82, 0.82]:
		for z in [-1.35, 1.35]:
			var wheel := MeshInstance3D.new()
			var wheel_mesh := CylinderMesh.new()
			wheel_mesh.top_radius = 0.38
			wheel_mesh.bottom_radius = 0.38
			wheel_mesh.height = 0.24
			wheel.mesh = wheel_mesh
			wheel.position = Vector3(x, -0.35, z)
			wheel.rotation_degrees.z = 90.0
			var rubber := StandardMaterial3D.new()
			rubber.albedo_color = Color(0.025, 0.025, 0.03)
			wheel.material_override = rubber
			_vehicle.add_child(wheel)
	for spec in [{"name":"RedEmergencyLight","color":Color(1.0,0.04,0.02)}, {"name":"BlueEmergencyLight","color":Color(0.03,0.15,1.0)}]:
		var emergency_light := OmniLight3D.new()
		emergency_light.name = spec.name
		emergency_light.light_color = spec.color
		emergency_light.light_energy = 2.5
		emergency_light.omni_range = 12.0
		emergency_light.position = Vector3(-0.45 if spec.name == "RedEmergencyLight" else 0.45, 0.55, -0.1)
		emergency_light.visible = false
		_vehicle.add_child(emergency_light)
	var vehicle_camera := Camera3D.new()
	vehicle_camera.name = "VehicleCamera"
	vehicle_camera.position = Vector3(0, 4.6, 8.5)
	vehicle_camera.rotation_degrees = Vector3(-18.0, 0.0, 0.0)
	_vehicle.add_child(vehicle_camera)
	add_child(_vehicle)

func _set_vehicle_mode(enabled: bool) -> void:
	_in_vehicle = enabled
	_player.visible = not enabled
	_player.set_physics_process(not enabled)
	_drive_throttle = 0.0
	_drive_steering = 0.0
	_drive_brake = 0.0
	_apply_vehicle_controls()
	var vehicle_camera: Camera3D = _vehicle.get_node("VehicleCamera")
	vehicle_camera.current = enabled
	var player_camera := _player.get_node_or_null("Camera3D") as Camera3D
	if player_camera:
		player_camera.current = not enabled
	if enabled:
		_player.global_position = _vehicle.global_position + Vector3(0, 0, 2.8)
	else:
		_player.global_position = _vehicle.global_position + _vehicle.global_basis.x * 2.2 + Vector3.UP * 0.2

func _apply_vehicle_controls() -> void:
	if _in_vehicle:
		_vehicle.call("set_drive_input", _drive_throttle, _drive_steering, _drive_brake)

func _set_throttle(value: float) -> void:
	_drive_throttle = value
	_apply_vehicle_controls()

func _set_steering(value: float) -> void:
	_drive_steering = value
	_apply_vehicle_controls()

func _set_brake(value: float) -> void:
	_drive_brake = value
	_apply_vehicle_controls()

func _build_hud() -> void:
	var layer := CanvasLayer.new()
	layer.name = "MobileHUD"
	add_child(layer)
	var panel := PanelContainer.new()
	panel.position = Vector2(24, 20)
	panel.custom_minimum_size = Vector2(430, 118)
	layer.add_child(panel)
	var stack := VBoxContainer.new()
	panel.add_child(stack)
	var heading := Label.new()
	heading.text = "METRO POLICE  |  CENTRAL DISTRICT"
	stack.add_child(heading)
	_callout_label = Label.new()
	_callout_label.text = "DISPATCH: awaiting call"
	stack.add_child(_callout_label)
	_active_callout_label = Label.new()
	_active_callout_label.text = "STATUS: Available for patrol"
	stack.add_child(_active_callout_label)
	var joystick := Control.new()
	joystick.set_script(JOYSTICK_SCRIPT)
	joystick.position = Vector2(55, 720)
	joystick.size = Vector2(210, 210)
	joystick.mouse_filter = Control.MOUSE_FILTER_STOP
	layer.add_child(joystick)
	_player.set("joystick", joystick)
	var new_button := Button.new()
	new_button.text = "NEW CALL"
	new_button.position = Vector2(2050, 38)
	new_button.size = Vector2(260, 76)
	new_button.pressed.connect(func(): DispatchManager.create_callout())
	layer.add_child(new_button)
	var accept_button := Button.new()
	accept_button.text = "ACCEPT"
	accept_button.position = Vector2(2050, 126)
	accept_button.size = Vector2(125, 68)
	accept_button.pressed.connect(_accept_current_callout)
	layer.add_child(accept_button)
	var decline_button := Button.new()
	decline_button.text = "DECLINE"
	decline_button.position = Vector2(2185, 126)
	decline_button.size = Vector2(125, 68)
	decline_button.pressed.connect(_decline_current_callout)
	layer.add_child(decline_button)
	var enter_button := Button.new()
	enter_button.text = "ENTER / EXIT"
	enter_button.position = Vector2(1760, 38)
	enter_button.size = Vector2(260, 76)
	enter_button.pressed.connect(func(): _set_vehicle_mode(not _in_vehicle))
	layer.add_child(enter_button)
	var throttle_button := Button.new()
	throttle_button.text = "GAS"
	throttle_button.position = Vector2(1830, 820)
	throttle_button.size = Vector2(170, 130)
	throttle_button.button_down.connect(func(): _set_throttle(1.0))
	throttle_button.button_up.connect(func(): _set_throttle(0.0))
	layer.add_child(throttle_button)
	var brake_button := Button.new()
	brake_button.text = "BRAKE"
	brake_button.position = Vector2(2020, 820)
	brake_button.size = Vector2(250, 130)
	brake_button.button_down.connect(func(): _set_brake(1.0))
	brake_button.button_up.connect(func(): _set_brake(0.0))
	layer.add_child(brake_button)
	var reverse_button := Button.new()
	reverse_button.text = "REVERSE"
	reverse_button.position = Vector2(2020, 675)
	reverse_button.size = Vector2(250, 130)
	reverse_button.button_down.connect(func(): _set_throttle(-0.45))
	reverse_button.button_up.connect(func(): _set_throttle(0.0))
	layer.add_child(reverse_button)
	var left_button := Button.new()
	left_button.text = "LEFT"
	left_button.position = Vector2(1650, 820)
	left_button.size = Vector2(150, 130)
	left_button.button_down.connect(func(): _set_steering(-1.0))
	left_button.button_up.connect(func(): _set_steering(0.0))
	layer.add_child(left_button)
	var right_button := Button.new()
	right_button.text = "RIGHT"
	right_button.position = Vector2(1650, 675)
	right_button.size = Vector2(150, 130)
	right_button.button_down.connect(func(): _set_steering(1.0))
	right_button.button_up.connect(func(): _set_steering(0.0))
	layer.add_child(right_button)
	var lights_button := Button.new()
	lights_button.text = "LIGHTS / SIREN"
	lights_button.position = Vector2(1760, 126)
	lights_button.size = Vector2(260, 68)
	lights_button.pressed.connect(func(): _vehicle.call("toggle_emergency_lights"); _vehicle.call("toggle_siren"))
	layer.add_child(lights_button)
	var resolve_button := Button.new()
	resolve_button.text = "RESOLVE"
	resolve_button.position = Vector2(2050, 205)
	resolve_button.size = Vector2(260, 68)
	resolve_button.pressed.connect(func(): DispatchManager.resolve_active_callout())
	layer.add_child(resolve_button)

func _accept_current_callout() -> void:
	if not DispatchManager.pending_callouts.is_empty():
		DispatchManager.accept_callout(DispatchManager.pending_callouts[0].id)

func _decline_current_callout() -> void:
	if not DispatchManager.pending_callouts.is_empty():
		DispatchManager.decline_callout(DispatchManager.pending_callouts[0].id)

func _on_callout_created(callout: Dictionary) -> void:
	_callout_label.text = "DISPATCH: %s  [%s]" % [callout.type, callout.id]

func _on_callout_updated(callout: Dictionary) -> void:
	_active_callout_label.text = "ACTIVE: %s" % callout.type

func _on_callout_removed(_callout_id: String) -> void:
	_callout_label.text = "DISPATCH: awaiting call"
	_active_callout_label.text = "STATUS: Available for patrol"
