using NUnit.Framework;

namespace FireSafety.Tests
{
    public class HudProgressTests
    {
        static ExtinguisherDrill MakeExt(out ExtinguisherLayout layout)
        {
            layout = new ExtinguisherLayout { Door = new FloorPoint(0f, 0f), Fire = new FloorPoint(0f, 4f), Extinguisher = new FloorPoint(0.5f, 0.3f) };
            return new ExtinguisherDrill(new DrillTuning(), new ExtinguisherTuning(), layout, layout.Door, 1.4f);
        }

        [Test]
        public void ExtinguisherDotsFollowThePutOutPath()
        {
            var d = MakeExt(out var layout);
            var aim = AimDirection.Towards(layout.Door, 1.4f, layout.Fire, 0.8f);
            var s = HudProgress.Extinguisher(d);
            Assert.AreEqual(7, s.Total);
            Assert.AreEqual(0, s.Done);
            Assert.AreEqual("Hô hoán", s.Current);
            d.RaiseAlarm();
            d.StartHold(ExtinguisherAction.PickUp);
            for (int i = 0; i < 11; i++) d.Tick(0.1f, layout.Door, 1.4f, aim);
            d.CheckGauge(true);
            s = HudProgress.Extinguisher(d);
            Assert.AreEqual(3, s.Done);
            Assert.AreEqual("Rút chốt", s.Current);
        }

        [Test]
        public void ExtinguisherDotsSwitchToEscapePathAfterSpread()
        {
            var d = MakeExt(out var layout);
            var aim = AimDirection.Towards(layout.Door, 1.4f, layout.Fire, 0.8f);
            var far = new FloorPoint(0f, 2f);
            for (int i = 0; i < 410; i++) d.Tick(0.1f, far, 1.4f, aim);
            Assert.IsTrue(d.Spread);
            var s = HudProgress.Extinguisher(d);
            Assert.AreEqual(5, s.Total);
            Assert.AreEqual(1, s.Done, "no alarm, not at the door; after spreading the bell is not asked for any more");
            Assert.AreEqual("Tới cửa chính", s.Current);
            Assert.AreEqual(HudTone.Danger, HudProgress.ExtinguisherHintTone(d));
        }

        [Test]
        public void BlockedExitDotsCountWhatIsDone()
        {
            var layout = new BlockedExitLayout
            {
                Door = new FloorPoint(0f, 0f),
                CorridorWindows = new[] { new FloorPoint(2f, 0f) },
                OutsideWindows = new[] { new FloorPoint(0f, 6f) }
            };
            var d = new BlockedExitDrill(new DrillTuning(), new BlockedExitTuning(), layout, 1.5f, new FloorPoint(0f, 3f));
            var s = HudProgress.BlockedExit(d);
            Assert.AreEqual(6, s.Total);
            Assert.AreEqual(0, s.Done);
            Assert.AreEqual("Thử cửa", s.Current);
            d.Tick(0.1f, new FloorPoint(0f, 0.3f), 1.5f);
            Assert.IsTrue(d.StartHold(BlockedExitAction.TestDoor));
            for (int i = 0; i < 21; i++) d.Tick(0.1f, new FloorPoint(0f, 0.3f), 1.5f);
            s = HudProgress.BlockedExit(d);
            Assert.AreEqual(1, s.Done);
            Assert.AreEqual("Chèn khe cửa", s.Current);
        }

        [Test]
        public void MeterTones()
        {
            Assert.AreEqual(HudTone.Safe, HudProgress.Level(0.8f));
            Assert.AreEqual(HudTone.Warn, HudProgress.Level(0.3f));
            Assert.AreEqual(HudTone.Danger, HudProgress.Level(0.1f));
            Assert.AreEqual(HudTone.Danger, HudProgress.FireLevel(0.95f));
            Assert.AreEqual(HudTone.Safe, HudProgress.FireLevel(0.2f));
        }
    }
}
