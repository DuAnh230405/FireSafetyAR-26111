using UnityEngine;
using UnityEngine.InputSystem;

namespace FireSafety
{
    /// <summary>
    /// Editor-only preview of the extinguisher drill on the new HUD kit, with no AR and no 3D scene: drop it on an empty
    /// GameObject in a new scene (with a Camera) and press Play. The room is a 4.5 m strip: door at the origin,
    /// extinguisher beside it, burning bin 4.5 m ahead.
    /// Keys: WASD walk · hold right mouse and move to look/aim (move left-right while spraying to sweep) ·
    /// Space squeeze the trigger · left click the HUD buttons · R restart.
    /// </summary>
    public sealed class ExtinguisherHudSandbox : MonoBehaviour
    {
        public bool practiceMode = true;
        public FireSituation situation;
        [Tooltip("Also build the AR visuals (bin, flames, extinguisher, powder) around Camera.main, with a grey floor.")]
        public bool show3D = true;
        public DrillVisualKit visualKit;
        public float walkSpeed = 1.2f;
        public float phoneHeight = 1.4f;
        public float lookSensitivity = 0.15f;

        readonly ExtinguisherLayout layout = new ExtinguisherLayout
        {
            Door = new FloorPoint(0f, 0f),
            Extinguisher = new FloorPoint(0.6f, 0.3f),
            Fire = new FloorPoint(0f, 4.5f)
        };

        DrillTuning tuning;
        ExtinguisherTuning rules;
        ExtinguisherDrill drill;
        DrillHudKit kit;

        FloorPoint pos;
        float yaw;
        float pitch = -32f;
        bool resultShown;
        string held;
        SmallFireStage stage;
        Camera cam;

        void Start()
        {
            tuning = new DrillTuning();
            rules = new ExtinguisherTuning();
            kit = new DrillHudKit(transform, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            if (show3D) Setup3D();
            Restart();
        }

        void OnDestroy()
        {
            kit?.Destroy();
        }

        void Restart()
        {
            pos = new FloorPoint(0f, 0.5f);
            yaw = 0f;
            pitch = -32f;
            resultShown = false;
            held = null;
            drill = new ExtinguisherDrill(tuning, rules, layout, pos, phoneHeight, situation);
            kit.Show(VNExtinguisher.HudTitle, practiceMode, Restart);
            if (show3D)
            {
                if (stage != null) stage.Destroy();
                // Door at the origin looking into the room along +Z.
                stage = SmallFireStage.Build(transform, visualKit, new Vector3(layout.Fire.X, 0f, layout.Fire.Z),
                    new Vector3(layout.Extinguisher.X, 0f, layout.Extinguisher.Z) - Vector3.forward * 0.3f, Vector3.forward, situation);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            if (kb.rKey.wasPressedThisFrame)
            {
                Restart();
                return;
            }

            if (!kit.KeypadOpen && !kit.ResultOpen)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    yaw += d.x * lookSensitivity;
                    pitch = Mathf.Clamp(pitch + d.y * lookSensitivity, -80f, 60f);
                }

                float fx = Mathf.Sin(yaw * Mathf.Deg2Rad), fz = Mathf.Cos(yaw * Mathf.Deg2Rad);
                float move = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                float strafe = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                pos = new FloorPoint(pos.X + (fx * move + fz * strafe) * walkSpeed * dt, pos.Z + (fz * move - fx * strafe) * walkSpeed * dt);
            }

            // HUD input: taps on press, holds while pressed.
            Vector2 mp = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame) kit.HandleTap(mp);
            held = mouse.leftButton.isPressed ? kit.HeldActionId(mp) : null;
            if (held == "pickup" && drill.Holding != ExtinguisherAction.PickUp) drill.StartHold(ExtinguisherAction.PickUp);
            if (held == "leave" && drill.Holding != ExtinguisherAction.LeaveRoom) drill.StartHold(ExtinguisherAction.LeaveRoom);
            if (held != "pickup" && held != "leave" && drill.Holding != ExtinguisherAction.None) drill.StopHold();
            drill.SetTrigger(held == "trigger" || (kb.spaceKey.isPressed && !kit.KeypadOpen));

            float cp = Mathf.Cos(pitch * Mathf.Deg2Rad);
            var aim = new AimDirection(Mathf.Sin(yaw * Mathf.Deg2Rad) * cp, Mathf.Sin(pitch * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad) * cp);
            drill.Tick(dt, pos, phoneHeight, aim);
            if (cam != null)
            {
                cam.transform.SetPositionAndRotation(new Vector3(pos.X, phoneHeight, pos.Z), Quaternion.Euler(-pitch, yaw, 0f));
                if (stage != null) stage.Sync(drill, cam, Time.time);
            }

            Present();
            kit.Tick(dt);
        }

        void Present()
        {
            var d = drill;
            if (d.Finished)
            {
                if (!resultShown)
                {
                    resultShown = true;
                    kit.SetActions(HudButton.None, HudButton.None, HudButton.None, "finished");
                    kit.ShowResult(BuildResult(), Restart, Restart, Restart);
                }
                return;
            }

            float left = Mathf.Max(0f, rules.timeoutSeconds - d.Elapsed);
            kit.SetTimer(Mathf.CeilToInt(left), left <= 30f);

            var steps = HudProgress.Extinguisher(d);
            kit.SetProgress(steps.Done, steps.Total, steps.Current);
            kit.SetHint(VNExtinguisher.Hint(d, rules), HudProgress.ExtinguisherHintTone(d));

            if (d.FlamesShown) kit.SetMeter("fire", VNExtinguisher.MeterFire, d.FireStrength01, HudProgress.FireLevel(d.FireStrength01));
            if (d.PickedUp) kit.SetMeter("powder", VNExtinguisher.MeterPowder, d.Powder01, HudProgress.Level(d.Powder01));

            bool aiming = d.PinPulled && d.Phase == ExtinguisherPhase.Burning;
            kit.SetCrosshair(aiming || d.Phase == ExtinguisherPhase.Out,
                d.Phase == ExtinguisherPhase.Out ? d.Aim != AimZone.Off : d.Feedback == AimFeedback.Good,
                d.Phase == ExtinguisherPhase.Out ? string.Empty : VNExtinguisher.Aim(d.Feedback));

            FloorPoint target = d.GuideTarget;
            bool toFire = target.X == layout.Fire.X && target.Z == layout.Fire.Z;
            float bearing = Mathf.Atan2(target.X - pos.X, target.Z - pos.Z) * Mathf.Rad2Deg;
            float angle = Mathf.DeltaAngle(yaw, bearing);
            float meters = pos.DistanceTo(target);
            bool arrived = target.X == layout.Door.X && target.Z == layout.Door.Z ? d.NearDoor : d.NearExtinguisher;
            string name = target.X == layout.Door.X && target.Z == layout.Door.Z ? "Cửa chính" : "Bình chữa cháy";
            kit.SetGuide(!toFire, angle, string.Format("{0} · {1:0.0} m", name, meters), arrived);

            HudButton primary = HudButton.None, a = HudButton.None, b = HudButton.None;
            string key;
            if (d.CanCall)
            {
                primary = HudButton.Tap("call", VNExtinguisher.ActCall, HudTone.Safe, OpenKeypad);
                key = "call";
            }
            else if (d.Phase == ExtinguisherPhase.MustLeave)
            {
                if (d.CanLeave) primary = HudButton.HoldDown("leave", VNExtinguisher.HudLeave, HudTone.Safe);
                key = "leave" + d.CanLeave;
            }
            else if (d.CanReport)
            {
                primary = HudButton.Tap("report", VNExtinguisher.HudReport, HudTone.Safe, () => d.Report());
                key = "report";
            }
            else if (d.CanPickUp)
            {
                primary = HudButton.HoldDown("pickup", VNExtinguisher.HudPickUp, HudTone.Safe);
                key = "pickup";
            }
            else if (d.CanCheckGauge)
            {
                a = HudButton.Tap("green", VNExtinguisher.ActGaugeGreen, HudTone.Safe, () => d.CheckGauge(true));
                b = HudButton.Tap("red", VNExtinguisher.ActGaugeRed, HudTone.Neutral, () => d.CheckGauge(false));
                key = "gauge";
            }
            else if (d.CanPullPin)
            {
                primary = HudButton.Tap("pin", VNExtinguisher.ActPullPin, HudTone.Safe, () => d.PullPin());
                key = "pin";
            }
            else if (d.PinPulled && d.PowderLeft > 0f && !d.FireOut)
            {
                primary = HudButton.HoldDown("trigger", VNExtinguisher.ActTrigger, HudTone.Safe);
                key = "trigger";
            }
            else
            {
                key = "none";
            }

            if (d.CanRaiseAlarm && !d.CanCheckGauge)
            {
                var alarm = HudButton.Tap("alarm", VNExtinguisher.ActAlarm, HudTone.Warn, () => d.RaiseAlarm());
                if (a.IsEmpty) a = alarm; else b = alarm;
                key += "+alarm";
            }
            if (d.CanLeave && d.Phase == ExtinguisherPhase.Burning && b.IsEmpty)
            {
                var leave = HudButton.HoldDown("leave", VNExtinguisher.ActLeave, HudTone.Neutral);
                if (a.IsEmpty) a = leave; else b = leave;
                key += "+leave";
            }
            kit.SetActions(primary, a, b, key);

            float progress = held == "trigger" ? d.Powder01 : d.HoldProgress;
            kit.SetHoldProgress(held, progress);
        }

        void Setup3D()
        {
            cam = Camera.main;
            if (visualKit == null) visualKit = GetComponent<DrillVisualKit>();
            if (visualKit == null) visualKit = gameObject.AddComponent<DrillVisualKit>();
#if UNITY_EDITOR
            // Same assets as the app scene (Fire Safety > Refresh Visual Kit would set them there).
            if (visualKit.largeFlamesPrefab == null) visualKit.largeFlamesPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/LargeFlames.prefab");
            if (visualKit.smokePrefab == null) visualKit.smokePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Smoke.prefab");
            if (visualKit.extinguisherModelPrefab == null) visualKit.extinguisherModelPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FireSafety/Models/FireExtinguisher_ABC4.glb");
            if (visualKit.smokeParticleMaterial == null) visualKit.smokeParticleMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/Materials/SmokeParticle.mat");
            if (visualKit.fireParticleMaterial == null) visualKit.fireParticleMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/Materials/FireParticle.mat");
#endif
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "SandboxFloor";
            floor.transform.SetParent(transform, false);
            floor.transform.position = new Vector3(0f, 0f, 3f);
            floor.GetComponent<Renderer>().sharedMaterial = MaterialUtil.CreateLit(new Color(0.55f, 0.5f, 0.42f));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "SandboxDoorWall";
            wall.transform.SetParent(transform, false);
            wall.transform.position = new Vector3(0f, 1.5f, -0.1f);
            wall.transform.localScale = new Vector3(8f, 3f, 0.1f);
            wall.GetComponent<Renderer>().sharedMaterial = MaterialUtil.CreateLit(new Color(0.85f, 0.83f, 0.75f));
        }

        void OpenKeypad()
        {
            kit.ShowKeypad(number =>
            {
                drill.Dial(number);
            }, null);
        }

        HudResult BuildResult()
        {
            var d = drill;
            var r = new HudResult
            {
                Passed = d.Passed,
                Title = d.Passed ? "ĐẠT" : "KHÔNG ĐẠT",
                Score = d.Score,
                Stars = d.Stars,
                TimeText = DrillRules.FormatClock(Mathf.RoundToInt(d.Elapsed)),
                Extra = VNExtinguisher.PowderUsed(d, rules)
            };
            if (d.Fail != ExtinguisherFail.None) r.Subtitle = VNExtinguisher.FailReason(d.Fail);
            else r.Subtitle = d.Escaped ? VNExtinguisher.ResultEscaped : VNExtinguisher.ResultOut;
            foreach (var g in d.Done) r.Lines.Add(new ActionLine(true, VNExtinguisher.Good(g)));
            foreach (var m in d.Mistakes) r.Lines.Add(new ActionLine(false, VNExtinguisher.Bad(m)));
            return r;
        }
    }
}
