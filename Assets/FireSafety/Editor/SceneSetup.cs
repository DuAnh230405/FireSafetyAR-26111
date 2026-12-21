using System.IO;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FireSafety.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/FireDrill_Scenario1.unity: AR Session, the XR Origin (AR Rig) from the XRI AR starter
    /// assets with raycast and horizontal plane managers, an EventSystem, and the FireDrill object (DrillDirector +
    /// DrillVisualKit) wired to the scenario data, the project prefabs and material assets.
    /// Menu: Fire Safety > Build Scenario 1 Scene. Batch mode: -executeMethod FireSafety.EditorTools.SceneSetup.BuildFromCommandLine
    /// </summary>
    public static class SceneSetup
    {
        public const string ScenePath = "Assets/Scenes/FireDrill_Scenario1.unity";
        const string DataPath = "Assets/FireSafety/Data/scenario_data.json";
        const string MaterialFolder = "Assets/FireSafety/Materials";
        const string RigPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.5.1/AR Starter Assets/Prefabs/XR Origin (AR Rig).prefab";

        [MenuItem("Fire Safety/Build Scenario 1 Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            EditorUtility.DisplayDialog("Fire Safety", "Scene built:\n" + ScenePath, "OK");
        }

        public static void BuildFromCommandLine()
        {
            Build();
            Debug.Log("[FireSafety] Scene built: " + ScenePath);
        }

        static void Build()
        {
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var sessionGo = new GameObject("AR Session");
            sessionGo.AddComponent<ARSession>();
            sessionGo.AddComponent<ARInputManager>();

            XROrigin origin = CreateOrigin();
            var raycast = origin.GetComponent<ARRaycastManager>();
            if (raycast == null) raycast = origin.gameObject.AddComponent<ARRaycastManager>();
            var planes = origin.GetComponent<ARPlaneManager>();
            if (planes == null) planes = origin.gameObject.AddComponent<ARPlaneManager>();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            Camera cam = origin.Camera;
            if (cam != null) cam.gameObject.tag = "MainCamera";

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            var drillGo = new GameObject("FireDrill");
            var kit = drillGo.AddComponent<DrillVisualKit>();
            FillKit(kit);
            var director = drillGo.AddComponent<DrillDirector>();
            director.scenarioJson = AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);
            director.arCamera = cam;
            director.raycastManager = raycast;
            director.planeManager = planes;
            director.kit = kit;
            if (director.scenarioJson == null) Debug.LogError("[FireSafety] Missing scenario data at " + DataPath);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        static XROrigin CreateOrigin()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
            if (prefab != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var found = instance.GetComponentInChildren<XROrigin>();
                if (found != null) return found;
                Object.DestroyImmediate(instance);
                Debug.LogWarning("[FireSafety] AR Rig prefab has no XROrigin; building a basic rig.");
            }
            else
            {
                Debug.LogWarning("[FireSafety] AR Rig prefab not found at " + RigPrefabPath + "; building a basic rig.");
            }

            var originGo = new GameObject("XR Origin");
            var origin = originGo.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform, false);
            var camGo = new GameObject("Main Camera");
            camGo.transform.SetParent(offset.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            camGo.AddComponent<ARCameraManager>();
            camGo.AddComponent<ARCameraBackground>();
            var driver = camGo.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            var pos = new UnityEngine.InputSystem.InputAction("Position", binding: "<XRHMD>/centerEyePosition");
            pos.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rot = new UnityEngine.InputSystem.InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation");
            rot.AddBinding("<HandheldARInputDevice>/deviceRotation");
            driver.positionInput = new UnityEngine.InputSystem.InputActionProperty(pos);
            driver.rotationInput = new UnityEngine.InputSystem.InputActionProperty(rot);
            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offset;
            return origin;
        }

        internal static void FillKit(DrillVisualKit kit)
        {
            kit.firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Fire.prefab");
            kit.smokePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Smoke.prefab");
            kit.exitSignPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_ExitSign.prefab");
            kit.extinguisherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Extinguisher.prefab");
            kit.largeFlamesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/LargeFlames.prefab");
            kit.handPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FireSafety/Models/VirtualHand.glb");
            kit.extinguisherModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FireSafety/Models/FireExtinguisher_ABC4.glb");

            kit.fireParticleMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/Materials/FireParticle.mat");
            kit.smokeParticleMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/Materials/SmokeParticle.mat");

            kit.zoneMaterial = TransparentUnlit("M_Zone", Color.white);
            kit.smokeLayerMaterial = TransparentUnlit("M_SmokeLayer", new Color(0.3f, 0.31f, 0.34f, 0.55f));

            kit.woodMaterial = Lit("M_Wood", new Color(0.62f, 0.45f, 0.28f), Color.black);
            kit.metalMaterial = Lit("M_Metal", new Color(0.35f, 0.37f, 0.4f), Color.black);
            kit.fabricMaterial = Lit("M_Fabric", new Color(0.12f, 0.35f, 0.75f), Color.black);
            kit.doorMaterial = Lit("M_Door", new Color(0.45f, 0.28f, 0.16f), Color.black);
            kit.exitGreenMaterial = Lit("M_ExitGreen", new Color(0.1f, 0.7f, 0.3f), new Color(0.05f, 0.45f, 0.18f));
            kit.markerMaterial = Lit("M_Marker", new Color(1f, 0.85f, 0.1f), new Color(0.6f, 0.45f, 0.05f));
        }

        static Material TransparentUnlit(string name, Color color)
        {
            Material m = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
            MaterialUtil.MakeTransparent(m);
            MaterialUtil.SetColor(m, color);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Lit(string name, Color color, Color emission)
        {
            Material m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            MaterialUtil.SetColor(m, color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            if (emission.maxColorComponent > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material LoadOrCreate(string name, string shaderName)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (m == null)
            {
                m = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(m, path);
            }
            else if (shader != null && m.shader != shader)
            {
                m.shader = shader;
            }
            return m;
        }
    }
}
