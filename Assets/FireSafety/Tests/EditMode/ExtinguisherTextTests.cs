using System;
using NUnit.Framework;

namespace FireSafety.Tests
{
    public class ExtinguisherTextTests
    {
        [Test]
        public void EveryStepGoodMistakeAndAimHasText()
        {
            foreach (ExtinguisherStep s in Enum.GetValues(typeof(ExtinguisherStep))) Assert.IsTrue(VNExtinguisher.Step(s).Length > 0, s.ToString());
            foreach (ExtinguisherGood g in Enum.GetValues(typeof(ExtinguisherGood))) Assert.IsTrue(VNExtinguisher.Good(g).Length > 0, g.ToString());
            Assert.IsTrue(VNExtinguisher.NotDone(ExtinguisherGood.PulledPin).Length > VNExtinguisher.Good(ExtinguisherGood.PulledPin).Length);
            foreach (ExtinguisherMistake m in Enum.GetValues(typeof(ExtinguisherMistake))) Assert.IsTrue(VNExtinguisher.Bad(m).Length > 0, m.ToString());
            foreach (AimFeedback f in Enum.GetValues(typeof(AimFeedback))) Assert.IsTrue(VNExtinguisher.Aim(f).Length > 0, f.ToString());
            foreach (FireSign f in Enum.GetValues(typeof(FireSign))) Assert.AreEqual(f != FireSign.None, VNExtinguisher.Sign(f).Length > 0, f.ToString());
            foreach (FireSituation f in Enum.GetValues(typeof(FireSituation))) Assert.IsTrue(VNExtinguisher.Situation(f).Length > 0, f.ToString());
            Assert.IsTrue(VNExtinguisher.FailReason(ExtinguisherFail.TimeUp).Length > 0);
            Assert.IsTrue(VNExtinguisher.FailReason(ExtinguisherFail.LeftEmbers).Length > 0);
            Assert.IsTrue(VNExtinguisher.FailReason(ExtinguisherFail.StayedAfterSpread).Length > 0);
        }

        [Test]
        public void HintFollowsTheDrill()
        {
            var rules = new ExtinguisherTuning();
            var layout = new ExtinguisherLayout { Door = new FloorPoint(0f, 0f), Fire = new FloorPoint(0f, 4f), Extinguisher = new FloorPoint(0.5f, 0.3f) };
            var d = new ExtinguisherDrill(new DrillTuning(), rules, layout, layout.Door, 1.4f);
            var aim = AimDirection.Towards(layout.Door, 1.4f, layout.Fire, 0.8f);
            d.FireSeen = false;
            Assert.AreEqual(VNExtinguisher.LookAround, VNExtinguisher.Hint(d, rules), "only a smell at first");
            Assert.AreEqual(VNExtinguisher.LookAround, VNExtinguisher.TestHint(d), "the test helps to find it too");
            Assert.AreEqual(FireSign.Smell, d.Sign);
            for (int i = 0; i < 30; i++) d.Tick(0.1f, layout.Door, 1.4f, aim);
            Assert.AreEqual(VNExtinguisher.LookSmoke, VNExtinguisher.Hint(d, rules));
            d.FireSeen = true;
            Assert.AreEqual(VNExtinguisher.Smoke, VNExtinguisher.Hint(d, rules));
            Assert.AreEqual(FireSign.Smoke, d.Sign);
            for (int i = 0; i < 30; i++) d.Tick(0.1f, layout.Door, 1.4f, aim);
            Assert.AreEqual(VNExtinguisher.Flames, VNExtinguisher.Hint(d, rules));
            d.RaiseAlarm();
            Assert.AreEqual(VNExtinguisher.PickUpHint, VNExtinguisher.Hint(d, rules), "standing next to the extinguisher");
            for (int i = 0; i < 390; i++) d.Tick(0.1f, layout.Door, 1.4f, aim);
            Assert.IsTrue(d.Spread);
            Assert.AreEqual(VNExtinguisher.LeaveHint, VNExtinguisher.Hint(d, rules), "at the door");
            d.StartHold(ExtinguisherAction.LeaveRoom);
            for (int i = 0; i < 25; i++) d.Tick(0.1f, layout.Door, 1.4f, aim);
            Assert.IsTrue(d.LeftRoom && !d.FireOut, "leaving does not put the fire out");
            Assert.AreEqual(FireSign.BehindDoor, d.Sign);
            Assert.IsTrue(VNExtinguisher.PowderUsed(d, rules).Contains("0.0") || VNExtinguisher.PowderUsed(d, rules).Contains("0,0"));
        }
    }
}
