extends Node3D
## Stream world-space district GLB chunks around the active player.

@export_range(0, 2, 1) var keep_radius := 1
@export var district_width := 320.0
@export var district_depth := 260.0
var _loaded: Dictionary = {}
var _last_center := Vector2i(-99, -99)

func update_focus(position: Vector3) -> void:
	var center_x := clampi(int(floor((position.x + 480.0) / district_width)), 0, 2)
	var center_z := clampi(int(floor((position.z + 390.0) / district_depth)), 0, 2)
	var center := Vector2i(center_x, center_z)
	if center == _last_center: return
	_last_center = center
	var wanted: Dictionary = {}
	for x in range(maxi(0, center_x - keep_radius), mini(3, center_x + keep_radius + 1)):
		for z in range(maxi(0, center_z - keep_radius), mini(3, center_z + keep_radius + 1)):
			var key := "%d_%d" % [x, z]
			wanted[key] = true
			if not _loaded.has(key):
				_load_chunk(x, z, key)
	for key in _loaded.keys():
		if not wanted.has(key):
			_loaded[key].queue_free()
			_loaded.erase(key)

func _load_chunk(x: int, z: int, key: String) -> void:
	var path := "res://Assets/Generated/Districts/District_%d_%d.glb" % [x, z]
	if not ResourceLoader.exists(path): return
	var packed := load(path) as PackedScene
	if packed == null: return
	var chunk := packed.instantiate()
	chunk.name = "District_%s" % key
	add_child(chunk)
	_add_static_collisions(chunk)
	_loaded[key] = chunk

func _add_static_collisions(node: Node) -> void:
	for child in node.get_children():
		if child is MeshInstance3D and child.mesh:
			child.create_trimesh_collision()
		else:
			_add_static_collisions(child)
