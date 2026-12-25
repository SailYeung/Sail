extends Node
## Offline road-graph routing. Uses the generated MetroCity road network when present.

var nodes: Array = []
var ready := false

func _ready() -> void:
	var path := "res://Assets/Generated/RoadNetwork.json"
	if not FileAccess.file_exists(path):
		return
	var parsed := JSON.parse_string(FileAccess.get_file_as_string(path))
	if parsed is Dictionary:
		nodes = parsed.get("nodes", [])
		ready = not nodes.is_empty()

func _nearest_node(position: Vector3) -> int:
	if nodes.is_empty(): return -1
	var best := -1
	var best_distance := INF
	for index in range(nodes.size()):
		var node: Dictionary = nodes[index]
		var distance := Vector2(float(node.get("x", 0.0)), float(node.get("z", 0.0))).distance_to(Vector2(position.x, position.z))
		if distance < best_distance:
			best_distance = distance
			best = index
	return best

func get_route(start: Vector3, destination: Vector3) -> Array[Vector3]:
	var result: Array[Vector3] = []
	if nodes.is_empty(): return result
	var source := _nearest_node(start)
	var target := _nearest_node(destination)
	if source < 0 or target < 0: return result
	var queue: Array[int] = [source]
	var previous: Dictionary = {source: -1}
	while not queue.is_empty():
		var current: int = queue.pop_front()
		if current == target: break
		var node: Dictionary = nodes[current]
		for neighbor_value in node.get("connections", []):
			var neighbor := int(neighbor_value)
			if not previous.has(neighbor):
				previous[neighbor] = current
				queue.append(neighbor)
	if not previous.has(target): return result
	var path_indices: Array[int] = []
	var cursor := target
	while cursor >= 0:
		path_indices.push_front(cursor)
		cursor = int(previous[cursor])
	for index in path_indices:
		var node: Dictionary = nodes[index]
		result.append(Vector3(float(node.get("x", 0.0)), 0.0, float(node.get("z", 0.0))))
	return result
