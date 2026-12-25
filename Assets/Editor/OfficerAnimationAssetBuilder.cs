#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MetroPolice.EditorTools
{
    /// <summary>
    /// Creates a first-pass procedural Mecanim controller and transform-curve clips
    /// for the shared officer/civilian Humanoid rig. These are functional blockout motions, not mocap.
    /// </summary>
    public static class OfficerAnimationAssetBuilder
    {
        private const string ModelPath = "Assets/Generated/Officer_Proxy.fbx";
        private const string OutputFolder = "Assets/Generated/Animation";
        private const string ControllerPath = OutputFolder + "/Officer.controller";

        [MenuItem("METRO POLICE/Build Officer Prototype Animations")]
        public static void Build()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
            {
                Debug.LogError("[METRO POLICE] Officer_Proxy.fbx not found. Import generated FBX assets first.");
                return;
            }

            EnsureFolder("Assets/Generated");
            EnsureFolder(OutputFolder);
            var bones = new Dictionary<string, string>();
            foreach (Transform item in model.GetComponentsInChildren<Transform>(true))
                if (!bones.ContainsKey(item.name))
                    bones.Add(item.name, AnimationUtility.CalculateTransformPath(item, model.transform));

            AnimationClip idle = CreateClip("Officer_Idle", true, bones, "idle");
            AnimationClip walk = CreateClip("Officer_Walk", true, bones, "walk");
            AnimationClip run = CreateClip("Officer_Run", true, bones, "run");
            AnimationClip handsUp = CreateClip("Officer_HandsUp", false, bones, "hands");
            AnimationClip kneel = CreateClip("Officer_Kneel", false, bones, "kneel");
            AnimationClip detained = CreateClip("Officer_Detained", false, bones, "detained");
            AnimationClip escorted = CreateClip("Officer_Escorted", true, bones, "walk");
            AnimationClip fleeing = CreateClip("Officer_Fleeing", true, bones, "run");
            AnimationClip seated = CreateClip("Officer_Seated", true, bones, "seated");
            AnimationClip turn = CreateClip("Officer_Turn", false, bones, "turn");

            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("HandsUp", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Kneeling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Detained", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Escorted", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Fleeing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Seated", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Turning", AnimatorControllerParameterType.Bool);

            var blend = new BlendTree
            {
                name = "Officer_Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(blend, controller);
            blend.AddChild(idle, 0f);
            blend.AddChild(walk, 0.35f);
            blend.AddChild(run, 1f);

            var machine = controller.layers[0].stateMachine;
            var locomotion = machine.AddState("Locomotion");
            locomotion.motion = blend;
            machine.defaultState = locomotion;

            AddActionState(machine, locomotion, "Kneeling", kneel, "Kneeling");
            AddActionState(machine, locomotion, "Detained", detained, "Detained");
            AddActionState(machine, locomotion, "Escorted", escorted, "Escorted");
            AddActionState(machine, locomotion, "Fleeing", fleeing, "Fleeing");
            AddActionState(machine, locomotion, "HandsUp", handsUp, "HandsUp");
            AddActionState(machine, locomotion, "Seated", seated, "Seated");
            AddActionState(machine, locomotion, "Turning", turn, "Turning");

            AssignControllerToPrefab("Assets/Generated/Prefabs/Officer_Proxy.prefab", ModelPath, controller);

            AssignControllerToPrefab("Assets/Generated/Prefabs/Civilian_Proxy.prefab",
                "Assets/Generated/Civilian_Proxy.fbx", controller);
            AssignControllerToPrefab("Assets/Generated/Prefabs/Civilian_Alt_Proxy.prefab",
                "Assets/Generated/Civilian_Alt_Proxy.fbx", controller);
            AssignControllerToPrefab("Assets/Generated/Prefabs/Driver_Proxy.prefab",
                "Assets/Generated/Driver_Proxy.fbx", controller);
            AssignControllerToPrefab("Assets/Generated/Prefabs/Suspect_Proxy.prefab",
                "Assets/Generated/Suspect_Proxy.fbx", controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[METRO POLICE] Shared Humanoid prototype clips and Animator Controller assigned to all role variants. Review the proxy deformations in Unity before production use.");
        }

        private static void AssignControllerToPrefab(string prefabPath, string modelPath,
            RuntimeAnimatorController controller)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                return;

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var animator = root.GetComponent<Animator>();
                if (animator == null) animator = root.AddComponent<Animator>();
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                {
                    if (asset is Avatar avatar) { animator.avatar = avatar; break; }
                }
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = controller;
                var animationDriver = root.GetComponent<MetroPolice.Characters.HumanoidAnimationDriver>();
                if (animationDriver == null)
                    animationDriver = root.AddComponent<MetroPolice.Characters.HumanoidAnimationDriver>();
                var driverSettings = new SerializedObject(animationDriver);
                var startSeated = driverSettings.FindProperty("startSeated");
                if (startSeated != null)
                {
                    startSeated.boolValue = prefabPath.EndsWith("/Driver_Proxy.prefab");
                    driverSettings.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AddActionState(AnimatorStateMachine machine, AnimatorState locomotion,
            string stateName, Motion motion, string parameter)
        {
            var state = machine.AddState(stateName);
            state.motion = motion;
            var enter = machine.AddAnyStateTransition(state);
            enter.hasExitTime = false;
            enter.duration = 0.12f;
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0f, parameter);

            var exit = state.AddTransition(locomotion);
            exit.hasExitTime = false;
            exit.duration = 0.15f;
            exit.AddCondition(AnimatorConditionMode.IfNot, 0f, parameter);
        }

        private static AnimationClip CreateClip(string name, bool loop,
            Dictionary<string, string> bones, string kind)
        {
            string path = OutputFolder + "/" + name + ".anim";
            AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { name = name, frameRate = 30f, wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever };
            if (loop) AnimationUtility.SetAnimationClipSettings(clip, new AnimationClipSettings { loopTime = true });
            AddBoneCurve(clip, bones, "Chest", "localEulerAnglesRaw.x",
                kind == "idle" ? new[] { 0f, 1f, 0f } : new[] { 0f, 0f, 0f }, loop);
            if (kind == "walk" || kind == "run")
            {
                float amplitude = kind == "run" ? 42f : 25f;
                AddBoneCurve(clip, bones, "UpperArm.L", "localEulerAnglesRaw.x", new[] { -amplitude, amplitude, -amplitude }, true);
                AddBoneCurve(clip, bones, "UpperArm.R", "localEulerAnglesRaw.x", new[] { amplitude, -amplitude, amplitude }, true);
                AddBoneCurve(clip, bones, "UpperLeg.L", "localEulerAnglesRaw.x", new[] { amplitude, -amplitude, amplitude }, true);
                AddBoneCurve(clip, bones, "UpperLeg.R", "localEulerAnglesRaw.x", new[] { -amplitude, amplitude, -amplitude }, true);
                AddBoneCurve(clip, bones, "LowerLeg.L", "localEulerAnglesRaw.x", new[] { 0f, 32f, 0f }, true);
                AddBoneCurve(clip, bones, "LowerLeg.R", "localEulerAnglesRaw.x", new[] { 32f, 0f, 32f }, true);
                AddBoneCurve(clip, bones, "Hips", "localPosition.y",
                    kind == "run" ? new[] { 0f, 0.035f, 0f } : new[] { 0f, 0.02f, 0f }, true);
            }
            else if (kind == "hands")
            {
                AddBoneCurve(clip, bones, "UpperArm.L", "localEulerAnglesRaw.z", new[] { -88f, -88f, -88f }, false);
                AddBoneCurve(clip, bones, "UpperArm.R", "localEulerAnglesRaw.z", new[] { 88f, 88f, 88f }, false);
                AddBoneCurve(clip, bones, "LowerArm.L", "localEulerAnglesRaw.x", new[] { -25f, -25f, -25f }, false);
                AddBoneCurve(clip, bones, "LowerArm.R", "localEulerAnglesRaw.x", new[] { -25f, -25f, -25f }, false);
            }
            else if (kind == "kneel")
            {
                AddBoneCurve(clip, bones, "Hips", "localPosition.y", new[] { -0.28f, -0.28f, -0.28f }, false);
                AddBoneCurve(clip, bones, "UpperLeg.L", "localEulerAnglesRaw.x", new[] { -65f, -65f, -65f }, false);
                AddBoneCurve(clip, bones, "UpperLeg.R", "localEulerAnglesRaw.x", new[] { -65f, -65f, -65f }, false);
                AddBoneCurve(clip, bones, "LowerLeg.L", "localEulerAnglesRaw.x", new[] { 70f, 70f, 70f }, false);
                AddBoneCurve(clip, bones, "LowerLeg.R", "localEulerAnglesRaw.x", new[] { 70f, 70f, 70f }, false);
            }
            else if (kind == "detained")
            {
                AddBoneCurve(clip, bones, "UpperArm.L", "localEulerAnglesRaw.z", new[] { -48f, -48f, -48f }, false);
                AddBoneCurve(clip, bones, "UpperArm.R", "localEulerAnglesRaw.z", new[] { 48f, 48f, 48f }, false);
            }
            else if (kind == "seated")
            {
                AddBoneCurve(clip, bones, "Hips", "localPosition.y", new[] { -0.08f, -0.08f, -0.08f }, true);
                AddBoneCurve(clip, bones, "Spine", "localEulerAnglesRaw.x", new[] { 5f, 5f, 5f }, true);
                AddBoneCurve(clip, bones, "UpperLeg.L", "localEulerAnglesRaw.x", new[] { -78f, -78f, -78f }, true);
                AddBoneCurve(clip, bones, "UpperLeg.R", "localEulerAnglesRaw.x", new[] { -78f, -78f, -78f }, true);
                AddBoneCurve(clip, bones, "LowerLeg.L", "localEulerAnglesRaw.x", new[] { 82f, 82f, 82f }, true);
                AddBoneCurve(clip, bones, "LowerLeg.R", "localEulerAnglesRaw.x", new[] { 82f, 82f, 82f }, true);
            }
            else if (kind == "turn")
            {
                AddBoneCurve(clip, bones, "Hips", "localEulerAnglesRaw.y", new[] { 0f, 45f, 90f }, false);
            }

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static void AddBoneCurve(AnimationClip clip, Dictionary<string, string> bones,
            string boneName, string property, float[] values, bool loop)
        {
            if (!bones.TryGetValue(boneName, out string path)) return;
            float duration = loop ? 1f : 0.8f;
            var keys = new Keyframe[]
            {
                new Keyframe(0f, values[0]),
                new Keyframe(duration * 0.5f, values[1]),
                new Keyframe(duration, values[2])
            };
            var curve = new AnimationCurve(keys);
            curve.preWrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            curve.postWrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), property);
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
