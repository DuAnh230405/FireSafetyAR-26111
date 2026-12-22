using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FireSafety.Tests
{
    public class ScoreTests
    {
        [Test]
        public void Score_OneHazardOneWrongLate_Gives65()
        {
            Assert.AreEqual(65f, DrillRules.Score(1, 1, 150f, 120f, 100f, 10f, 10f, 0.5f), 0.001f);
        }

        [Test]
        public void Score_OneHazardLate_Gives75()
        {
            Assert.AreEqual(75f, DrillRules.Score(1, 0, 150f, 120f, 100f, 10f, 10f, 0.5f), 0.001f);
        }

        [Test]
        public void Score_BeforeGrace_HasNoTimePenalty()
        {
            Assert.AreEqual(100f, DrillRules.Score(0, 0, 60f, 90f, 100f, 10f, 10f, 0.5f), 0.001f);
        }

        [Test]
        public void Score_NeverBelowZero()
        {
            Assert.AreEqual(0f, DrillRules.Score(20, 20, 900f, 90f, 100f, 10f, 10f, 0.5f), 0.001f);
        }

        [Test]
        public void Stars_FollowThresholds_AndNeedPass()
        {
            Assert.AreEqual(3, DrillRules.Stars(95f, true, 90f, 80f, 70f));
            Assert.AreEqual(2, DrillRules.Stars(85f, true, 90f, 80f, 70f));
            Assert.AreEqual(1, DrillRules.Stars(72f, true, 90f, 80f, 70f));
            Assert.AreEqual(0, DrillRules.Stars(95f, false, 90f, 80f, 70f));
        }

        [Test]
        public void Pass_NeedsDoorB_Assembly_NoFail_AndScore()
        {
            Assert.IsTrue(DrillRules.IsPass(false, true, true, 70f, 70f));
            Assert.IsFalse(DrillRules.IsPass(false, false, true, 100f, 70f), "skipped Door B");
            Assert.IsFalse(DrillRules.IsPass(false, true, false, 100f, 70f), "no assembly point");
            Assert.IsFalse(DrillRules.IsPass(true, true, true, 100f, 70f), "fail event");
            Assert.IsFalse(DrillRules.IsPass(false, true, true, 69f, 70f), "low score");
        }
    }

    public class RoomFrameTests
    {
        static readonly DrillTuning Tuning = new DrillTuning();

        [Test]
        public void ToWorld_AlongPlusZ()
        {
            var f = RoomFrame.Create(Vector3.zero, new Vector3(0f, 0f, 5f), 1.6f, Tuning);
            Assert.AreEqual(5f, f.Length, 0.0001f);
            Vector3 p = f.ToWorld(0.2f, 0.5f);
            Assert.AreEqual(1f, p.x, 0.0001f);
            Assert.AreEqual(2.5f, p.z, 0.0001f);
        }

        [Test]
        public void ToWorld_Diagonal_RoundTrips()
        {
            var f = RoomFrame.Create(new Vector3(1f, 0.2f, 1f), new Vector3(4f, 0.3f, 5f), 1.6f, Tuning);
            Assert.AreEqual(5f, f.Length, 0.0001f);
            Vector3 p = f.ToWorld(-0.3f, 0.7f, 0.5f);
            Assert.AreEqual(0.2f, p.y, 0.0001f, "items sit on the start floor height");
            Vector2 back = f.ToNormalized(p);
            Assert.AreEqual(-0.3f, back.x, 0.0001f);
            Assert.AreEqual(0.7f + 0.5f / 5f, back.y, 0.0001f);
        }

        [Test]
        public void RightIsToTheRightOfForward()
        {
            var f = RoomFrame.Create(Vector3.zero, new Vector3(0f, 0f, 4f), 1.6f, Tuning);
            Assert.AreEqual(1f, f.Right.x, 0.0001f);
        }

        [Test]
        public void StandingHeightAndRadiusScaleAreClamped()
        {
            var small = RoomFrame.Create(Vector3.zero, new Vector3(0f, 0f, 3f), 0.4f, Tuning);
            Assert.AreEqual(1f, small.StandingHeight, 0.0001f);
            Assert.AreEqual(0.7f, small.RadiusScale, 0.0001f);
            var big = RoomFrame.Create(Vector3.zero, new Vector3(0f, 0f, 8f), 2.5f, Tuning);
            Assert.AreEqual(2f, big.StandingHeight, 0.0001f);
            Assert.AreEqual(1.4f, big.RadiusScale, 0.0001f);
        }

        [Test]
        public void RoomLengthLimits()
        {
            Assert.IsFalse(DrillRules.IsRoomLengthValid(2.9f, Tuning));
            Assert.IsTrue(DrillRules.IsRoomLengthValid(3f, Tuning));
            Assert.IsTrue(DrillRules.IsRoomLengthValid(8f, Tuning));
            Assert.IsFalse(DrillRules.IsRoomLengthValid(8.1f, Tuning));
        }
    }

    public class HazardTests
    {
        [Test]
        public void SmokeFactor_DescendsThenHolds()
        {
            Assert.AreEqual(1.05f, DrillRules.SmokeHeightFactor(0f, 1.05f, 0.70f, 40f), 0.0001f);
            Assert.AreEqual(0.70f, DrillRules.SmokeHeightFactor(40f, 1.05f, 0.70f, 40f), 0.0001f);
            Assert.AreEqual(0.70f, DrillRules.SmokeHeightFactor(100f, 1.05f, 0.70f, 40f), 0.0001f);
        }

        [Test]
        public void FireRadius_SpreadsThenHolds()
        {
            Assert.AreEqual(1f, DrillRules.FireRadius(0f, 1f, 1.5f, 60f), 0.0001f);
            Assert.AreEqual(1.25f, DrillRules.FireRadius(30f, 1f, 1.5f, 60f), 0.0001f);
            Assert.AreEqual(1.5f, DrillRules.FireRadius(120f, 1f, 1.5f, 60f), 0.0001f);
        }

        [Test]
        public void Air_EmptiesIn12Seconds_RefillsAtOneSixth()
        {
            var air = new AirTank(12f, 1f / 6f);
            for (int i = 0; i < 600; i++) air.Tick(true, 0.01f);
            Assert.AreEqual(0.5f, air.Air, 0.001f);
            for (int i = 0; i < 600; i++) air.Tick(false, 0.01f);
            Assert.AreEqual(0.5f + 0.5f / 6f, air.Air, 0.001f);
            Assert.AreEqual(0.5f, air.MinAir, 0.001f);
            for (int i = 0; i < 2000; i++) air.Tick(true, 0.01f);
            Assert.IsTrue(air.IsEmpty);
            Assert.AreEqual(0f, air.Air, 0.0001f);
        }

        [Test]
        public void EntryTrigger_CountsOncePerEntry_RearmsAfterMargin()
        {
            var t = new EntryTrigger(0.15f);
            Assert.IsTrue(t.Update(0.9f, 1f));
            Assert.IsFalse(t.Update(0.5f, 1f));
            Assert.IsFalse(t.Update(1.1f, 1f), "inside the re-arm margin");
            Assert.IsFalse(t.Update(0.9f, 1f));
            Assert.IsFalse(t.Update(1.2f, 1f));
            Assert.IsTrue(t.Update(0.9f, 1f));
            Assert.AreEqual(2, t.Count);
        }

        [Test]
        public void DwellTrigger_WalkingPastDoesNotCount()
        {
            var t = new DwellTrigger(1.5f, 0.15f);
            for (int i = 0; i < 10; i++) Assert.IsFalse(t.Update(0.2f, 0.45f, 0.1f));
            Assert.IsFalse(t.Update(1f, 0.45f, 0.1f));
            bool fired = false;
            for (int i = 0; i < 16; i++) fired |= t.Update(0.2f, 0.45f, 0.1f);
            Assert.IsTrue(fired);
            Assert.AreEqual(1, t.Count);
        }
    }

    public class DataTests
    {
        [Test]
        public void ScenarioData_Loads_WithClassroomFire_AndNoComingSoon()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/FireSafety/Data/scenario_data.json");
            Assert.IsNotNull(json, "scenario_data.json missing");
            var db = ScenarioDatabase.FromJson(json.text);

            var s1 = db.Find("classroom_fire");
            Assert.IsNotNull(s1);
            Assert.IsTrue(s1.enabled);
            foreach (var kind in new[] { ItemKind.Fire, ItemKind.Bag, ItemKind.DoorA, ItemKind.DoorB, ItemKind.Assembly, ItemKind.Extinguisher, ItemKind.Desk })
            {
                Assert.IsNotNull(s1.FindKind(kind), "Classroom fire (scenario 3) needs " + kind);
            }

            Assert.IsNull(db.Find("corridor_smoke"), "no coming-soon scenario");
            Assert.AreEqual(3, db.scenarios.Length);
            foreach (var s in db.scenarios) Assert.IsTrue(s.enabled, s.id + " must be playable");
            Assert.AreEqual("small_fire", db.scenarios[0].id, "the extinguisher drill is scenario 1 (main)");
            Assert.AreEqual("blocked_exit", db.scenarios[1].id);
            Assert.AreEqual("classroom_fire", db.scenarios[2].id);

            Assert.GreaterOrEqual(db.quiz.Length, 8);
            foreach (var q in db.quiz)
            {
                Assert.GreaterOrEqual(q.options.Length, 2);
                Assert.IsTrue(q.correctIndex >= 0 && q.correctIndex < q.options.Length);
            }
        }

        [Test]
        public void FireNeverBlocksTheStraightPathToDoorB()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/FireSafety/Data/scenario_data.json");
            var db = ScenarioDatabase.FromJson(json.text);
            var fire = db.Find("classroom_fire").FindKind(ItemKind.Fire);
            foreach (float length in new[] { 3f, 5f, 8f })
            {
                var f = RoomFrame.Create(Vector3.zero, new Vector3(0f, 0f, length), 1.6f, db.tuning);
                float gap = Mathf.Abs(fire.u) * length - f.Scale(db.tuning.fireRadiusEnd);
                Assert.Greater(gap, 0.1f, "fire zone reaches the centre line at L = " + length);
            }
        }
    }
}
