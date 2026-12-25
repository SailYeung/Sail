extends Node
## Traffic-stop lifecycle with offline MDT lookup and citation/warning outcome.

signal session_started(vehicle: Node3D)
signal record_returned(record: Dictionary)
signal citation_issued(record: Dictionary)
signal session_ended()

var active_vehicle: Node3D
var active := false
var driver_record: Dictionary = {}
var outcome := ""

func begin(vehicle: Node3D, lookup_key := "PLATE-7KPD219") -> bool:
	if active or not is_instance_valid(vehicle): return false
	active = true
	active_vehicle = vehicle
	driver_record = {}
	outcome = ""
	vehicle.call("request_traffic_stop")
	session_started.emit(vehicle)
	query_driver(lookup_key)
	return true

func query_driver(lookup_key: String) -> Dictionary:
	if not active: return {}
	driver_record = MDTDatabase.lookup(lookup_key)
	record_returned.emit(driver_record)
	return driver_record

func issue_warning() -> bool:
	if not active: return false
	outcome = "Warning"
	citation_issued.emit({"outcome":outcome,"record":driver_record})
	return true

func issue_citation(reason := "Traffic violation") -> bool:
	if not active: return false
	outcome = "Citation"
	var record := {"outcome":outcome,"reason":reason,"driver":driver_record}
	citation_issued.emit(record)
	return true

func end_session() -> void:
	if not active: return
	if is_instance_valid(active_vehicle):
		active_vehicle.call("release_traffic_stop")
	active_vehicle = null
	active = false
	driver_record = {}
	session_ended.emit()
