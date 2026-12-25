extends Control
## Top-down minimap centered on the player with incident and road route overlays.
@export var world_half_width := 520.0
@export var world_half_depth := 430.0
var player: Node3D
var target_position := Vector3.ZERO
var has_target := false
var route_points: Array[Vector3] = []

func set_incident(position: Vector3, enabled: bool) -> void:
	target_position = position
	has_target = enabled
	queue_redraw()

func set_route(points: Array[Vector3]) -> void:
	route_points = points
	queue_redraw()

func _process(_delta: float) -> void:
	queue_redraw()

func _map_point(world_position: Vector3) -> Vector2:
	var focus := player.global_position if is_instance_valid(player) else Vector3.ZERO
	var center := size * 0.5
	return center + Vector2((world_position.x - focus.x) / world_half_width * center.x, (world_position.z - focus.z) / world_half_depth * center.y)

func _draw() -> void:
	draw_rect(Rect2(Vector2.ZERO, size), Color(0.025, 0.045, 0.065, 0.86), true)
	draw_rect(Rect2(Vector2.ZERO, size), Color(0.55, 0.7, 0.82, 0.9), false, 3.0)
	var center := size * 0.5
	for i in range(1, 4):
		var offset := float(i) * size.x / 4.0
		draw_line(Vector2(offset, 0), Vector2(offset, size.y), Color(0.25, 0.34, 0.4, 0.45), 1.0)
		draw_line(Vector2(0, offset), Vector2(size.x, offset), Color(0.25, 0.34, 0.4, 0.45), 1.0)
	if route_points.size() > 1:
		var route_draw := PackedVector2Array()
		for point in route_points:
			route_draw.append(_map_point(point))
		draw_polyline(route_draw, Color(0.95, 0.72, 0.18, 0.9), 3.0, true)
	if has_target:
		draw_circle(_map_point(target_position), 6.0, Color(1.0, 0.25, 0.12))
	draw_circle(center, 7.0, Color(0.2, 0.85, 1.0))
