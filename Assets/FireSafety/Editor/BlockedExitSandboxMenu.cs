using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FireSafety.EditorTools
{
    /// <summary>
    /// Fire Safety > Blocked Exit > Build Editor Sandbox Scene: creates Assets/Scenes/BlockedExit_Sandbox.unity,
    /// a desktop test bench for the "only exit blocked" scenario (no AR, keyboard and mouse). Press Play to try it.
    /// The scene is not added to the build; the AR app is unchanged.
    /// </summary>
    public static class BlockedExitSandboxMenu
    {
        public const string ScenePath = "Assets/Scenes/BlockedExit_Sandbox.unity";
        const string DataPath = "Assets/FireSafety/Data/scenario_data.json";

        [MenuItem("Fire Safety/Blocked Exit/Build Editor Sandbox Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var go = new GameObject("BlockedExitSandbox");
            var kit = go.AddComponent<DrillVisualKit>();
            SceneSetup.FillKit(kit);
            var sandbox = go.AddComponent<BlockedExitSandbox>();
            sandbox.kit = kit;
            sandbox.scenarioJson = AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = go;
            Debug.Log("[FireSafety] Sandbox scene saved to " + ScenePath + ". Press Play: WASD walk, right mouse look, C crouch, F hold to act, T call.");
        }

        /// <summary>Re-fills the DrillVisualKit of the open scene (new prefab slots such as LargeFlames) and saves the scene.</summary>
        [MenuItem("Fire Safety/Refresh Visual Kit In Open Scene")]
        public static void RefreshKit()
        {
            var kits = Object.FindObjectsByType<DrillVisualKit>(FindObjectsSortMode.None);
            if (kits.Length == 0)
            {
                Debug.LogError("[FireSafety] No DrillVisualKit in the open scene. Open Assets/Scenes/FireDrill_Scenario1.unity first.");
                return;
            }
            foreach (var kit in kits)
            {
                SceneSetup.FillKit(kit);
                EditorUtility.SetDirty(kit);
            }
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[FireSafety] Visual kit refreshed in " + scene.path + (kits[0].largeFlamesPrefab != null ? " (LargeFlames found)." : " (LargeFlames prefab NOT found)."));
        }

        [MenuItem("Fire Safety/Blocked Exit/Open Editor Sandbox Scene")]
        public static void Open()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Build();
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
