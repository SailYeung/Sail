extends Node3D
## Temporary playable greybox. Production district GLBs will replace these primitives.
## All Android packaging is performed by the GitHub cloud workflow.
## Patrol car remains a placeholder until the production vehicle asset pass.

const PLAYER_SCRIPT = preload("res://Scripts/Player/ThirdPersonPlayer.gd")
const JOYSTICK_SCRIPT = preload("res://Scripts/UI/VirtualJoystick.gd")
const VEHICLE_SCRIPT = preload("res://Scripts/Vehicles/PatrolVehicleController.gd")
const SUSPECT_SCRIPT = preload("res://Scripts/Police/SuspectBehavior.gd")
const TRAFFIC_SCRIPT = preload("res://Scripts/Traffic/CivilianTrafficAI.gd")
const PEDESTRIAN_SCRIPT = preload("res://Scripts/Traffic/CivilianPedestrianAI.gd")
const TRUNK_SCRIPT = preload("res://Scripts/Police/PoliceTrunk.gd")
const AIR_SUPPORT_SCRIPT = preload("res://Scripts/Police/PoliceAirSupport.gd")
const MINIMAP_SCRIPT = preload("res://Scripts/UI/Minimap.gd")
const STREAMER_SCRIPT = preload("res://Scripts/World/WorldChunkStreamer.gd")
const SIGNAL_SCRIPT = preload("res://Scripts/Traffic/TrafficLightController.gd")
var _callout_label: Label
var _active_callout_label: Label
var _player: CharacterBody3D
var _vehicle: RigidBody3D
var _in_vehicle: bool = false
var _drive_throttle: float = 0.0
var _drive_steering: float = 0.0
var _drive_brake: float = 0.0
var _suspect: CharacterBody3D
var _air_support: Node3D
var _trunk: Node3D
var _minimap: Control
var _traffic_vehicle: CharacterBody3D
var _traffic_stop_active := false
var _traffic_units: Array[CharacterBody3D] = []
var _pedestrians: Array[CharacterBody3D] = []
var _mdt_input: LineEdit
var _mdt_result: Label
var _signal_controller: Node3D
var _city_streamer: Node3D

func _ready() -> void:
	_build_environment()
	_build_player()
	_build_patrol_vehicle()
	_build_suspect()
	_build_traffic()
	_build_pedestrians()
	_build_air_support()
	_build_hud()
	DispatchManager.callout_created.connect(_on_callout_created)
	DispatchManager.callout_updated.connect(_on_callout_updated)
	DispatchManager.callout_removed.connect(_on_callout_removed)
	DispatchManager.create_callout("Speeding complaint")
	GameState.set_player_position(_player.global_position)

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
	var district_path := "res://Assets/Generated/Districts/District_1_1.glb"
	if ResourceLoader.exists(district_path):
		_city_streamer = Node3D.new()
		_city_streamer.name = "CityDistrictStreamer"
		_city_streamer.set_script(STREAMER_SCRIPT)
		add_child(_city_streamer)
		_city_streamer.call("update_focus", Vector3.ZERO)
		return
	var city_path := "res://Assets/Generated/MetroCity_Blockout.glb"
	if ResourceLoader.exists(city_path):
		var city_scene: PackedScene = load(city_path)
		var city_instance := city_scene.instantiate()
		city_instance.name = "MetroCityGeneratedBlockout"
		add_child(city_instance)
		_add_city_collisions(city_instance)
		return
	_add_box("Ground", Vector3(0, -0.6, 0), Vector3(240, 1, 220), Color(0.16, 0.2, 0.17))
	_add_box("MainRoad", Vector3(0, -0.02, 0), Vector3(16, 0.08, 220), Color(0.075, 0.08, 0.09))
	_add_box("CrossRoad", Vector3(0, 0.0, 0), Vector3(240, 0.09, 12), Color(0.075, 0.08, 0.09))
	for x in [-82.0, -48.0, 48.0, 82.0]:
		for z in [-78.0, -38.0, 38.0, 78.0]:
			var height := randf_range(9.0, 24.0)
			_add_box("ExteriorBuilding", Vector3(x, height * 0.5, z), Vector3(randf_range(15.0, 24.0), height, randf_range(14.0, 22.0)), Color(0.32, 0.34, 0.36))
	for z in range(-96, 100, 12):
		_add_box("LaneDash", Vector3(0, 0.06, z), Vector3(0.22, 0.025, 5.0), Color(0.88, 0.78, 0.42))

func _add_city_collisions(node: Node) -> void:
	for child in node.get_children():
		if child is MeshInstance3D and child.mesh:
			child.create_trimesh_collision()
		else:
			_add_city_collisions(child)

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
	var officer_path := "res://Assets/Generated/Officer_Proxy.glb"
	if ResourceLoader.exists(officer_path):
		var officer_scene: PackedScene = load(officer_path)
		var officer_visual := officer_scene.instantiate()
		officer_visual.name = "OfficerRiggedVisual"
		_player.add_child(officer_visual)
	else:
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
	camera.rotation_degrees = Vector3(-18, 0, 0)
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
	_trunk = Node3D.new()
	_trunk.name = "PoliceTrunk"
	_trunk.set_script(TRUNK_SCRIPT)
	_vehicle.add_child(_trunk)

func _set_vehicle_mode(enabled: bool) -> void:
	_in_vehicle = enabled
	GameState.set_player_mode(GameState.PlayerMode.IN_POLICE_VEHICLE if enabled else GameState.PlayerMode.ON_FOOT)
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

func _build_suspect() -> void:
	_suspect = CharacterBody3D.new()
	_suspect.name = "Suspect"
	_suspect.position = Vector3(13.0, 1.0, -8.0)
	_suspect.set_script(SUSPECT_SCRIPT)
	var shape := CapsuleShape3D.new()
	shape.radius = 0.34
	shape.height = 1.7
	var collision := CollisionShape3D.new()
	collision.shape = shape
	_suspect.add_child(collision)
	var suspect_path := "res://Assets/Generated/Suspect_Proxy.glb"
	if ResourceLoader.exists(suspect_path):
		var suspect_scene: PackedScene = load(suspect_path)
		_suspect.add_child(suspect_scene.instantiate())
	else:
		var visual := MeshInstance3D.new()
		var mesh := CapsuleMesh.new()
		mesh.radius = 0.34
		mesh.height = 1.7
		visual.mesh = mesh
		var material := StandardMaterial3D.new()
		material.albedo_color = Color(0.38, 0.12, 0.09)
		visual.material_override = material
		_suspect.add_child(visual)
	add_child(_suspect)

func _build_traffic() -> void:
	_signal_controller = Node3D.new()
	_signal_controller.name = "CentralTrafficSignal"
	_signal_controller.set_script(SIGNAL_SCRIPT)
	add_child(_signal_controller)
	for index in range(2):
		var traffic := CharacterBody3D.new()
		traffic.name = "CivilianVehicle_%d" % index
		traffic.set_script(TRAFFIC_SCRIPT)
		traffic.position = Vector3(-20.0 if index == 0 else 20.0, 0.65, -3.0 if index == 0 else 3.0)
		var body_shape := BoxShape3D.new()
		body_shape.size = Vector3(1.8, 0.9, 3.6)
		var collider := CollisionShape3D.new()
		collider.shape = body_shape
		traffic.add_child(collider)
		var visual := MeshInstance3D.new()
		var body_mesh := BoxMesh.new()
		body_mesh.size = body_shape.size
		visual.mesh = body_mesh
		var paint := StandardMaterial3D.new()
		paint.albedo_color = Color(0.55, 0.58, 0.62) if index == 0 else Color(0.16, 0.22, 0.3)
		visual.material_override = paint
		traffic.add_child(visual)
		add_child(traffic)
		_traffic_units.append(traffic)
		var destination := Vector3(88.0 if index == 0 else -88.0, 0.65, -3.0 if index == 0 else 3.0)
		var route: Array[Vector3] = RoadNavigation.get_route(traffic.global_position, destination)
		if route.is_empty():
			route = [destination]
		traffic.call("set_route", route)
		if index == 0:
			_traffic_vehicle = traffic

func _build_pedestrians() -> void:
	for index in range(4):
		var pedestrian := CharacterBody3D.new()
		pedestrian.name = "CivilianPedestrian_%d" % index
		pedestrian.position = Vector3(-11.0 if index % 2 == 0 else 11.0, 1.0, -55.0 + float(index) * 32.0)
		pedestrian.set_script(PEDESTRIAN_SCRIPT)
		var collision := CollisionShape3D.new()
		var capsule := CapsuleShape3D.new()
		capsule.radius = 0.28
		capsule.height = 1.65
		collision.shape = capsule
		pedestrian.add_child(collision)
		var civilian_path := "res://Assets/Generated/Civilian_Proxy.glb"
		if ResourceLoader.exists(civilian_path):
			var civilian_scene: PackedScene = load(civilian_path)
			pedestrian.add_child(civilian_scene.instantiate())
		else:
			var proxy := MeshInstance3D.new()
			var mesh := CapsuleMesh.new()
			mesh.radius = 0.28
			mesh.height = 1.65
			proxy.mesh = mesh
			pedestrian.add_child(proxy)
		add_child(pedestrian)
		var route: Array[Vector3] = [
			Vector3(pedestrian.position.x, 1.0, -75.0 + float(index % 2) * 10.0),
			Vector3(pedestrian.position.x, 1.0, 75.0 - float(index % 2) * 10.0)
		]
		pedestrian.call("set_route", route)
		_pedestrians.append(pedestrian)

func _build_air_support() -> void:
	_air_support = Node3D.new()
	_air_support.name = "PoliceAirSupport"
	_air_support.set_script(AIR_SUPPORT_SCRIPT)
	var fuselage := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = Vector3(1.8, 0.8, 3.2)
	fuselage.mesh = mesh
	var paint := StandardMaterial3D.new()
	paint.albedo_color = Color(0.08, 0.1, 0.14)
	fuselage.material_override = paint
	_air_support.add_child(fuselage)
	_air_support.visible = false
	add_child(_air_support)

func _request_pursuit() -> void:
	if is_instance_valid(_suspect):
		_suspect.call("command_flee", _player.global_position)
		PursuitManager.begin_pursuit(_suspect)

func _toggle_air_support() -> void:
	if not PursuitManager.active:
		return
	if _air_support.get("deployed"):
		_air_support.call("recall")
	else:
		_air_support.call("deploy", PursuitManager.last_known_position)

func _request_traffic_stop() -> void:
	if not is_instance_valid(_traffic_vehicle):
		return
	if not TrafficStopSession.active and _player.global_position.distance_to(_traffic_vehicle.global_position) > 45.0:
		_mdt_result.text = "TRAFFIC STOP: move closer to the vehicle"
		return
	if TrafficStopSession.active:
		TrafficStopSession.end_session()
		_traffic_stop_active = false
		_mdt_result.text = "TRAFFIC STOP: ended"
	else:
		_traffic_stop_active = TrafficStopSession.begin(_traffic_vehicle)
		_mdt_result.text = "TRAFFIC STOP: driver pulled over"

func _query_mdt() -> void:
	if not TrafficStopSession.active:
		_mdt_result.text = "Start a traffic stop first"
		return
	var record := TrafficStopSession.query_driver(_mdt_input.text)
	_mdt_result.text = str(record)

func _issue_warning() -> void:
	if TrafficStopSession.issue_warning():
		_mdt_result.text = "OUTCOME: warning issued"

func _issue_citation() -> void:
	if TrafficStopSession.issue_citation():
		_mdt_result.text = "OUTCOME: citation issued"

func _process(_delta: float) -> void:
	if is_instance_valid(_city_streamer):
		_city_streamer.call("update_focus", _player.global_position)
	if PursuitManager.active:
		PursuitManager.update_visual_contact(_vehicle if _in_vehicle else _player)
		if not PursuitManager.active and is_instance_valid(_air_support):
			_air_support.call("recall")
	if is_instance_valid(_signal_controller):
		for traffic_unit in _traffic_units:
			if is_instance_valid(traffic_unit):
				traffic_unit.set("signal_is_red", _signal_controller.get("phase") == "RED")
	if is_instance_valid(_minimap):
		if not DispatchManager.active_callout.is_empty():
			_minimap.call("set_incident", DispatchManager.active_callout.position, true)
		elif PursuitManager.active:
			_minimap.call("set_incident", PursuitManager.last_known_position, true)
		else:
			_minimap.call("set_incident", Vector3.ZERO, false)

		var navigation_target := Vector3.ZERO
		var has_navigation_target := false
		if not DispatchManager.active_callout.is_empty():
			navigation_target = DispatchManager.active_callout.position
			has_navigation_target = true
		elif PursuitManager.active:
			navigation_target = PursuitManager.last_known_position
			has_navigation_target = true
		var route: Array[Vector3] = RoadNavigation.get_route(_player.global_position, navigation_target) if has_navigation_target else []
		_minimap.call("set_route", route)

func _hud_button(parent: Control, label_text: String, position_px: Vector2, size_px: Vector2, callback: Callable, group: Control) -> Button:
	var button := Button.new()
	button.text = label_text
	button.position = position_px
	button.size = size_px
	button.pressed.connect(callback)
	group.add_child(button)
	return button

func _build_hud() -> void:
	var layer := CanvasLayer.new()
	layer.name = "MobileHUD"
	add_child(layer)
	var root := Control.new()
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	root.mouse_filter = Control.MOUSE_FILTER_PASS
	layer.add_child(root)
	var screen := get_viewport().get_visible_rect().size
	var sx := screen.x / 2400.0
	var sy := screen.y / 1080.0
	var scale_pos := func(v: Vector2) -> Vector2: return Vector2(v.x * sx, v.y * sy)
	var scale_size := func(v: Vector2) -> Vector2: return Vector2(v.x * sx, v.y * sy)

	var status_panel := PanelContainer.new()
	status_panel.position = scale_pos.call(Vector2(24, 20))
	status_panel.size = scale_size.call(Vector2(680, 126))
	root.add_child(status_panel)
	var status_stack := VBoxContainer.new()
	status_panel.add_child(status_stack)
	var heading := Label.new()
	heading.text = "METRO POLICE｜中央区"
	status_stack.add_child(heading)
	_callout_label = Label.new()
	_callout_label.text = "电台：暂无新警情"
	status_stack.add_child(_callout_label)
	_active_callout_label = Label.new()
	_active_callout_label.text = "状态：自由巡逻"
	status_stack.add_child(_active_callout_label)

	_mdt_input = LineEdit.new()
	_mdt_input.placeholder_text = "输入车牌号码"
	_mdt_input.position = scale_pos.call(Vector2(24, 158))
	_mdt_input.size = scale_size.call(Vector2(300, 58))
	root.add_child(_mdt_input)
	var mdt_button := Button.new()
	mdt_button.text = "查询车牌"
	mdt_button.position = scale_pos.call(Vector2(334, 158))
	mdt_button.size = scale_size.call(Vector2(170, 58))
	mdt_button.pressed.connect(_query_mdt)
	root.add_child(mdt_button)
	_mdt_result = Label.new()
	_mdt_result.text = "警务终端：待命"
	_mdt_result.position = scale_pos.call(Vector2(24, 220))
	_mdt_result.size = scale_size.call(Vector2(650, 70))
	root.add_child(_mdt_result)

	var joystick := Control.new()
	joystick.name = "MoveJoystick"
	joystick.set_script(JOYSTICK_SCRIPT)
	joystick.position = scale_pos.call(Vector2(55, 720))
	joystick.size = scale_size.call(Vector2(210, 210))
	joystick.mouse_filter = Control.MOUSE_FILTER_STOP
	joystick.set("radius", 86.0 * minf(sx, sy))
	joystick.z_index = 20
	root.add_child(joystick)
	_player.set("joystick", joystick)

	var sprint_button := Button.new()
	sprint_button.text = "冲刺"
	sprint_button.position = scale_pos.call(Vector2(285, 870))
	sprint_button.size = scale_size.call(Vector2(150, 82))
	sprint_button.button_down.connect(func(): Input.action_press("sprint"))
	sprint_button.button_up.connect(func(): Input.action_release("sprint"))
	root.add_child(sprint_button)

	_minimap = Control.new()
	_minimap.name = "Minimap"
	_minimap.set_script(MINIMAP_SCRIPT)
	_minimap.position = scale_pos.call(Vector2(2100, 780))
	_minimap.size = scale_size.call(Vector2(250, 250))
	_minimap.set("world_half_width", 520.0)
	_minimap.set("world_half_depth", 430.0)
	_minimap.set("player", _player)
	root.add_child(_minimap)

	var tab_bar := HBoxContainer.new()
	tab_bar.position = scale_pos.call(Vector2(1450, 28))
	tab_bar.size = scale_size.call(Vector2(860, 72))
	root.add_child(tab_bar)
	var content := Control.new()
	content.position = scale_pos.call(Vector2(1450, 112))
	content.size = scale_size.call(Vector2(860, 540))
	root.add_child(content)
	var patrol_group := Control.new()
	patrol_group.name = "PatrolActions"
	patrol_group.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	content.add_child(patrol_group)
	var callout_group := Control.new()
	callout_group.name = "CalloutActions"
	callout_group.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	content.add_child(callout_group)
	var traffic_group := Control.new()
	traffic_group.name = "TrafficActions"
	traffic_group.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	content.add_child(traffic_group)

	var button_w := 390.0 * sx
	var button_h := 76.0 * sy
	var gap := 18.0 * sx
	_hud_button(patrol_group, "上车 / 下车", Vector2(0,0), Vector2(button_w,button_h), func(): _set_vehicle_mode(not _in_vehicle), patrol_group)
	_hud_button(patrol_group, "警灯 / 警笛", Vector2(button_w+gap,0), Vector2(button_w,button_h), func(): _vehicle.call("toggle_emergency_lights"); _vehicle.call("toggle_siren"), patrol_group)
	_hud_button(patrol_group, "呼叫新警情", Vector2(0,button_h+gap), Vector2(button_w,button_h), func(): DispatchManager.create_callout(), patrol_group)
	_hud_button(patrol_group, "请求警员支援", Vector2(button_w+gap,button_h+gap), Vector2(button_w,button_h), func(): BackupManager.request_backup(_player.global_position, 2), patrol_group)
	_hud_button(patrol_group, "打开 / 关闭后备箱", Vector2(0,(button_h+gap)*2), Vector2(button_w,button_h), func(): _trunk.call("close_trunk") if _trunk.get("trunk_open") else _trunk.call("open_trunk"), patrol_group)
	_hud_button(patrol_group, "放置交通锥", Vector2(button_w+gap,(button_h+gap)*2), Vector2(button_w,button_h), func(): _trunk.call("deploy_cone", _player.global_position + Vector3(0,0,-2)), patrol_group)

	_hud_button(callout_group, "接受警情", Vector2(0,0), Vector2(button_w,button_h), _accept_current_callout, callout_group)
	_hud_button(callout_group, "拒绝警情", Vector2(button_w+gap,0), Vector2(button_w,button_h), _decline_current_callout, callout_group)
	_hud_button(callout_group, "开始追捕", Vector2(0,button_h+gap), Vector2(button_w,button_h), _request_pursuit, callout_group)
	_hud_button(callout_group, "呼叫直升机", Vector2(button_w+gap,button_h+gap), Vector2(button_w,button_h), _toggle_air_support, callout_group)
	_hud_button(callout_group, "结束当前警情", Vector2(0,(button_h+gap)*2), Vector2(button_w,button_h), func(): DispatchManager.resolve_active_callout(), callout_group)

	_hud_button(traffic_group, "开始 / 结束拦停", Vector2(0,0), Vector2(button_w,button_h), _request_traffic_stop, traffic_group)
	_hud_button(traffic_group, "警告驾驶员", Vector2(button_w+gap,0), Vector2(button_w,button_h), _issue_warning, traffic_group)
	_hud_button(traffic_group, "开具罚单", Vector2(0,button_h+gap), Vector2(button_w,button_h), _issue_citation, traffic_group)
	_hud_button(traffic_group, "拘留嫌疑人", Vector2(button_w+gap,button_h+gap), Vector2(button_w,button_h), func(): _suspect.call("detain"), traffic_group)
	_hud_button(traffic_group, "请求拖车", Vector2(0,(button_h+gap)*2), Vector2(button_w,button_h), func(): TowManager.request_tow(_traffic_vehicle), traffic_group)

	var groups := [patrol_group, callout_group, traffic_group]
	var show_group := func(index: int) -> void:
		for i in range(groups.size()):
			groups[i].visible = i == index
	patrol_group.visible = true
	callout_group.visible = false
	traffic_group.visible = false
	var patrol_tab := Button.new()
	patrol_tab.text = "巡逻"
	patrol_tab.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	patrol_tab.pressed.connect(func(): show_group.call(0))
	tab_bar.add_child(patrol_tab)
	var callout_tab := Button.new()
	callout_tab.text = "警情"
	callout_tab.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	callout_tab.pressed.connect(func(): show_group.call(1))
	tab_bar.add_child(callout_tab)
	var traffic_tab := Button.new()
	traffic_tab.text = "交通执法"
	traffic_tab.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	traffic_tab.pressed.connect(func(): show_group.call(2))
	tab_bar.add_child(traffic_tab)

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
