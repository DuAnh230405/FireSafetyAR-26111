using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FireSafety.EditorTools
{
    /// <summary>
    /// Fills visual-kit references that were added after the scene was built (LargeFlames, the EXIT sign...)
    /// every time a scene is built or played, so a device build never falls back to the plain flames just because
    /// nobody re-ran "Refresh Visual Kit In Open Scene" on that scene.
    /// </summary>
    sealed class KitBuildFiller : IProcessSceneWithReport
    {
        const string LargeFlamesPath = "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/LargeFlames.prefab";
        const string ExitSignPath = "Assets/Prefabs/Prefab_ExitSign.prefab";
        const string HandPath = "Assets/FireSafety/Models/VirtualHand.glb";
        const string ExtinguisherModelPath = "Assets/FireSafety/Models/FireExtinguisher_ABC4.glb";

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (DrillVisualKit kit in root.GetComponentsInChildren<DrillVisualKit>(true))
                {
                    if (kit.largeFlamesPrefab == null) kit.largeFlamesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LargeFlamesPath);
                    if (kit.exitSignPrefab == null) kit.exitSignPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExitSignPath);
                    if (kit.handPrefab == null) kit.handPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HandPath);
                    if (kit.extinguisherModelPrefab == null) kit.extinguisherModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExtinguisherModelPath);
                    if (kit.largeFlamesPrefab == null) Debug.LogWarning("[FireSafety] LargeFlames.prefab not found at " + LargeFlamesPath + ": the blocked-exit fire falls back to the plain flames.");
                }
            }
        }
    }
}
