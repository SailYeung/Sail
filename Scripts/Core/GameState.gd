extends Node
## Persistent session state shared by police gameplay systems.

signal player_mode_changed(mode: String)
signal player_position_changed(position: Vector3)

enum PlayerMode { ON_FOOT, IN_POLICE_VEHICLE }

var player_mode: PlayerMode = PlayerMode.ON_FOOT
var current_district: String = "Central District"
var wanted_level: int = 0
var active_incident_id: String = ""

func set_player_mode(mode: PlayerMode) -> void:
	if player_mode == mode:
		return
	player_mode = mode
	player_mode_changed.emit("vehicle" if mode == PlayerMode.IN_POLICE_VEHICLE else "on_foot")

func set_player_position(position: Vector3) -> void:
	player_position_changed.emit(position)
