#!/usr/bin/env python3
"""Validate the generated Metro Police road graph JSON without requiring Blender."""
import json
import math
import sys
from pathlib import Path


def fail(message):
    print("ROAD GRAPH INVALID: " + message, file=sys.stderr)
    raise SystemExit(1)


def main():
    source = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(
        "Tools/Blender/Generated/RoadNetwork.json")
    if not source.is_file():
        fail("missing file: " + str(source))

    try:
        data = json.loads(source.read_text(encoding="utf-8"))
    except Exception as exc:
        fail("invalid JSON: " + str(exc))

    nodes = data.get("nodes")
    if not isinstance(nodes, list) or not nodes:
        fail("nodes must be a non-empty array")

    for index, node in enumerate(nodes):
        if not isinstance(node, dict):
            fail("node %d is not an object" % index)
        for axis in ("x", "z"):
            value = node.get(axis)
            if not isinstance(value, (int, float)) or not math.isfinite(value):
                fail("node %d has invalid %s coordinate" % (index, axis))
        links = node.get("connections", [])
        if not isinstance(links, list):
            fail("node %d connections must be an array" % index)
        if len(links) != len(set(links)):
            fail("node %d contains duplicate connections" % index)
        for target in links:
            if not isinstance(target, int) or target < 0 or target >= len(nodes):
                fail("node %d has out-of-range connection %r" % (index, target))
            if target == index:
                fail("node %d contains a self connection" % index)

        # Lane metadata arrays are parallel to the sorted connections array.
        widths = node.get("connectionRoadWidths")
        lane_counts = node.get("connectionLaneCounts")
        one_way = node.get("connectionOneWay")
        metadata = (widths, lane_counts, one_way)
        if any(value is not None for value in metadata):
            if not all(isinstance(value, list) and len(value) == len(links)
                       for value in metadata):
                fail("node %d lane metadata arrays must match connections length" % index)
            for edge_index, (width, lanes, directed) in enumerate(
                    zip(widths, lane_counts, one_way)):
                if (not isinstance(width, (int, float)) or
                        not math.isfinite(width) or width < 4.0):
                    fail("node %d edge %d has invalid road width" % (index, edge_index))
                if not isinstance(lanes, int) or lanes < 1 or lanes > 4:
                    fail("node %d edge %d has invalid lane count" % (index, edge_index))
                if not isinstance(directed, bool):
                    fail("node %d edge %d has invalid one-way flag" % (index, edge_index))

    # The runtime traffic-signal seeder builds one controller per graph node
    # with at least three outgoing links. Every such junction must have two
    # incoming approaches on distinguishable road axes.
    incoming = [[] for _ in nodes]
    for source_index, node in enumerate(nodes):
        for target_index in node.get("connections", []):
            incoming[target_index].append(source_index)

    signalizable_intersections = 0
    for node_index, node in enumerate(nodes):
        if len(node.get("connections", [])) < 3:
            continue
        approaches = []
        center = (node["x"], node["z"])
        for source_index in incoming[node_index]:
            source_node = nodes[source_index]
            dx = center[0] - source_node["x"]
            dz = center[1] - source_node["z"]
            length = math.hypot(dx, dz)
            if length > 1e-3:
                approaches.append((dx / length, dz / length))
        if len(approaches) < 2:
            fail("intersection node %d has fewer than two incoming approaches" % node_index)

        axis_a = approaches[0]
        least_parallel = min(abs(axis_a[0] * direction[0] +
                                 axis_a[1] * direction[1])
                             for direction in approaches[1:])
        if least_parallel > 0.95:
            fail("intersection node %d has no distinct crossing road axis" % node_index)
        axis_b = min(approaches[1:],
                     key=lambda direction: abs(axis_a[0] * direction[0] +
                                               axis_a[1] * direction[1]))
        group_a = 0
        group_b = 0
        for direction in approaches:
            parallel_a = abs(direction[0] * axis_a[0] + direction[1] * axis_a[1])
            parallel_b = abs(direction[0] * axis_b[0] + direction[1] * axis_b[1])
            if parallel_a >= parallel_b:
                group_a += 1
            else:
                group_b += 1
        if group_a == 0 or group_b == 0:
            fail("intersection node %d cannot be split into two signal axes" % node_index)
        signalizable_intersections += 1

    if signalizable_intersections == 0:
        fail("no signalizable road intersections were generated")

    restrictions = data.get("turnRestrictions", [])
    if not isinstance(restrictions, list):
        fail("turnRestrictions must be an array")
    for index, restriction in enumerate(restrictions):
        if not isinstance(restriction, dict):
            fail("turn restriction %d is not an object" % index)
        triple = [restriction.get("fromNode"), restriction.get("viaNode"),
                  restriction.get("toNode")]
        if any(not isinstance(value, int) or value < 0 or value >= len(nodes)
               for value in triple):
            fail("turn restriction %d references an invalid node" % index)
        source_node, via_node, target_node = triple
        if via_node not in nodes[source_node].get("connections", []):
            fail("turn restriction %d incoming edge does not exist" % index)
        if target_node not in nodes[via_node].get("connections", []):
            fail("turn restriction %d outgoing edge does not exist" % index)

    edge_count = sum(len(node.get("connections", [])) for node in nodes)
    metadata_edges = sum(len(node.get("connectionRoadWidths", [])) for node in nodes)
    print("ROAD GRAPH OK: %d nodes, %d directed edges, %d turn restrictions, %d lane metadata edges, %d signalizable intersections" %
          (len(nodes), edge_count, len(restrictions), metadata_edges,
           signalizable_intersections))


if __name__ == "__main__":
    main()
