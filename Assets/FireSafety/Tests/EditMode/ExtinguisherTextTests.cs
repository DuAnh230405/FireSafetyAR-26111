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
            foreach (ExtinguisherMistake m in Enum.GetValues(typeof(ExtinguisherMistake))) Assert.IsTrue(VNExtinguisher.Bad(m).Length > 0, m.ToString());
            foreach (AimFeedback f in Enum.GetValues(typeof(AimFeedback))) Assert.IsTrue(VNExtinguisher.Aim(f).Length > 0, f.ToString());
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
            Assert.AreEqual(VNExtinguisher.Smoke, VNExtinguisher.Hint(d, rules));
            for (int i = 0; i < 60; i++) d.Tick(0.1f, layout.Door, 1.4f, aim);
            Assert.AreEqual(VNExtinguisher.Flames, VNExtinguisher.Hint(d, rules));
            d.RaiseAlarm();
            Assert.AreEqual(VNExtinguisher.PickUpHint, VNExtinguisher.Hint(d, rules), "standing next to the extinguisher");
            for (int i = 0; i < 350; i++) d.Tick(0.1f, layout.Door, 1.4f, aim);
            Assert.IsTrue(d.Spread);
            Assert.AreEqual(VNExtinguisher.LeaveHint, VNExtinguisher.Hint(d, rules), "at the door");
            Assert.IsTrue(VNExtinguisher.PowderUsed(d, rules).Contains("0.0") || VNExtinguisher.PowderUsed(d, rules).Contains("0,0"));
        }
    }
}
