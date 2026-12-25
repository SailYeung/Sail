extends Node
## Optional, player-controlled police dispatch. No shifts or forced call acceptance.

signal callout_created(callout: Dictionary)
signal callout_updated(callout: Dictionary)
signal callout_removed(callout_id: String)

const CALLOUT_TYPES: Array[String] = [
	"Traffic collision", "Speeding complaint", "Disabled vehicle",
	"Noise complaint", "Shop theft report", "Suspicious activity"
]

var pending_callouts: Array[Dictionary] = []
var active_callout: Dictionary = {}
var _next_id: int = 1

func create_callout(kind: String = "") -> Dictionary:
	var selected_kind := kind
	if selected_kind.is_empty():
		selected_kind = CALLOUT_TYPES[randi() % CALLOUT_TYPES.size()]
	var callout := {
		"id": "MP-%04d" % _next_id,
		"type": selected_kind,
		"status": "pending",
		"position": Vector3(randf_range(-80.0, 80.0), 0.0, randf_range(-80.0, 80.0)),
		"created_at": Time.get_ticks_msec()
	}
	_next_id += 1
	pending_callouts.append(callout)
	callout_created.emit(callout)
	return callout

func accept_callout(callout_id: String) -> bool:
	for index in range(pending_callouts.size()):
		var callout: Dictionary = pending_callouts[index]
		if callout.id == callout_id:
			if not active_callout.is_empty():
				return false
			callout.status = "active"
			active_callout = callout
			pending_callouts.remove_at(index)
			GameState.active_incident_id = callout_id
			callout_updated.emit(active_callout)
			return true
	return false

func decline_callout(callout_id: String) -> bool:
	for index in range(pending_callouts.size()):
		if pending_callouts[index].id == callout_id:
			pending_callouts.remove_at(index)
			callout_removed.emit(callout_id)
			return true
	return false

func mark_on_scene() -> void:
	if active_callout.is_empty():
		return
	active_callout.status = "on_scene"
	callout_updated.emit(active_callout)

func resolve_active_callout() -> void:
	if active_callout.is_empty():
		return
	var resolved_id: String = active_callout.id
	active_callout.clear()
	GameState.active_incident_id = ""
	callout_removed.emit(resolved_id)
