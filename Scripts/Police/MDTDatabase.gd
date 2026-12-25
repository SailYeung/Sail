extends Node
## Local/offline MDT mock database for prototype records.

var records := {
	"DL-10001": {"name":"Jordan Hayes","license":"Valid","vehicle":"Blue sedan","flags":[]},
	"DL-10002": {"name":"Morgan Reed","license":"Suspended","vehicle":"White coupe","flags":["Prior failure to appear"]},
	"PLATE-7KPD219": {"owner":"Jordan Hayes","registration":"Current","vehicle":"Blue sedan"},
	"PLATE-4RXT882": {"owner":"Morgan Reed","registration":"Expired","vehicle":"White coupe"}
}

func lookup(query: String) -> Dictionary:
	var key := query.strip_edges().to_upper()
	return records.get(key, {"found":false,"query":query})

func add_record(key: String, data: Dictionary) -> void:
	records[key.strip_edges().to_upper()] = data
