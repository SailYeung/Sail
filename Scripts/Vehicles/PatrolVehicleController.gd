extends RigidBody3D
## First-pass patrol sedan physics proxy. Production chassis, suspension and wheel meshes replace this.

@export var engine_force: float = 10500.0
@export var steering_torque: float = 4200.0
@export var maximum_speed: float = 34.0
var throttle_input: float = 0.0
var steering_input: float = 0.0
var brake_input: float = 0.0
var emergency_lights_enabled: bool = false
var siren_enabled: bool = false
var _red_light: OmniLight3D
var _blue_light: OmniLight3D
var _flash_time: float = 0.0

func _ready() -> void:
	mass = 1450.0
	linear_damp = 0.45
	angular_damp = 3.0
	_red_light = get_node_or_null("RedEmergencyLight")
	_blue_light = get_node_or_null("BlueEmergencyLight")

func set_drive_input(throttle: float, steering: float, brake: float) -> void:
	throttle_input = clampf(throttle, -1.0, 1.0)
	steering_input = clampf(steering, -1.0, 1.0)
	brake_input = clampf(brake, 0.0, 1.0)

func toggle_emergency_lights() -> void:
	emergency_lights_enabled = not emergency_lights_enabled
	if not emergency_lights_enabled:
		_set_light_state(false, false)

func toggle_siren() -> void:
	siren_enabled = not siren_enabled

func _physics_process(delta: float) -> void:
	var forward := -global_basis.z
	var speed := linear_velocity.dot(forward)
	if absf(speed) < maximum_speed or signf(throttle_input) != signf(speed):
		apply_central_force(forward * throttle_input * engine_force)
	if absf(speed) > 0.8:
		apply_torque(Vector3.UP * steering_input * steering_torque * signf(speed))
	if brake_input > 0.0:
		linear_velocity = linear_velocity.move_toward(Vector3.ZERO, brake_input * 18.0 * delta)
		angular_velocity = angular_velocity.move_toward(Vector3.ZERO, brake_input * 3.0 * delta)
	if emergency_lights_enabled:
		_flash_time += delta
		var red_on := fmod(_flash_time, 0.5) < 0.25
		_set_light_state(red_on, not red_on)

func _set_light_state(red_on: bool, blue_on: bool) -> void:
	if is_instance_valid(_red_light):
		_red_light.visible = red_on
	if is_instance_valid(_blue_light):
		_blue_light.visible = blue_on
