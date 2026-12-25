#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MetroPolice.EditorTools
{
    /// <summary>
    /// One-click Unity import, prototype animation build and humanoid asset validation.
    /// Generated FBX files must exist under Assets/Generated before running this command.
    /// </summary>
    public static class MetroPoliceCharacterAssetPipeline
    {
        private static readonly string[] CharacterModels =
        {
            "Assets/Generated/Officer_Proxy.fbx",
            "Assets/Generated/Civilian_Proxy.fbx",
            "Assets/Generated/Civilian_Alt_Proxy.fbx",
            "Assets/Generated/Driver_Proxy.fbx",
            "Assets/Generated/Suspect_Proxy.fbx"
        };

        private static readonly string[] CharacterPrefabs =
        {
            "Assets/Generated/Prefabs/Officer_Proxy.prefab",
            "Assets/Generated/Prefabs/Civilian_Proxy.prefab",
            "Assets/Generated/Prefabs/Civilian_Alt_Proxy.prefab",
            "Assets/Generated/Prefabs/Driver_Proxy.prefab",
            "Assets/Generated/Prefabs/Suspect_Proxy.prefab"
        };

        [MenuItem("METRO POLICE/Characters/Build All Character Assets")]
        public static void BuildAll()
        {
            foreach (string modelPath in CharacterModels)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) == null)
                {
                    Debug.LogError("[METRO POLICE] Missing " + modelPath +
                        ". Generate the Blender character FBX files and copy them into Assets/Generated.");
                    return;
                }
            }

            MetroPoliceGeneratedModelImporter.ImportAndCreatePrefabs();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            OfficerAnimationAssetBuilder.Build();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateCharacters();
        }

        [MenuItem("METRO POLICE/Characters/Validate Character Assets")]
        public static void ValidateCharacters()
        {
            bool passed = true;
            for (int i = 0; i < CharacterModels.Length; i++)
            {
                string modelPath = CharacterModels[i];
                string prefabPath = CharacterPrefabs[i];
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (model == null || prefab == null)
                {
                    Debug.LogError("[METRO POLICE] Character model or prefab missing: " + modelPath);
                    passed = false;
                    continue;
                }

                Animator animator = prefab.GetComponentInChildren<Animator>(true);
                if (animator == null || animator.avatar == null)
                {
                    Debug.LogError("[METRO POLICE] " + prefabPath + " has no Animator Avatar.");
                    passed = false;
                    continue;
                }

                if (!animator.avatar.isValid || !animator.avatar.isHuman)
                {
                    Debug.LogError("[METRO POLICE] " + prefabPath +
                        " Avatar is invalid or not configured as Humanoid. Check FBX Rig import settings.");
                    passed = false;
                }

                HumanBodyBones[] requiredBones =
                {
                    HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest,
                    HumanBodyBones.Head, HumanBodyBones.LeftUpperArm,
                    HumanBodyBones.RightUpperArm, HumanBodyBones.LeftHand,
                    HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg,
                    HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftFoot,
                    HumanBodyBones.RightFoot
                };
                foreach (HumanBodyBones bone in requiredBones)
                {
                    if (animator.avatar.GetBoneTransform(bone) == null)
                    {
                        Debug.LogError("[METRO POLICE] " + prefabPath +
                            " Avatar is missing mapped bone " + bone + ".");
                        passed = false;
                    }
                }

                if (animator.runtimeAnimatorController == null)
                {
                    Debug.LogError("[METRO POLICE] " + prefabPath + " has no Animator Controller.");
                    passed = false;
                }

                if (prefab.GetComponent<MetroPolice.Characters.HumanoidAnimationDriver>() == null)
                {
                    Debug.LogError("[METRO POLICE] " + prefabPath +
                        " has no HumanoidAnimationDriver component.");
                    passed = false;
                }
            }

            if (passed)
                Debug.Log("[METRO POLICE] Character asset validation passed: officer and civilian prefabs have Humanoid Avatars, required bone mappings, Animator Controllers and animation drivers. Review actual deformation and motion in Unity before gameplay approval.");
        }
    }
}
#endif
