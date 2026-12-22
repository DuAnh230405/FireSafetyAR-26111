using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FireSafety.Tests
{
    public class BlockedExitDataTests
    {
        static ScenarioDefinition Load()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/FireSafety/Data/scenario_data.json");
            Assert.IsNotNull(json, "scenario_data.json missing");
            var s = ScenarioDatabase.FromJson(json.text).Find("blocked_exit");
            Assert.IsNotNull(s, "blocked_exit scenario missing");
            return s;
        }

        [Test]
        public void ExamRoom_HasOneDoor_AndWindowsOnBothSides()
        {
            var s = Load();
            Assert.Greater(s.roomWidth, 3f);
            Assert.Greater(s.roomDepth, 3f);
            Assert.AreEqual(1, s.CountKind(ItemKind.MainDoor), "the scenario is about the only door");
            Assert.GreaterOrEqual(s.CountKind(ItemKind.CorridorWindow), 1);
            Assert.GreaterOrEqual(s.CountKind(ItemKind.OutsideWindow), 1);
            Assert.AreEqual("114", s.blockedExit.emergencyNumber);
        }

        [Test]
        public void EveryOpening_IsClassifiedAsItsKind()
        {
            var s = Load();
            var door = s.FindKind(ItemKind.MainDoor);
            foreach (var item in s.items)
            {
                OpeningType expected;
                if (item.kind == ItemKind.MainDoor) expected = OpeningType.Door;
                else if (item.kind == ItemKind.CorridorWindow) expected = OpeningType.CorridorWindow;
                else if (item.kind == ItemKind.OutsideWindow) expected = OpeningType.OutsideWindow;
                else continue;
                bool sameWall = Mathf.Abs(item.z - door.z) < 0.01f;
                Assert.AreEqual(expected, OpeningClassifier.Classify(item.bottom, item.height, sameWall, s.blockedExit), item.id);
            }
        }

        [Test]
        public void Quiz_HasFiveValidQuestions()
        {
            var s = Load();
            Assert.AreEqual(5, s.quiz.Length);
            foreach (var q in s.quiz)
            {
                Assert.GreaterOrEqual(q.options.Length, 2);
                Assert.IsTrue(q.correctIndex >= 0 && q.correctIndex < q.options.Length);
                Assert.IsFalse(string.IsNullOrEmpty(q.explanation));
            }
        }

        [Test]
        public void OtherScenarios_AreUnchanged()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/FireSafety/Data/scenario_data.json");
            var db = ScenarioDatabase.FromJson(json.text);
            Assert.IsTrue(db.Find("classroom_fire").enabled);
            Assert.AreEqual(0, db.Find("classroom_fire").quiz.Length, "classroom_fire (scenario 3) keeps the shared quiz");
        }
    }
}
