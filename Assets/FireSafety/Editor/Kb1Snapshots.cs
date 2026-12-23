using System.IO;
using UnityEditor;
using UnityEngine;

namespace FireSafety.EditorTools
{
    /// <summary>Renders scenario 1 screens that need no AR (briefing, red and green gauge, small and large fire) to Temp/kb1_*.png.</summary>
    public static class Kb1Snapshots
    {
        const int W = 591, H = 1280;

        [MenuItem("Fire Safety/Snapshots of Scenario 1")]
        public static void Take()
        {
            var root = new GameObject("Kb1Snapshots");
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.transform.SetParent(root.transform, false);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.57f, 0.6f);
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 60f;
            // The flames are soft particles: they need the depth texture, which the scene's camera has. (No URP reference here, hence by name.)
            var urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urp != null)
            {
                var data = cam.gameObject.AddComponent(urp);
                urp.GetProperty("requiresDepthTexture")?.SetValue(data, true);
            }
            var rt = new RenderTexture(W, H, 24);
            cam.targetTexture = rt;
            try
            {
                var kit = root.AddComponent<DrillVisualKit>();
                kit.extinguisherModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FireSafety/Models/FireExtinguisher_ABC4.glb");
                kit.largeFlamesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/LargeFlames.prefab");

                foreach (var s in new[] { FireSituation.SmallFire, FireSituation.LowPressure })
                {
                    var stage = SmallFireStage.Build(root.transform, kit, new Vector3(0f, 0f, 4f), Vector3.zero, Vector3.forward, s);
                    // The gauge is on the front (+Z), about 0.45 m up.
                    cam.transform.position = new Vector3(0f, 0.47f, 0.35f);
                    cam.transform.LookAt(new Vector3(0f, 0.45f, 0f));
                    Save(cam, rt, "gauge_" + s);
                    Object.DestroyImmediate(stage.Root.gameObject);
                }

                // The EXIT sign above the main door, seen from inside the room.
                kit.exitSignPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_ExitSign.prefab");
                {
                    var stage = SmallFireStage.Build(root.transform, kit, new Vector3(0f, 0f, 4f), new Vector3(0.7f, 0f, 0.5f), Vector3.forward, FireSituation.SmallFire, Vector3.zero);
                    cam.transform.position = new Vector3(0.2f, 1.4f, 2.6f);
                    cam.transform.LookAt(new Vector3(0.1f, 1.4f, 0f));
                    Save(cam, rt, "exit");
                    Object.DestroyImmediate(stage.Root.gameObject);
                }

                kit.handPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FireSafety/Models/VirtualHand.glb");
                kit.smokePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Smoke.prefab");
                kit.smokeParticleMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/Materials/SmokeParticle.mat");
                Play(root.transform, kit, cam, rt, FireSituation.SmallFire, "burning", 5.5f, false, 0f);
                Play(root.transform, kit, cam, rt, FireSituation.SmallFire, "spray", 6f, true, 1.2f);
                Play(root.transform, kit, cam, rt, FireSituation.LargeFire, "large", 9f, false, 0f);
                Play(root.transform, kit, cam, rt, FireSituation.LargeFire, "left", 9f, false, 0f);
                Play(root.transform, kit, cam, rt, FireSituation.Reignition, "embers", 6f, true, 3.6f);
                Play(root.transform, kit, cam, rt, FireSituation.SmallFire, "out", 6f, true, 5f);

                foreach (var f in new[] { "gaugestep", "gaugeread", "pin", "pinhalf", "pinfallback", "pintest", "pinfront", "pinleft", "pinup", "keypad", "result", "way1", "way2", "way3", "waytest", "take1", "take2", "take3", "sign1", "sign2", "search1", "search2", "bell" }) CloseUp(root.transform, kit, cam, f);
                cam.targetTexture = rt;

                var ui = new DrillScreens(root.transform, kit.Font);
                var canvas = root.GetComponentInChildren<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                cam.transform.position = Vector3.up * 10f;
                ui.ShowBriefing(VNExtinguisher.BriefTitle, VNExtinguisher.BriefBody, VNExtinguisher.BriefTest, VNExtinguisher.BriefTestNote, () => { },
                    VNExtinguisher.BriefPractice, new (string, System.Action)[]
                    {
                        (VNExtinguisher.SituationSmall, () => { }), (VNExtinguisher.SituationReignite, () => { }), (VNExtinguisher.SituationLow, () => { }), (VNExtinguisher.SituationLarge, () => { })
                    }, VN.QuitButton, () => { });
                Canvas.ForceUpdateCanvases();
                Save(cam, rt, "briefing");
                ui.ShowHome(() => { });
                Canvas.ForceUpdateCanvases();
                Save(cam, rt, "home");
                ui.ShowScenarioMenu(ScenarioDatabase.FromJson(File.ReadAllText("Assets/FireSafety/Data/scenario_data.json")).scenarios, x => { }, () => { });
                Canvas.ForceUpdateCanvases();
                Save(cam, rt, "menu");
                ui.SetHeat(0.85f);
                Canvas.ForceUpdateCanvases();
                Save(cam, rt, "heat");
            }
            finally
            {
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(root);
            }
            Debug.Log("[FireSafety] Snapshots written to Temp/kb1_*.png");
        }

        /// <summary>Plays the rules to a moment and draws it from 2 m away, phone 1.4 m up.</summary>
        static void Play(Transform root, DrillVisualKit kit, Camera cam, RenderTexture rt, FireSituation s, string name, float wait, bool spray, float spraySeconds)
        {
            const float dt = 1f / 30f;
            var layout = new ExtinguisherLayout { Door = new FloorPoint(0f, 0f), Fire = new FloorPoint(0f, 4f), Extinguisher = new FloorPoint(0.5f, 0.3f) };
            var start = new FloorPoint(0f, 0.2f);
            var at = new FloorPoint(0f, 2f);
            var rules = new ExtinguisherTuning { powderSeconds = 12f, damageSweepingBase = 35f, damageStillBase = 35f };
            var d = new ExtinguisherDrill(new DrillTuning(), rules, layout, start, 1.4f, s);
            var stage = SmallFireStage.Build(root, kit, new Vector3(0f, 0f, 4f), new Vector3(0.5f, 0f, 0f), Vector3.forward, s);
            var aim = AimDirection.Towards(at, 1.4f, layout.Fire, 0.15f);
            cam.transform.position = new Vector3(0f, 1.4f, 2f);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(aim.X, aim.Y, aim.Z));
            float t = 0f;
            d.RaiseAlarm();
            if (spray)
            {
                d.StartHold(ExtinguisherAction.PickUp);
                for (; t < 1.1f; t += dt) d.Tick(dt, start, 1.4f, aim);
                d.CheckGauge(true);
                d.PullPin();
            }
            for (; t < wait; t += dt) d.Tick(dt, at, 1.4f, aim);
            stage.SkipPinForPreview();
            if (name == "left")
            {
                // Out of the door, then the same view: the fire has to be still there.
                for (float u = 0f; u < 3f; u += dt)
                {
                    d.Tick(dt, layout.Door, 1.4f, aim);
                    if (d.Holding == ExtinguisherAction.None && d.CanLeave) d.StartHold(ExtinguisherAction.LeaveRoom);
                }
                Debug.Assert(d.LeftRoom, "left the room");
            }
            d.SetTrigger(spray);
            for (float u = 0f; u < Mathf.Max(0.5f, spraySeconds); u += dt)
            {
                d.Tick(dt, at, 1.4f, aim);
                if (d.FireOut) d.SetTrigger(false);
                stage.Sync(d, cam, t + u);
                foreach (var ps in root.GetComponentsInChildren<ParticleSystem>()) Advance(ps, dt);
            }
            // Let the plumes build up.
            stage.Sync(d, cam, 0f);
            string counts = "";
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>())
            {
                Advance(ps, name == "spray" ? 0.4f : 2.5f);
                counts += ps.name + "=" + ps.particleCount + " ";
            }
            File.AppendAllText("Temp/kb1_counts.txt", name + ": " + counts + "\n");
            Save(cam, rt, name);
            for (int i = cam.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(cam.transform.GetChild(i).gameObject);
            Object.DestroyImmediate(stage.Root.gameObject);
        }

        /// <summary>The gauge and pin steps as the learner sees them on an iPhone (1179 x 2556, notch included), HUD and labels on top.</summary>
        static void CloseUp(Transform root, DrillVisualKit kit, Camera cam, string name)
        {
            const int w = 1179, h = 2556;
            const float dt = 1f / 30f;
            bool practice = name != "pintest" && name != "waytest";
            var layout = new ExtinguisherLayout { Door = new FloorPoint(0f, 0f), Fire = new FloorPoint(0f, 4f), Extinguisher = new FloorPoint(0.5f, 0.3f) };
            var at = new FloorPoint(0f, 0.2f);
            bool bell = name.StartsWith("bell");
            var d = new ExtinguisherDrill(new DrillTuning(), new ExtinguisherTuning(), layout, at, 1.4f, bell ? FireSituation.LargeFire : FireSituation.SmallFire);
            var stage = SmallFireStage.Build(root, kit, new Vector3(0f, 0f, 4f), new Vector3(0.5f, 0f, 0f), Vector3.forward, FireSituation.SmallFire);
            var aim = AimDirection.Towards(at, 1.4f, layout.Fire, 0.15f);
            cam.transform.position = new Vector3(0f, 1.4f, 0.2f);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(aim.X, aim.Y, aim.Z));
            bool search = name == "search1";
            if (search) d.FireSeen = false;
            for (float t = 0f; t < (name.StartsWith("search") ? 3.4f : 6f); t += dt) d.Tick(dt, at, 1.4f, aim);
            if (!name.StartsWith("search")) d.RaiseAlarm();
            bool way = name.StartsWith("way");
            if (bell)
            {
                cam.transform.position = new Vector3(0.45f, 1.4f, 1.5f);
                cam.transform.rotation = Quaternion.Euler(24f, 172f, 0f);
                if (name == "bellrung") d.RingBell();
            }
            bool sign = bell || name.StartsWith("sign") || name.StartsWith("search");
            if (search) cam.transform.rotation = Quaternion.Euler(12f, -75f, 0f);
            if ((!way && !sign) || name == "way2")
            {
                d.StartHold(ExtinguisherAction.PickUp);
                for (float t = 0f; t < 1.2f; t += dt) d.Tick(dt, at, 1.4f, aim);
                if (!name.StartsWith("gauge") && !name.StartsWith("take")) d.CheckGauge(true);
            }
            Vector3 wayTo = name == "way1" ? new Vector3(0.5f, 0f, 0.3f) : name == "way2" ? new Vector3(0f, 0f, 4f) : Vector3.zero;
            if (way)
            {
                // From the far side of the room for the door and the extinguisher, from the door for the fire.
                bool back = name != "way2";
                cam.transform.position = new Vector3(0.2f, 1.4f, back ? 3.2f : 0.2f);
                cam.transform.rotation = Quaternion.Euler(28f, back ? 175f : 5f, 0f);
                if (name == "way2") { d.PullPin(); }
            }
            stage.ZoomGauge = name == "gaugeread";
            float take = name == "take1" ? 0.25f : name == "take2" ? 0.6f : name == "take3" ? 0.9f : 10f;
            if (take < 5f)
            {
                cam.transform.position = new Vector3(0.45f, 1.4f, 0.85f);
                cam.transform.rotation = Quaternion.Euler(48f, 180f, 0f);
            }
            if (name.StartsWith("pin") && name != "pinfront") stage.ViewYaw = name == "pinleft" ? -60f : name == "pinup" ? 25f : 50f;
            if (name == "pinup") stage.ViewPitch = 40f;
            stage.PinPull01 = name == "pinhalf" ? 0.6f : 0f;

            var big = new RenderTexture(w, h, 24);
            cam.targetTexture = big;
            for (int i = 0; i < 60; i++)
            {
                stage.TakeTime = take;
                stage.Sync(d, cam, i * dt);
            }
            if (name == "way2") { stage.SkipPinForPreview(); stage.Sync(d, cam, 2f); }
            if (way) stage.SetPath(name != "waytest", cam.transform.position, wayTo, name == "way2" ? 1.5f : 0.35f, name != "way2",
                name == "way1" ? new Color(0.35f, 0.7f, 1f) : name == "way2" ? new Color(1f, 0.6f, 0.15f) : new Color(0.3f, 1f, 0.45f), 0.3f);
            Texture2D world = Grab(cam, big, w, h);

            var parts = new System.Collections.Generic.List<HudPart>();
            void Add(SmallFireStage.Part p, string id, string label, bool active, Vector2 arrow, int side)
            {
                if (stage.TryPartScreen(cam, p, out Vector2 at2)) parts.Add(new HudPart { Id = id, Label = label, Screen = at2, Active = active, Arrow = arrow, Side = side });
            }
            Vector2 travel = Vector2.zero;
            if (name == "pin" || name == "pinfallback" || name == "pinleft" || name == "pinup") stage.TryPinScreenTravel(cam, out travel);
            if (name == "pinfront") travel = Vector2.right;
            if (name == "waytest")
            {
                Vector3 p = cam.WorldToScreenPoint(new Vector3(0f, 1.4f, 0f));
                parts.Add(new HudPart { Id = "a", Label = "Cửa chính · 3,2 m", Screen = p, Side = 2, LabelLift = 85f });
                parts.Add(new HudPart { Id = "b", Label = "Bình chữa cháy · 2,9 m", Screen = new Vector2(w * 0.24f, h * 0.46f), Active = true, Arrow = Vector2.left, Side = 2, LabelLift = 85f });
            }
            if (name == "gaugestep") Add(SmallFireStage.Part.Gauge, "gauge", VNExtinguisher.PartGauge, true, Vector2.zero, -1);
            if (name != "gaugeread" && !way && !name.StartsWith("take"))
            {
                Add(SmallFireStage.Part.Pin, "pin", practice && d.CanPullPin ? (stage.PinSideOn ? VNExtinguisher.PartPinPull : VNExtinguisher.PartPinTurn) : string.Empty, practice && d.CanPullPin, travel, d.CanPullPin ? 2 : 0);
                Add(SmallFireStage.Part.Lever, "lever", string.Empty, false, Vector2.zero, 0);
            }

            // The HUD on a world canvas where one unit is one pixel: the same geometry as on the phone's overlay.
            var holder = new GameObject("Hud");
            holder.transform.SetParent(root, false);
            var hud = new DrillHudKit(holder.transform, kit.Font);
            var canvas = holder.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            float s = w / 1080f;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1080f, h / s);
            rect.localScale = Vector3.one * s;
            rect.position = new Vector3(w / 2f, h / 2f, 0f);
            var safe = (RectTransform)canvas.transform.Find("SafeArea");
            safe.anchorMin = new Vector2(0f, 102f / h);
            safe.anchorMax = new Vector2(1f, 1f - 177f / h);
            var bg = new GameObject("World").AddComponent<UnityEngine.UI.RawImage>();
            bg.transform.SetParent(canvas.transform, false);
            bg.transform.SetAsFirstSibling();
            bg.rectTransform.sizeDelta = rect.sizeDelta;
            bg.texture = world;

            DrillHudKit.AnySizeForPreview = true;
            hud.Show(VNExtinguisher.HudTitle, practice, () => { });
            hud.SetTimer(118, false);
            HudSteps steps = HudProgress.Extinguisher(d, practice);
            hud.SetProgress(steps.Done, steps.Total, d.Searching ? VNExtinguisher.StepSearch : steps.Current);
            hud.SetMeter("fire", VNExtinguisher.MeterFire, d.FireStrength01, HudProgress.FireLevel(d.FireStrength01));
            hud.SetMeter("powder", VNExtinguisher.MeterPowder, d.Powder01, HudProgress.Level(d.Powder01));
            Canvas.ForceUpdateCanvases();
            string hint = !practice ? VNExtinguisher.TestHint(d) : name == "pinhalf" ? VNExtinguisher.PinKeepPulling : name == "pinfront" ? VNExtinguisher.PinTurnHint : name == "gaugeread" ? VNExtinguisher.GaugeAsk : VNExtinguisher.Hint(d, new ExtinguisherTuning());
            hud.SetHint(hint, HudTone.Info);
            var leave = HudButton.HoldDown("leave", VNExtinguisher.ActLeave, HudTone.Neutral);
            if (d.CanPullPin)
            {
                var trigger = HudButton.HoldDown("trigger", VNExtinguisher.ActTrigger, HudTone.Neutral);
                if (name == "pinfallback") hud.SetActions(trigger, HudButton.Tap("pin", VNExtinguisher.ActPullPin, HudTone.Neutral, () => { }), leave, "s");
                else hud.SetActions(trigger, leave, HudButton.None, "s");
            }
            else if (name == "gaugeread") hud.SetActions(HudButton.None, HudButton.Tap("g", VNExtinguisher.ActGaugeGreen, HudTone.Safe, () => { }), HudButton.Tap("r", VNExtinguisher.ActGaugeRed, HudTone.Neutral, () => { }), "s");
            else hud.SetActions(HudButton.None, leave, HudButton.None, "s");
            hud.SetParts(parts);
            if (way && name != "waytest") hud.SetGuide(true, name == "way1" ? -8f : name == "way2" ? 8f : 4f, name == "way1" ? "Bình chữa cháy · 2,9 m" : name == "way2" ? "Đám cháy · 3,8 m" : "Cửa chính · 3,2 m", false);
            if (search) hud.SetGuide(true, 75f, VNExtinguisher.SearchSmoke, false);
            if (name.StartsWith("search")) hud.SetActions(d.CanRaiseAlarm ? HudButton.Tap("alarm", VNExtinguisher.ActAlarm, HudTone.Warn, () => { }) : HudButton.None, HudButton.None, HudButton.None, "x");
            else if (name == "bell") hud.SetActions(HudButton.Tap("bell", VNExtinguisher.HudBell, HudTone.Warn, () => { }), HudButton.None, HudButton.None, "x");
            else if (sign && !bell) hud.ShowSign(VNExtinguisher.SignTitle, VNExtinguisher.Sign(name == "sign1" ? FireSign.Smell : FireSign.Clearing), 3.5f);
            if (name == "keypad") hud.ShowKeypad(n => { }, () => { });
            if (name == "result")
            {
                var r = new HudResult { Passed = true, Title = "ĐẠT", Subtitle = VNExtinguisher.ResultOut, Score = 88, Stars = 4, TimeText = "01:12", Extra = VNExtinguisher.PowderUsed(d, new ExtinguisherTuning()) };
                foreach (ExtinguisherGood g in System.Enum.GetValues(typeof(ExtinguisherGood))) r.Lines.Add(new ActionLine(true, VNExtinguisher.Good(g)));
                r.Lines.Add(new ActionLine(false, VNExtinguisher.Bad(ExtinguisherMistake.TriggerWithPin)));
                hud.ShowResult(r, () => { }, () => { }, () => { });
            }
            hud.Tick(0.3f);
            Canvas.ForceUpdateCanvases();
            hud.SetParts(parts);
            Canvas.ForceUpdateCanvases();
            DrillHudKit.AnySizeForPreview = false;

            var uiCam = new GameObject("UiCam").AddComponent<Camera>();
            uiCam.transform.SetParent(root, false);
            uiCam.orthographic = true;
            uiCam.orthographicSize = h / 2f;
            uiCam.nearClipPlane = 1f;
            uiCam.farClipPlane = 1000f;
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.transform.position = new Vector3(w / 2f, h / 2f, -500f);
            uiCam.targetTexture = big;
            Texture2D shot = Grab(uiCam, big, w, h);
            File.WriteAllBytes("Temp/kb1_" + name + ".png", shot.EncodeToPNG());

            uiCam.targetTexture = null;
            cam.targetTexture = null;
            big.Release();
            Object.DestroyImmediate(uiCam.gameObject);
            Object.DestroyImmediate(holder);
            Object.DestroyImmediate(world);
            Object.DestroyImmediate(shot);
            for (int i = cam.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(cam.transform.GetChild(i).gameObject);
            Object.DestroyImmediate(stage.Root.gameObject);
        }

        static Texture2D Grab(Camera cam, RenderTexture rt, int w, int h)
        {
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            return tex;
        }

        /// <summary>Outside play mode nothing starts by itself when it becomes active.</summary>
        static void Advance(ParticleSystem ps, float seconds)
        {
            bool started = ps.isPlaying || ps.isPaused;
            ps.Simulate(seconds, false, !started && (ps.name.Contains("Flame") || ps.name.Contains("Embers") || ps.name == "WhiteSmoke"), false);
        }

        static void Save(Camera cam, RenderTexture rt, string name)
        {
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes("Temp/kb1_" + name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
