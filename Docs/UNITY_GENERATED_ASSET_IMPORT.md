# Unity generated asset import

## Generate and retrieve the asset package

Run the **Generate Metro Police Blender Blockout** GitHub Actions workflow. Download the artifact named `metro-police-blender-blockout`.

The package contains:
- `MetroCity_Blockout.fbx` and `MetroCity_Blockout.glb`
- `Districts/District_0_0.fbx` through `District_2_2.fbx` (and matching GLBs)
- `Officer_Proxy.fbx` and `Officer_Proxy.glb`
- `RoadNetwork.json` and the editable Blender scene

## Import into Unity 6

1. Extract the artifact.
2. Copy `MetroCity_Blockout.fbx`, `Officer_Proxy.fbx`, the `Districts` folder, and `RoadNetwork.json` into the Unity project's `Assets/Generated/` folder. Keep the district subfolder name. The prototype scene builder reads this JSON and creates a `RoadNavigationGraph` component automatically.
3. Let Unity finish importing. `MetroPoliceGeneratedModelImporter` applies native FBX settings automatically and configures the officer model as a Humanoid rig with an Avatar created from the model.
4. In Unity, choose **METRO POLICE → Import Generated FBX Assets & Create Prefabs**.
5. Confirm that these prefabs exist:
   - `Assets/Generated/Prefabs/MetroCity_Blockout.prefab`
   - `Assets/Generated/Prefabs/Officer_Proxy.prefab`
   - Nine `District_*.prefab` assets under the same folder.
6. Choose **METRO POLICE → Build Graybox Prototype Scene**. When the city and officer prefabs are present, the builder places the full city and the rigged officer in the west-central police apron, creates static mesh colliders for imported city geometry, and wires the upper-right minimap with a live top-down camera. If the generated prefabs are absent, it uses a small primitive fallback street and capsule officer.
7. Optionally choose **METRO POLICE → Build Officer Prototype Animations** to create the placeholder Animator Controller and clips.
8. Open `Assets/Scenes/MetroPolice_Prototype.unity` and press Play.

## Import settings and limitations

- City and district FBX files use Unity's native ModelImporter; no third-party glTF importer is required.
- The officer FBX is configured for the Humanoid rig and an Avatar generated from its skeleton. The rig is still a procedural proxy with approximate vertex weights, not production skinning.
- This automation creates model prefabs; it does not create a finished Animator Controller or animation clips.
- District FBX files are first-pass exports. Long road/sidewalk geometry can overlap across district boundaries and has not yet been clipped or seam-validated.
- The generated city is a single combined model prefab for visual/import validation. Unity's FBX ModelImporter adds static mesh colliders to city and district FBX models; inspect collider counts and performance before expanding the imported area. Use district prefabs for later additive streaming after seam, collision and memory checks.
- The Unity editor import, avatar mapping, scene execution, Android build and OnePlus 13 runtime have not been verified by this repository automation. Do not treat successful FBX generation as a playable build.

See [PATROL_VEHICLE_PROTOTYPE.md](PATROL_VEHICLE_PROTOTYPE.md) for sedan proxy, mobile driving controls and animation-builder details.


After building the prototype scene, run **METRO POLICE → Validate Active Prototype Scene**. The validator reports missing player movement, camera, minimap, vehicle, dispatch and mobile-control references, plus warnings for a missing officer Avatar or Animator Controller.
