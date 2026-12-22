using UnityEditor;
using UnityEngine;

namespace FireSafety.EditorTools
{
    /// <summary>Fire Safety > Preview Classroom Fire Layout (scenario 3, classroom_fire): builds the stage in the open scene for a 5 m room (S at the origin, Door B along +Z) to check the layout without a phone. Not saved.</summary>
    public static class StagePreview
    {
        const string RootName = "[Preview] Classroom fire (not saved)";

        [MenuItem("Fire Safety/Preview Classroom Fire Layout (KB3)")]
        public static void Preview()
        {
            Clear();
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/FireSafety/Data/scenario_data.json");
            var db = ScenarioDatabase.FromJson(json.text);
            var kit = Object.FindAnyObjectByType<DrillVisualKit>();
            if (kit == null)
            {
                Debug.LogError("[FireSafety] Open Assets/Scenes/FireDrill_Scenario1.unity first.");
                return;
            }
            var root = new GameObject(RootName) { hideFlags = HideFlags.DontSave };
            var frame = RoomFrame.Create(Vector3.zero, new Vector3(0f, 0f, 5f), 1.6f, db.tuning);
            var stage = ScenarioStage.Build(db.Find("classroom_fire"), frame, kit, root.transform);
            stage.Smoke.SetHeight(1.6f * db.tuning.smokeStartFactor);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true)) ps.Simulate(1.5f, true, true);
            Snapshot(root, "Logs/preview_angle.png", new Vector3(4.2f, 3.4f, -2.2f), new Vector3(-0.4f, 0.6f, 3.2f), false);
            Snapshot(root, "Logs/preview_top.png", new Vector3(0f, 11f, 3.4f), new Vector3(0f, 0f, 3.4f), true);
            Selection.activeGameObject = root;
            Debug.Log("[FireSafety] Preview built: " + root.transform.childCount + " objects under " + RootName);
        }

        static void Snapshot(GameObject root, string path, Vector3 eye, Vector3 target, bool topDown)
        {
            var camGo = new GameObject("PreviewCamera") { hideFlags = HideFlags.DontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.57f, 0.6f);
            cam.fieldOfView = 60f;
            camGo.transform.position = eye;
            camGo.transform.rotation = topDown ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.LookRotation(target - eye);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.hideFlags = HideFlags.DontSave;
            floor.transform.position = new Vector3(0f, -0.01f, 3.5f);
            floor.transform.localScale = new Vector3(1.2f, 1f, 1.4f);
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(floor);
            Object.DestroyImmediate(camGo);
        }

        [MenuItem("Fire Safety/Clear Layout Preview")]
        public static void Clear()
        {
            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
        }
    }
}
