using System.Collections.Generic;
using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// Editor preview of the new HUD on every key screen of Kịch bản 1 and Kịch bản 2, with the same texts, colours and
    /// buttons the app uses. Put it on an empty GameObject in a new scene (with a Camera), set the Game view to a portrait
    /// aspect and press Play: the screens change every <see cref="secondsPerScreen"/> seconds (or set <see cref="hold"/>
    /// to stay on <see cref="screen"/>). Nothing here is used by the app itself.
    /// </summary>
    public sealed class HudGallery : MonoBehaviour
    {
        public float secondsPerScreen = 3f;
        public bool hold;
        [Range(0, 9)] public int screen;
        [Tooltip("Bright background, like a lit classroom, to check contrast.")]
        public bool brightBackground = true;

        DrillHudKit kit;
        int shown = -1;
        float timer;

        static readonly string[] Names =
        {
            "KB3 thử cửa", "KB3 chèn khe", "KB3 đóng cửa sổ", "KB3 ra hiệu, cúi thấp", "KB3 bàn phím 114", "KB3 kết quả",
            "KB4 xem đồng hồ", "KB4 nhắm và phun", "KB4 lửa lan, rời phòng", "KB4 kết quả"
        };

        void Start()
        {
            kit = new DrillHudKit(transform, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = brightBackground ? new Color(0.86f, 0.84f, 0.78f) : new Color(0.2f, 0.2f, 0.22f);
            }
        }

        void OnDestroy()
        {
            kit?.Destroy();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!hold)
            {
                timer += dt;
                if (timer >= secondsPerScreen)
                {
                    timer = 0f;
                    screen = (screen + 1) % Names.Length;
                }
            }
            if (screen != shown)
            {
                shown = screen;
                Build(screen);
                Debug.Log("[HudGallery] " + screen + ": " + Names[screen]);
            }
            kit.Tick(dt);
        }

        void Build(int s)
        {
            kit.Hide();
            switch (s)
            {
                case 0:
                    Kb3(0, "Thử cửa", 161, VNBlockedExit.Revealed, HudTone.Warn, 1f);
                    kit.SetGuide(true, 0f, "Cửa chính · 0,4 m", true);
                    kit.SetActions(HudButton.HoldDown("test", VNBlockedExit.HudTest, HudTone.Safe),
                        Call(), HudButton.Tap("open", VNBlockedExit.ActOpen, HudTone.Danger, null), "0");
                    kit.SetHoldProgress("test", 0.6f);
                    break;
                case 1:
                    Kb3(1, "Chèn khe cửa", 150, VNBlockedExit.DoorHot, HudTone.Danger, 0.86f);
                    kit.SetActions(HudButton.HoldDown("seal", VNBlockedExit.HudSeal, HudTone.Safe),
                        Call(), HudButton.Tap("open", VNBlockedExit.ActOpen, HudTone.Danger, null), "1");
                    kit.SetHoldProgress("seal", 0.35f);
                    break;
                case 2:
                    Kb3(2, "Đóng cửa sổ hành lang", 118, string.Format(VNBlockedExit.CloseWindowsFormat, 3), HudTone.Info, 0.62f);
                    kit.SetGuide(true, -30f, "Cửa sổ hành lang · 2,4 m", false);
                    kit.SetActions(HudButton.None, Call(), HudButton.None, "2");
                    break;
                case 3:
                    Kb3(3, "Ra hiệu", 72, VNBlockedExit.Crouch, HudTone.Warn, 0.34f);
                    kit.SetGuide(true, 0f, "Cửa sổ bãi đỗ xe", true);
                    kit.SetActions(HudButton.HoldDown("signal", VNBlockedExit.HudSignal, HudTone.Safe),
                        Call(), HudButton.Tap("climb", VNBlockedExit.ActClimb, HudTone.Danger, null), "3");
                    kit.SetHoldProgress("signal", 0.7f);
                    break;
                case 4:
                    Kb3(3, "Gọi 114", 64, VNBlockedExit.Signaled, HudTone.Info, 0.3f);
                    kit.ShowKeypad(null, null);
                    break;
                case 5:
                    Kb3(5, "Chờ cứu hộ", 42, string.Empty, HudTone.Info, 0.3f);
                    var r = new HudResult
                    {
                        Passed = true,
                        Title = VNBlockedExit.Pass,
                        Subtitle = VNBlockedExit.Rescued,
                        Score = 86f,
                        Stars = 2,
                        TimeText = "02:18",
                        Extra = string.Format(VNBlockedExit.MinAirFormat, 31)
                    };
                    r.Lines.Add(new ActionLine(true, VNBlockedExit.GoodTested));
                    r.Lines.Add(new ActionLine(true, VNBlockedExit.GoodSealed));
                    r.Lines.Add(new ActionLine(true, VNBlockedExit.GoodSignaled));
                    r.Lines.Add(new ActionLine(true, VNBlockedExit.GoodCalled));
                    r.Lines.Add(new ActionLine(true, VNBlockedExit.GoodWaited));
                    r.Lines.Add(new ActionLine(false, VNBlockedExit.BadWindowOpen));
                    kit.Hide();
                    kit.ShowResult(r, null, null, null);
                    break;
                case 6:
                    Kb4(2, "Xem đồng hồ áp suất", 104, VNExtinguisher.GaugeQuestion, HudTone.Info, 0.85f, 1f);
                    kit.SetActions(HudButton.None,
                        HudButton.Tap("g", VNExtinguisher.ActGaugeGreen, HudTone.Safe, null),
                        HudButton.Tap("r", VNExtinguisher.ActGaugeRed, HudTone.Neutral, null), "6");
                    break;
                case 7:
                    Kb4(4, "Nhắm gốc lửa", 88, VNExtinguisher.AimHint, HudTone.Info, 0.6f, 0.55f);
                    kit.SetCrosshair(true, false, VNExtinguisher.AimLower);
                    kit.SetActions(HudButton.HoldDown("trigger", VNExtinguisher.ActTrigger, HudTone.Safe),
                        HudButton.HoldDown("leave", VNExtinguisher.ActLeave, HudTone.Neutral), HudButton.None, "7");
                    kit.SetHoldProgress("trigger", 0.55f);
                    break;
                case 8:
                    Kb4(1, "Tới cửa chính", 61, string.Format(VNExtinguisher.LeaveFormat, 13), HudTone.Danger, 1f, 0f, true);
                    kit.SetGuide(true, 140f, "Cửa chính · 3,6 m", false);
                    kit.SetActions(HudButton.HoldDown("leave", VNExtinguisher.HudLeave, HudTone.Safe), HudButton.None, HudButton.None, "8");
                    break;
                default:
                    var f = new HudResult
                    {
                        Passed = false,
                        Title = VNBlockedExit.FailTitle,
                        Subtitle = VNExtinguisher.FailStayed,
                        Score = 50f,
                        Stars = 0,
                        TimeText = "01:21",
                        Extra = "Đã dùng 9,0 / 9 giây bột, 58% vào gốc lửa"
                    };
                    f.Lines.Add(new ActionLine(true, VNExtinguisher.Good(ExtinguisherGood.RaisedAlarm)));
                    f.Lines.Add(new ActionLine(true, VNExtinguisher.Good(ExtinguisherGood.CheckedGauge)));
                    f.Lines.Add(new ActionLine(true, VNExtinguisher.Good(ExtinguisherGood.PulledPin)));
                    f.Lines.Add(new ActionLine(false, VNExtinguisher.Bad(ExtinguisherMistake.WastedPowder)));
                    f.Lines.Add(new ActionLine(false, VNExtinguisher.Bad(ExtinguisherMistake.TooClose)));
                    kit.ShowResult(f, null, null, null);
                    break;
            }
        }

        static HudButton Call()
        {
            return HudButton.Tap("call", VNBlockedExit.ActCall, HudTone.Neutral, null);
        }

        void Kb3(int done, string step, int secondsLeft, string hint, HudTone tone, float air)
        {
            kit.Show(VNBlockedExit.HudTitle, true, null);
            kit.SetTimer(secondsLeft, secondsLeft <= 30);
            kit.SetProgress(done, 6, step);
            kit.SetHint(hint, tone);
            kit.SetMeter("air", VNBlockedExit.AirMeter, air, HudProgress.Level(air));
        }

        void Kb4(int done, string step, int secondsLeft, string hint, HudTone tone, float fire, float powder, bool escape = false)
        {
            kit.Show(VNExtinguisher.HudTitle, true, null);
            kit.SetTimer(secondsLeft, secondsLeft <= 30);
            kit.SetProgress(done, escape ? 4 : 7, step);
            kit.SetHint(hint, tone);
            kit.SetMeter("fire", VNExtinguisher.MeterFire, fire, HudProgress.FireLevel(fire));
            kit.SetMeter("powder", VNExtinguisher.MeterPowder, powder, HudProgress.Level(powder));
        }
    }
}
