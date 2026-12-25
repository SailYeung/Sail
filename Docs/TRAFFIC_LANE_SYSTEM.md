# Traffic lane metadata and lane changes

## Generated road data

`Tools/Blender/generate_metro_blockout.py` writes the existing directed road graph plus three parallel arrays on every node:

- `connectionRoadWidths`: physical road width in metres for each outgoing connection.
- `connectionLaneCounts`: number of lanes available in the direction of that connection.
- `connectionOneWay`: whether the outgoing connection belongs to an authored one-way road.

The arrays use the same sorted order as `connections`. Two-way roads expose the same width and lane count in both directions. Current blockout assumptions are two lanes per direction on roads at least 16m wide, two lanes total on one-way roads at least 10m wide, and one lane per direction (or one total lane on one-way roads) on narrower roads.

## Runtime route generation

`RoadNavigationGraph` loads the arrays and exposes `TryGetConnectionLaneInfo`. Older/manual graph assets without lane arrays remain supported with conservative 8m / one-lane defaults.

`RoadTrafficRouteBuilder` chooses a preferred lane index and places each route waypoint at that lane's centre. `RoadLaneWaypointData` stores the road width, lane count, directionality and selected lane on each generated waypoint.

## Passing and lane-change rules

`CivilianRoadTrafficAI` may change to an adjacent lane only when:

- the current route waypoint has valid metadata for at least two lanes in the same travel direction;
- a slower same-direction lead vehicle is within the configured following gap;
- an oriented overlap check confirms the adjacent lane's look-ahead space is clear;
- the vehicle is not currently detouring around a closure or pulling over for police;
- the lane-change cooldown has elapsed.

The AI shifts its remaining route waypoints to the adjacent lane and updates their lane metadata. It does not cross the centre line into opposing traffic. Narrow roads and old graphs without lane metadata retain safe following/braking behaviour.

## Unity validation checklist

1. Regenerate the Blender blockout and confirm the road graph validator reports lane metadata edges.
2. Extract the `metro-police-blender-blockout` artifact so `RoadNetwork.json` is at `Tools/Blender/Generated/RoadNetwork.json`.
3. In Unity, run `METRO POLICE → Import Generated Road Network`, then rebuild the prototype scene. Verify arterial roads expose two lanes per direction while narrow residential roads expose one.
4. Run traffic on a wide arterial; confirm vehicles spawn within lane centres.
5. Put a slow vehicle ahead on a two-lane section; confirm a following vehicle changes to the adjacent lane only when it is clear.
6. Place another vehicle beside or ahead in the adjacent lane; confirm the passing vehicle brakes and waits.
7. Repeat on a narrow road and at an intersection; confirm no lane change occurs where a second same-direction lane is unavailable.
8. Test road closures and police pull-over interactions; lane changing must not override either system.

This is a first lane-aware traffic pass. It does not yet implement full lane connectivity through complex junctions, lane-specific turn arrows, zipper merging, dedicated passing lanes, or multi-vehicle negotiation.
