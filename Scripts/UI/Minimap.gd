extends Control
## Compact top-down patrol minimap with player, active incident and pursuit last-known marker.
@export var world_half_width := 120.0
@export var world_half_depth := 110.0
var player: Node3D
var target_position := Vector3.ZERO
var has_target := false

func set_incident(position: Vector3, enabled: bool) -> void:
	target_position = position
	has_target = enabled
	queue_redraw()

func _process(_delta: float) -> void:
	queue_redraw()

func _draw() -> void:
	draw_rect(Rect2(Vector2.ZERO, size), Color(0.025, 0.045, 0.065, 0.82), true)
	draw_rect(Rect2(Vector2.ZERO, size), Color(0.55, 0.7, 0.82, 0.9), false, 3.0)
	var center := size * 0.5
	for i in range(1, 4):
		var offset := float(i) * size.x / 4.0
		draw_line(Vector2(offset, 0), Vector2(offset, size.y), Color(0.25, 0.34, 0.4, 0.45), 1.0)
		draw_line(Vector2(0, offset), Vector2(size.x, offset), Color(0.25, 0.34, 0.4, 0.45), 1.0)
	if is_instance_valid(player):
		var p := player.global_position
		var px := center.x + (p.x / world_half_width) * center.x
		var py := center.y + (p.z / world_half_depth) * center.y
		draw_circle(Vector2(px, py), 7.0, Color(0.2, 0.85, 1.0))
	if has_target:
		var tx := center.x + (target_position.x / world_half_width) * center.x
		var ty := center.y + (target_position.z / world_half_depth) * center.y
		draw_circle(Vector2(tx, ty), 6.0, Color(1.0, 0.25, 0.12))
		if is_instance_valid(player):
			var p := player.global_position
			var px := center.x + (p.x / world_half_width) * center.x
			var py := center.y + (p.z / world_half_depth) * center.y
			draw_line(Vector2(px, py), Vector2(tx, ty), Color(1.0, 0.65, 0.15, 0.85), 2.0)
