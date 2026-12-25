extends Node3D
## Deployable patrol trunk equipment: cones and extinguisher proxy.

signal equipment_deployed(kind: String)
var trunk_open := false
var inventory := {"traffic_cones": 6, "fire_extinguisher": 1}
var _lid: Node3D

func _ready() -> void:
	_lid = Node3D.new()
	_lid.name = "TrunkLid"
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = Vector3(1.7, 0.12, 0.65)
	mesh.mesh = box
	var paint := StandardMaterial3D.new()
	paint.albedo_color = Color(0.045, 0.07, 0.12)
	mesh.material_override = paint
	_lid.add_child(mesh)
	_lid.position = Vector3(0, 0.48, 2.05)
	add_child(_lid)

func open_trunk() -> void:
	trunk_open = true
	_lid.rotation_degrees.x = -62.0

func close_trunk() -> void:
	trunk_open = false
	_lid.rotation_degrees.x = 0.0

func deploy_cone(at_position: Vector3) -> bool:
	if not trunk_open or inventory.traffic_cones <= 0: return false
	inventory.traffic_cones -= 1
	var cone := MeshInstance3D.new()
	var mesh := CylinderMesh.new()
	mesh.top_radius = 0.04
	mesh.bottom_radius = 0.28
	mesh.height = 0.65
	cone.mesh = mesh
	var material := StandardMaterial3D.new()
	material.albedo_color = Color(1.0, 0.28, 0.025)
	cone.material_override = material
	cone.global_position = at_position + Vector3.UP * 0.32
	get_tree().current_scene.add_child(cone)
	equipment_deployed.emit("Traffic cone")
	return true

func deploy_extinguisher(at_position: Vector3) -> bool:
	if not trunk_open or inventory.fire_extinguisher <= 0: return false
	inventory.fire_extinguisher -= 1
	equipment_deployed.emit("Fire extinguisher")
	return true
