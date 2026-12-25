extends Node
## Tow/recovery request lifecycle. Vehicle despawn is deferred until confirmed.

signal tow_requested(vehicle: Node3D)
signal tow_completed(vehicle_name: String)
var pending_vehicle: Node3D

func request_tow(vehicle: Node3D) -> bool:
	if not is_instance_valid(vehicle) or is_instance_valid(pending_vehicle): return false
	pending_vehicle = vehicle
	tow_requested.emit(vehicle)
	return true

func complete_tow() -> bool:
	if not is_instance_valid(pending_vehicle): return false
	var vehicle_name := pending_vehicle.name
	pending_vehicle.queue_free()
	pending_vehicle = null
	tow_completed.emit(vehicle_name)
	return true
