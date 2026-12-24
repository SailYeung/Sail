extends Node3D

const PLAYER_SCRIPT = preload("res://scripts/player.gd")
var player: CharacterBody3D
var hud: CanvasLayer
var status_label: Label
var mission_label: Label
var cars: Array[CharacterBody3D] = []
var active_car: CharacterBody3D
var wanted := 0
var cash := 250
var mission_stage := 0
var civilians: Array[Node3D] = []
var traffic_stop_active := false
var checked_civilian: Node3D
var pursuit_target: Node3D
var stopped_car: CharacterBody3D
var dispatch_message := "单位 1-ADAM-12：待命中"
var siren_enabled := false
var police_light_left: MeshInstance3D
var police_light_right: MeshInstance3D
var siren_clock := 0.0
var stopped_car_checked := false

func _ready() -> void:
	_setup_environment()
	_build_city()
	_spawn_player()
	_build_hud()
	_update_hud()

func _setup_environment() -> void:
	var world_env := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	env.sky = Sky.new()
	env.sky.sky_material = ProceduralSkyMaterial.new()
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.68, 0.75, 0.88)
	env.ambient_light_energy = 0.8
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	world_env.environment = env
	add_child(world_env)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -32, 0)
	sun.light_energy = 1.25
	sun.shadow_enabled = true
	add_child(sun)

func _mat(color: Color, rough := 0.85, metallic := 0.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = color
	m.roughness = rough
	m.metallic = metallic
	return m

func _box(parent: Node3D, size: Vector3, pos: Vector3, material: Material, collision := true) -> MeshInstance3D:
	var body := StaticBody3D.new() if collision else Node3D.new()
	body.position = pos
	parent.add_child(body)
	var mesh := BoxMesh.new()
	mesh.size = size
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = material
	body.add_child(mi)
	if collision:
		var shape := CollisionShape3D.new()
		var box := BoxShape3D.new()
		box.size = size
		shape.shape = box
		body.add_child(shape)
	return mi

func _build_city() -> void:
	var ground := _mat(Color(0.19, 0.31, 0.24))
	_box(self, Vector3(520, 1, 520), Vector3(0, -0.55, 0), ground)
	var road := _mat(Color(0.075, 0.082, 0.09))
	var sidewalk := _mat(Color(0.48, 0.48, 0.45))
	for x in range(-4, 5):
		_box(self, Vector3(13, 0.08, 520), Vector3(x * 58, 0.02, 0), road, false)
		_box(self, Vector3(2.2, 0.18, 520), Vector3(x * 58 - 7.6, 0.04, 0), sidewalk, false)
		_box(self, Vector3(2.2, 0.18, 520), Vector3(x * 58 + 7.6, 0.04, 0), sidewalk, false)
	for z in range(-4, 5):
		_box(self, Vector3(520, 0.08, 13), Vector3(0, 0.025, z * 58), road, false)
		_box(self, Vector3(520, 0.18, 2.2), Vector3(0, 0.04, z * 58 - 7.6), sidewalk, false)
		_box(self, Vector3(520, 0.18, 2.2), Vector3(0, 0.04, z * 58 + 7.6), sidewalk, false)
	var palette := [Color(0.72,0.55,0.38), Color(0.57,0.62,0.67), Color(0.78,0.72,0.57), Color(0.42,0.52,0.58), Color(0.72,0.43,0.34)]
	var rng := RandomNumberGenerator.new()
	rng.seed = 6419
	for gx in range(-4, 4):
		for gz in range(-4, 4):
			if rng.randf() < 0.16:
				continue
			var h := rng.randf_range(9, 38)
			var w := rng.randf_range(19, 31)
			var d := rng.randf_range(19, 31)
			var p := Vector3(gx * 58 + rng.randf_range(-8,8), h * 0.5, gz * 58 + rng.randf_range(-8,8))
			var building := _box(self, Vector3(w,h,d), p, _mat(palette[rng.randi_range(0,palette.size()-1)]))
			building.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
			for floor_i in range(1, int(h / 3.8)):
				var stripe := _box(self, Vector3(w + 0.08, 0.13, d + 0.08), p + Vector3(0, -h*0.5 + floor_i*3.8, 0), _mat(Color(0.22,0.28,0.32)), false)
			_add_tree(Vector3(gx*58 + 19, 0, gz*58 + 18), rng)
	_add_tree(Vector3(-205,0,190), rng)
	# Coastal water and sandy edge
	_box(self, Vector3(110, 0.35, 520), Vector3(265, -0.15, 0), _mat(Color(0.04,0.36,0.55),0.22,0.18), false)
	_box(self, Vector3(16, 0.12, 520), Vector3(205, -0.05, 0), _mat(Color(0.83,0.72,0.52)), false)
	_spawn_car(Vector3(2, 0.7, 4), 3)
	_spawn_car(Vector3(-15, 0.7, 28), 1)
	_spawn_car(Vector3(62, 0.7, 15), 2)
	_spawn_civilian(Vector3(7, 0, 7), Color(0.55,0.24,0.16))
	_spawn_civilian(Vector3(-24, 0, 9), Color(0.18,0.42,0.28))
	_spawn_civilian(Vector3(48, 0, -12), Color(0.55,0.48,0.18))

func _add_tree(p: Vector3, rng: RandomNumberGenerator) -> void:
	var trunk := _mat(Color(0.28,0.17,0.1))
	var leaves := _mat(Color(0.12,0.32,0.18))
	_box(self, Vector3(0.7,3.2,0.7), p + Vector3(0,1.6,0), trunk, false)
	var crown := MeshInstance3D.new()
	var sphere := SphereMesh.new()
	sphere.radius = rng.randf_range(1.7,2.5)
	sphere.height = sphere.radius * 2.0
	crown.mesh = sphere
	crown.material_override = leaves
	crown.position = p + Vector3(0,4.1,0)
	add_child(crown)

func _spawn_player() -> void:
	player = CharacterBody3D.new()
	player.name = "Player"
	player.position = Vector3(0, 1.1, 0)
	player.set_script(PLAYER_SCRIPT)
	add_child(player)
	var cam := Camera3D.new()
	cam.name = "FollowCamera"
	cam.position = Vector3(0, 4.5, 8.5)
	cam.rotation_degrees = Vector3(-17, 0, 0)
	player.add_child(cam)
	cam.current = true

func _spawn_car(pos: Vector3, color_index: int) -> void:
	var car := CharacterBody3D.new()
	car.name = "StreetCar"
	car.position = pos
	car.set_meta("speed", 0.0)
	car.set_meta("is_police", color_index == 3)
	car.set_meta("ai_traffic", color_index != 3)
	car.set_meta("stopped", false)
	car.set_meta("cruise_speed", 5.0 + float(color_index) * 2.0)
	car.set_meta("speeding", color_index == 2)
	add_child(car)
	var colors := [Color(0.75,0.12,0.08), Color(0.08,0.2,0.65), Color(0.82,0.72,0.18), Color(0.08,0.09,0.11)]
	var body := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = Vector3(2.2,0.85,4.2)
	body.mesh = mesh
	body.material_override = _mat(colors[color_index],0.32,0.35)
	body.position.y = 0.55
	car.add_child(body)
	var cabin := MeshInstance3D.new()
	var cabmesh := BoxMesh.new()
	cabmesh.size = Vector3(1.75,0.75,1.9)
	cabin.mesh = cabmesh
	cabin.material_override = _mat(Color(0.12,0.2,0.25),0.18,0.2)
	cabin.position = Vector3(0,1.25,-0.25)
	car.add_child(cabin)
	if color_index == 3:
		var side_white := _mat(Color(0.88,0.9,0.92),0.42)
		_box(car, Vector3(0.07,0.42,1.95), Vector3(-1.12,0.65,0.0), side_white, false)
		_box(car, Vector3(0.07,0.42,1.95), Vector3(1.12,0.65,0.0), side_white, false)
		var lightbar := MeshInstance3D.new()
		var bar_mesh := BoxMesh.new()
		bar_mesh.size = Vector3(1.25, 0.16, 0.32)
		lightbar.mesh = bar_mesh
		lightbar.position = Vector3(0, 1.68, -0.25)
		lightbar.material_override = _mat(Color(0.12,0.14,0.18),0.3)
		car.add_child(lightbar)
		police_light_left = MeshInstance3D.new()
		var red_mesh := BoxMesh.new()
		red_mesh.size = Vector3(0.48,0.2,0.3)
		police_light_left.mesh = red_mesh
		police_light_left.position = Vector3(-0.31,1.7,-0.25)
		police_light_left.material_override = _mat(Color(0.9,0.02,0.015),0.25)
		car.add_child(police_light_left)
		police_light_right = MeshInstance3D.new()
		var blue_mesh := BoxMesh.new()
		blue_mesh.size = Vector3(0.48,0.2,0.3)
		police_light_right.mesh = blue_mesh
		police_light_right.position = Vector3(0.31,1.7,-0.25)
		police_light_right.material_override = _mat(Color(0.015,0.12,0.95),0.25)
		car.add_child(police_light_right)
	var shape := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = Vector3(2.2,1.4,4.2)
	shape.shape = box
	shape.position.y = 0.7
	car.add_child(shape)
	cars.append(car)

func _build_hud() -> void:
	hud = CanvasLayer.new()
	add_child(hud)
	var panel := ColorRect.new()
	panel.color = Color(0.025,0.04,0.06,0.78)
	panel.position = Vector2(18,18)
	panel.size = Vector2(300,88)
	hud.add_child(panel)
	status_label = Label.new()
	status_label.position = Vector2(30,25)
	status_label.add_theme_font_size_override("font_size",22)
	panel.add_child(status_label)
	mission_label = Label.new()
	mission_label.position = Vector2(30,57)
	mission_label.add_theme_font_size_override("font_size",15)
	panel.add_child(mission_label)
	_add_touch_button("↑", Vector2(94, -178), "move_forward")
	_add_touch_button("↓", Vector2(94, -72), "move_back")
	_add_touch_button("←", Vector2(38, -125), "move_left")
	_add_touch_button("→", Vector2(150, -125), "move_right")
	_add_touch_button("跑", Vector2(222, -178), "sprint")
	_add_touch_button("跳", Vector2(-170, -132), "jump")
	_add_touch_button("上车", Vector2(-170, -59), "interact")
	_add_touch_button("警灯", Vector2(-250, -278), "siren")
	_add_touch_button("电台", Vector2(-250, -205), "radio")
	_add_touch_button("拦停", Vector2(-250, -132), "traffic_stop")
	_add_touch_button("罚单", Vector2(-330, -59), "ticket")
	_add_touch_button("查验", Vector2(-330, -132), "check")
	_add_touch_button("逮捕", Vector2(-250, -59), "arrest")

func _add_touch_button(label_text: String, offset: Vector2, action: String) -> void:
	var b := Button.new()
	b.text = label_text
	b.custom_minimum_size = Vector2(68, 64)
	b.size = Vector2(68, 64)
	b.anchor_left = 1.0 if offset.x < 0 else 0.0
	b.anchor_right = 1.0 if offset.x < 0 else 0.0
	b.anchor_top = 1.0
	b.anchor_bottom = 1.0
	b.position = offset
	b.add_theme_font_size_override("font_size", 20)
	b.focus_mode = Control.FOCUS_NONE
	b.mouse_filter = Control.MOUSE_FILTER_STOP
	b.modulate = Color(1, 1, 1, 0.94)
	hud.add_child(b)
	# Tap actions are called directly so they work reliably on touchscreens.
	if action == "siren":
		b.pressed.connect(_toggle_siren)
	elif action == "radio":
		b.pressed.connect(_radio_call)
	elif action == "traffic_stop":
		b.pressed.connect(_start_traffic_stop)
	elif action == "check":
		b.pressed.connect(_check_nearby)
	elif action == "ticket":
		b.pressed.connect(_issue_ticket)
	elif action == "arrest":
		b.pressed.connect(_arrest_nearby)
	elif action == "interact":
		b.pressed.connect(_toggle_vehicle)
	else:
		b.button_down.connect(func(): Input.action_press(action))
		b.button_up.connect(func(): Input.action_release(action))

func _update_hud() -> void:
	status_label.text = "VICE CITY POLICE   $%d   ★ %d" % [cash, wanted]
	if active_car:
		mission_label.text = "驾驶巡逻车  ·  点击「上车」下车"
	else:
		mission_label.text = "徒步巡逻  ·  点击电台接收任务"
	if traffic_stop_active:
		mission_label.text = "交通拦查进行中  ·  靠近目标后点击逮捕"
	if dispatch_message != "":
		mission_label.text += "\n" + dispatch_message

func _process(delta: float) -> void:
	_update_traffic(delta)
	_update_pursuit(delta)
	if siren_enabled:
		siren_clock += delta
		var red_on := fmod(siren_clock, 0.5) < 0.25
		if is_instance_valid(police_light_left):
			police_light_left.visible = red_on
		if is_instance_valid(police_light_right):
			police_light_right.visible = not red_on
	if Input.is_action_just_pressed("interact"):
		_toggle_vehicle()
	if active_car and is_instance_valid(active_car):
		var steer := Input.get_action_strength("move_left") - Input.get_action_strength("move_right")
		var throttle := Input.get_action_strength("move_forward") - Input.get_action_strength("move_back")
		var speed: float = active_car.get_meta("speed")
		speed = move_toward(speed, throttle * 28.0, delta * (18.0 if throttle != 0 else 10.0))
		active_car.set_meta("speed", speed)
		active_car.rotate_y(steer * delta * clamp(abs(speed) / 7.0,0.0,1.6))
		active_car.velocity = -active_car.global_transform.basis.z * speed
		active_car.move_and_slide()
		if player:
			player.global_position = active_car.global_position + Vector3(0,1.0,0)
			player.global_rotation.y = active_car.global_rotation.y
	_update_hud()

func _toggle_vehicle() -> void:
	if active_car:
		player.global_position = active_car.global_position + active_car.global_transform.basis.x * 2.2 + Vector3.UP
		active_car = null
		player.visible = true
		return
	var nearest: CharacterBody3D
	var best := 5.5
	for car in cars:
		var d := player.global_position.distance_to(car.global_position)
		if d < best:
			best = d
			nearest = car
	if nearest:
		active_car = nearest
		player.visible = false
		mission_stage = 1

func _spawn_civilian(pos: Vector3, color: Color) -> void:
	var npc := Node3D.new()
	npc.name = "Civilian"
	npc.position = pos
	add_child(npc)
	var body := MeshInstance3D.new()
	var capsule := CapsuleMesh.new()
	capsule.radius = 0.34
	capsule.height = 1.75
	body.mesh = capsule
	body.material_override = _mat(color)
	body.position.y = 0.88
	npc.add_child(body)
	var head := MeshInstance3D.new()
	var sphere := SphereMesh.new()
	sphere.radius = 0.23
	sphere.height = 0.46
	head.mesh = sphere
	head.material_override = _mat(Color(0.68,0.48,0.34))
	head.position.y = 1.9
	npc.add_child(head)
	npc.set_meta("suspect", civilians.is_empty())
	npc.set_meta("checked", false)
	civilians.append(npc)

func _radio_call() -> void:
	dispatch_message = "电台：收到，正在查询附近警情。"
	if mission_stage == 0:
		mission_stage = 1
		dispatch_message = "调度：市中心报告可疑车辆，前往现场进行交通检查。"
	else:
		dispatch_message = "调度：保持巡逻，注意周边情况。"

func _start_traffic_stop() -> void:
	var nearest_distance := 12.0
	var nearest_car: CharacterBody3D
	for car in cars:
		var d := player.global_position.distance_to(car.global_position)
		if d < nearest_distance and car != active_car and not car.get_meta("is_police", false) and not car.get_meta("stopped", false):
			nearest_distance = d
			nearest_car = car
	if nearest_car:
		traffic_stop_active = true
		stopped_car = nearest_car
		stopped_car_checked = false
		stopped_car.set_meta("stopped", true)
		stopped_car.set_meta("speed", 0.0)
		dispatch_message = "交通拦查：目标车辆已停车。靠近驾驶员后点击「查验」。"
	else:
		dispatch_message = "电台：附近没有可拦查车辆，请靠近道路上的车辆。"


func _check_stopped_vehicle() -> void:
	if not traffic_stop_active or not is_instance_valid(stopped_car):
		dispatch_message = "查验：请先使用「拦停」截停一辆民用车辆。"
		return
	if player.global_position.distance_to(stopped_car.global_position) > 8.0:
		dispatch_message = "查验：请走近被拦停车辆的驾驶位。"
		return
	stopped_car_checked = true
	if stopped_car.get_meta("speeding", false):
		dispatch_message = "车辆查询：发现超速记录，可以点击「罚单」开具罚单。"
	else:
		dispatch_message = "车辆查询：未发现超速记录，请礼貌提醒后放行。"

func _issue_ticket() -> void:
	if not traffic_stop_active or not is_instance_valid(stopped_car):
		dispatch_message = "罚单：当前没有正在处理的拦停车辆。"
		return
	if not stopped_car_checked:
		dispatch_message = "罚单：请先靠近车辆并点击「查验」。"
		return
	if stopped_car.get_meta("speeding", false):
		cash += 100
		dispatch_message = "执法记录：超速罚单已开具，获得 $100。车辆已放行。"
	else:
		dispatch_message = "执法记录：没有发现可处罚的违规，请放行车辆。"
	stopped_car.set_meta("stopped", false)
	traffic_stop_active = false
	stopped_car = null
	stopped_car_checked = false

func _nearest_civilian(max_distance: float) -> Node3D:
	var nearest: Node3D
	var best := max_distance
	for npc in civilians:
		if not is_instance_valid(npc):
			continue
		var d := player.global_position.distance_to(npc.global_position)
		if d < best:
			best = d
			nearest = npc
	return nearest

func _check_nearby() -> void:
	if traffic_stop_active and is_instance_valid(stopped_car) and player.global_position.distance_to(stopped_car.global_position) <= 8.0:
		_check_stopped_vehicle()
		return
	var nearest := _nearest_civilian(5.0)
	if not nearest:
		dispatch_message = "查验：请靠近行人或驾驶员。"
		return
	nearest.set_meta("checked", true)
	checked_civilian = nearest
	if nearest.get_meta("suspect", false):
		pursuit_target = nearest
		wanted = maxi(wanted, 1)
		dispatch_message = "查验结果：发现通缉嫌疑人！目标正在逃跑，立即追捕。"
	else:
		dispatch_message = "查验结果：身份正常，没有发现违法行为。"

func _arrest_nearby() -> void:
	var nearest := _nearest_civilian(2.4)
	if not nearest:
		dispatch_message = "追捕中：继续靠近嫌疑人，再点击「逮捕」。"
		return
	if not nearest.get_meta("checked", false):
		dispatch_message = "请先点击「查验」核实身份。"
		return
	if not nearest.get_meta("suspect", false):
		dispatch_message = "查验无异常：该人员已被释放。"
		return
	civilians.erase(nearest)
	nearest.queue_free()
	pursuit_target = null
	checked_civilian = null
	cash += 250
	wanted = 0
	dispatch_message = "追捕成功：嫌疑人已控制，获得 $250。"

func _update_traffic(delta: float) -> void:
	for car in cars:
		if not is_instance_valid(car) or car == active_car:
			continue
		if not car.get_meta("ai_traffic", false) or car.get_meta("stopped", false):
			continue
		var cruise: float = car.get_meta("cruise_speed")
		car.velocity = -car.global_transform.basis.z * cruise
		car.move_and_slide()
		if abs(car.global_position.z) > 245.0:
			car.global_position.z = -sign(car.global_position.z) * 235.0

func _update_pursuit(delta: float) -> void:
	if not is_instance_valid(pursuit_target):
		pursuit_target = null
		return
	if player == null or active_car != null:
		return
	var away := pursuit_target.global_position - player.global_position
	away.y = 0.0
	if away.length() > 0.1:
		pursuit_target.global_position += away.normalized() * 4.2 * delta
		pursuit_target.look_at(pursuit_target.global_position + away.normalized(), Vector3.UP)

func _toggle_siren() -> void:
	siren_enabled = not siren_enabled
	if not police_light_left or not police_light_right:
		dispatch_message = "电台：当前没有可用的巡逻警车灯组。"
		siren_enabled = false
		return
	police_light_left.visible = siren_enabled
	police_light_right.visible = siren_enabled
	dispatch_message = "警灯与警笛已开启。" if siren_enabled else "警灯与警笛已关闭。"
