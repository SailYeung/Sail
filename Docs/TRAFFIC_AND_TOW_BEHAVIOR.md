# Traffic and Tow Vehicle Behaviour

## Civilian intersection approach

`CivilianRoadTrafficAI` evaluates the current waypoint and the following waypoint to estimate the upcoming turn angle. It applies an anticipatory speed cap using a simple kinematic braking envelope:

`vApproach = sqrt(vCorner² + 2 × deceleration × distanceToCorner)`

The resulting cap is combined with the existing speed limit from traffic signals, following distance, and police interaction logic. Straight approaches retain the normal cruise speed; sharper turns use a lower corner speed.

Inspector defaults:
- Tight turn speed: 4.5 m/s
- Broad turn speed: 7.5 m/s
- Turn slowdown threshold: 25 degrees
- Corner braking buffer: 1.5 m

These are prototype tuning values, not final real-world vehicle dynamics.

## Tow truck obstacle stopping

`TowServiceManager` performs a forward sphere cast along the next road waypoint before advancing the tow truck. The check ignores the tow truck's own colliders and the vehicle currently attached to its flatbed. Other colliders stop the truck until the path is clear.

Inspector defaults:
- Obstacle radius: 0.85 m
- Obstacle look-ahead: 3.5 m

This is a conservative stop behaviour. It does not yet implement lane changes, reverse manoeuvres, collision response, or dynamic route replanning around arbitrary parked vehicles.

## Unity validation checklist

1. Build the prototype scene and ensure road traffic routes contain at least two valid waypoints.
2. Test a straight road: civilian vehicles should retain their normal cruise speed.
3. Test a 90-degree route corner: vehicles should reduce speed before reaching the corner.
4. Test a shallow bend: the speed reduction should be less than for a tight turn.
5. Place a stopped vehicle in front of a civilian traffic vehicle: it should retain the existing following/braking behaviour.
6. Place a vehicle in the tow truck's route: the tow truck should stop without passing through it.
7. Remove the obstruction: the tow truck should resume following its road waypoint route.
8. Test with the recovered vehicle attached: the flatbed load must not block its own tow truck.

Unity Editor play-mode, Android performance, and physical-device tests are still required. Static source checks alone do not prove runtime behaviour.
