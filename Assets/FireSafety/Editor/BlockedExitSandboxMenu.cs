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
