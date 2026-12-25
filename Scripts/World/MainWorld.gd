extends Node3D
## Temporary playable greybox. Production district GLBs will replace these primitives.

const PLAYER_SCRIPT = preload("res://Scripts/Player/ThirdPersonPlayer.gd")
const JOYSTICK_SCRIPT = preload("res://Scripts/UI/VirtualJoystick.gd")
var _callout_label: Label
var _active_callout_label: Label
var _player: CharacterBody3D

func _ready() -> void:
	_build_environment()
	_build_player()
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
