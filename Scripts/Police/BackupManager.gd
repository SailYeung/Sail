extends Node
## On-demand backup units. No units are dispatched unless requested.

signal backup_dispatched(unit: Node3D)
var units: Array[Node3D] = []

func request_backup(position: Vector3, count := 2) -> Array[Node3D]:
	var created: Array[Node3D] = []
	for index in range(clampi(count, 1, 4)):
		var officer := CharacterBody3D.new()
		officer.name = "BackupOfficer"
		officer.position = position + Vector3((index + 1) * 2.0, 0.2, 5.0)
		var mesh := MeshInstance3D.new()
		var capsule := CapsuleMesh.new()
		capsule.radius = 0.34
		capsule.height = 1.7
		mesh.mesh = capsule
		var material := StandardMaterial3D.new()
		material.albedo_color = Color(0.06, 0.1, 0.2)
		mesh.material_override = material
		officer.add_child(mesh)
		var collision := CollisionShape3D.new()
		var shape := CapsuleShape3D.new()
		collision.shape = shape
		officer.add_child(collision)
		get_tree().current_scene.add_child(officer)
		units.append(officer)
		created.append(officer)
		backup_dispatched.emit(officer)
	return created
