extends Control
## Touch-first analog joystick. Returns a normalized vector in [-1, 1].

@export_range(30.0, 180.0, 1.0) var radius: float = 86.0
@export_range(0.0, 1.0, 0.01) var deadzone: float = 0.12
var _touch_index: int = -1
var _output: Vector2 = Vector2.ZERO
var _knob_offset: Vector2 = Vector2.ZERO

func get_output() -> Vector2:
	return _output

func _gui_input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		if event.pressed and _touch_index == -1:
			_touch_index = event.index
			_update_stick(_to_local_touch(event.position))
			accept_event()
		elif not event.pressed and event.index == _touch_index:
			_reset_stick()
			accept_event()
	elif event is InputEventScreenDrag and event.index == _touch_index:
		_update_stick(_to_local_touch(event.position))
		accept_event()

func _to_local_touch(screen_position: Vector2) -> Vector2:
	return get_global_transform_with_canvas().affine_inverse() * screen_position

func _update_stick(local_position: Vector2) -> void:
	var center := size * 0.5
	_knob_offset = (local_position - center).limit_length(radius)
	_output = Vector2(_knob_offset.x / radius, _knob_offset.y / radius)
	if _output.length() < deadzone:
		_output = Vector2.ZERO
	queue_redraw()

func _reset_stick() -> void:
	_touch_index = -1
	_output = Vector2.ZERO
	_knob_offset = Vector2.ZERO
	queue_redraw()

func _draw() -> void:
	var center := size * 0.5
	draw_circle(center, radius, Color(0.03, 0.05, 0.08, 0.42))
	draw_arc(center, radius, 0.0, TAU, 48, Color(0.85, 0.9, 1.0, 0.55), 3.0)
	draw_circle(center + _knob_offset, radius * 0.36, Color(0.85, 0.9, 1.0, 0.68))
