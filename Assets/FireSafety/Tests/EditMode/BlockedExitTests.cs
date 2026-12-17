using NUnit.Framework;

namespace FireSafety.Tests
{
    public class BlockedExitTests
    {
        const float Step = 0.1f;
        const float Standing = 1.3f;
        const float Crouched = 0.7f;

        static readonly FloorPoint Start = new FloorPoint(6.5f, 3.25f);
        static readonly FloorPoint AtDoor = new FloorPoint(1.2f, 0.5f);
        static readonly FloorPoint AtOutsideWindow = new FloorPoint(3.4f, 6.0f);

        /// <summary>Exam room preset: door and 3 windows on the corridor wall (z = 0), 4 windows on the outside wall (z = 6.5).</summary>
        static BlockedExitLayout ExamRoom()
        {
            return new BlockedExitLayout
            {
                Door = AtDoor,
                CorridorWindows = new[] { new FloorPoint(3.2f, 0.5f), new FloorPoint(5.0f, 0.5f), new FloorPoint(6.8f, 0.5f) },
                OutsideWindows = new[] { new FloorPoint(1.6f, 6.0f), AtOutsideWindow, new FloorPoint(5.2f, 6.0f), new FloorPoint(7.0f, 6.0f) }
            };
        }

        static BlockedExitDrill NewDrill()
        {
            return new BlockedExitDrill(new DrillTuning(), new BlockedExitTuning(), ExamRoom(), Standing, Start);
        }

        static void Stay(BlockedExitDrill d, FloorPoint at, float seconds, float phoneHeight = Crouched)
        {
            for (float t = 0f; t < seconds && !d.Finished; t += Step) d.Tick(Step, at, phoneHeight);
        }

        static void Hold(BlockedExitDrill d, BlockedExitAction action, FloorPoint at, float seconds)
        {
            Assert.IsTrue(d.StartHold(action), action + " should be available here");
            Stay(d, at, seconds);
        }

        /// <summary>The full correct run: test, seal, close the 3 corridor windows, signal, call 114, wait.</summary>
        static void PlayCorrectly(BlockedExitDrill d, bool seal = true, int windowsToClose = 3)
        {
            Stay(d, AtDoor, 0.2f);
            Hold(d, BlockedExitAction.TestDoor, AtDoor, 2.2f);
            if (seal) Hold(d, BlockedExitAction.SealDoor, AtDoor, 3.2f);
            var layout = ExamRoom();
            for (int i = 0; i < windowsToClose; i++)
            {
                Stay(d, layout.CorridorWindows[i], 0.2f);
                Hold(d, BlockedExitAction.CloseWindow, layout.CorridorWindows[i], 1.7f);
            }
            Stay(d, AtOutsideWindow, 0.2f);
            Hold(d, BlockedExitAction.Signal, AtOutsideWindow, 3.2f);
            Assert.IsTrue(d.Dial("114"));
            Stay(d, AtOutsideWindow, 5.5f);
        }

        [Test]
        public void Classifier_SortsDoorAndBothKindsOfWindow()
        {
            var t = new BlockedExitTuning();
            Assert.AreEqual(OpeningType.Door, OpeningClassifier.Classify(0f, 2.1f, true, t));
            Assert.AreEqual(OpeningType.CorridorWindow, OpeningClassifier.Classify(1.3f, 0.9f, true, t));
            Assert.AreEqual(OpeningType.OutsideWindow, OpeningClassifier.Classify(0.9f, 1.4f, false, t));
            Assert.AreEqual(OpeningType.Unknown, OpeningClassifier.Classify(0.3f, 1.5f, false, t), "low glass door: ask the learner");
        }

        [Test]
        public void ClassifierByBottomOnly_ForOneTapMarking()
        {
            var t = new BlockedExitTuning();
            Assert.AreEqual(OpeningType.Door, OpeningClassifier.ClassifyByBottom(0.03f, true, t));
            Assert.AreEqual(OpeningType.CorridorWindow, OpeningClassifier.ClassifyByBottom(1.25f, true, t));
            Assert.AreEqual(OpeningType.OutsideWindow, OpeningClassifier.ClassifyByBottom(0.92f, false, t));
            Assert.AreEqual(OpeningType.Unknown, OpeningClassifier.ClassifyByBottom(0.3f, false, t));
        }

        [Test]
        public void FireShowsAfterEightSeconds_OrNearTheDoor()
        {
            var d = NewDrill();
            Stay(d, Start, 7.5f);
            Assert.IsFalse(d.Revealed);
            Stay(d, Start, 1f);
            Assert.IsTrue(d.Revealed);

            var e = NewDrill();
            Stay(e, new FloorPoint(1.2f, 1.6f), 0.2f);
            Assert.IsTrue(e.Revealed, "within 1.5 m of the door");
        }

        [Test]
        public void CorrectRun_PassesWithFullScore()
        {
            var d = NewDrill();
            PlayCorrectly(d);
            Assert.IsTrue(d.Finished);
            Assert.IsTrue(d.Passed);
            Assert.AreEqual(BlockedExitFail.None, d.Fail);
            Assert.AreEqual(100f, d.Score, 0.001f);
            Assert.AreEqual(3, d.Stars);
            Assert.AreEqual(0, d.Mistakes.Count);
            CollectionAssert.Contains(d.Done, BlockedExitGood.ClosedWindows);
        }

        [Test]
        public void OpeningTheHotDoor_Fails()
        {
            var d = NewDrill();
            Stay(d, AtDoor, 0.2f);
            Assert.IsTrue(d.OpenDoor());
            Assert.IsTrue(d.Finished);
            Assert.IsFalse(d.Passed);
            Assert.AreEqual(BlockedExitFail.OpenedHotDoor, d.Fail);
        }

        [Test]
        public void ClimbingOutOfTheWindow_Fails()
        {
            var d = NewDrill();
            Stay(d, AtOutsideWindow, 0.2f);
            Assert.IsTrue(d.ClimbOut());
            Assert.AreEqual(BlockedExitFail.ClimbedOut, d.Fail);
        }

        [Test]
        public void ActionsNeedTheRightPlace()
        {
            var d = NewDrill();
            Stay(d, Start, 9f);
            Assert.IsFalse(d.StartHold(BlockedExitAction.TestDoor), "too far from the door");
            Assert.IsFalse(d.StartHold(BlockedExitAction.Signal), "too far from the outside windows");
            Assert.IsFalse(d.OpenDoor());
            Assert.IsFalse(d.ClimbOut());
        }

        [Test]
        public void WalkingAwayCancelsAHold()
        {
            var d = NewDrill();
            Stay(d, AtDoor, 0.2f);
            Assert.IsTrue(d.StartHold(BlockedExitAction.TestDoor));
            Stay(d, AtDoor, 1f);
            Stay(d, Start, 2f);
            Assert.IsFalse(d.DoorTested);
            Assert.AreEqual(BlockedExitAction.None, d.Holding);
        }

        [Test]
        public void SkippingSealAndAWindow_CostsTwentyPoints()
        {
            var d = NewDrill();
            PlayCorrectly(d, seal: false, windowsToClose: 2);
            Assert.IsTrue(d.Finished);
            Assert.AreEqual(80f, d.Score, 0.001f);
            Assert.IsTrue(d.Passed);
            CollectionAssert.Contains(d.Mistakes, BlockedExitMistake.DoorNotSealed);
            CollectionAssert.Contains(d.Mistakes, BlockedExitMistake.CorridorWindowOpen);
        }

        [Test]
        public void WrongNumber_IsAMistake_ThenTheRightNumberStillWorks()
        {
            var d = NewDrill();
            Stay(d, Start, 9f);
            Assert.IsFalse(d.Dial("113"));
            Assert.IsFalse(d.Called);
            Assert.IsTrue(d.Dial("114"));
            Assert.IsTrue(d.Called);
            Assert.AreEqual(1, d.Mistakes.Count);
            Assert.AreEqual("113", d.WrongNumbers[0]);
        }

        [Test]
        public void StandingInTheSmoke_EndsWithSmokeInhalation()
        {
            var d = NewDrill();
            Stay(d, Start, 60f, Standing);
            Assert.IsTrue(d.Finished);
            Assert.AreEqual(BlockedExitFail.SmokeInhalation, d.Fail);
        }

        [Test]
        public void CrouchingKeepsTheLearnerBreathing()
        {
            var d = NewDrill();
            Stay(d, Start, 60f, Crouched);
            Assert.IsFalse(d.Finished);
            Assert.Greater(d.Air, 0.99f);
        }

        [Test]
        public void SealingAndClosingWindows_SlowsTheSmoke()
        {
            var open = NewDrill();
            var shut = NewDrill();
            PlayCorrectly(shut, seal: true, windowsToClose: 3);
            float shutElapsed = shut.Elapsed;
            Stay(open, Start, shutElapsed);
            Assert.Less(shut.SmokeProgress, open.SmokeProgress);
        }

        [Test]
        public void LeavingTheWindowResetsTheRescueWait()
        {
            var d = NewDrill();
            Stay(d, AtOutsideWindow, 9f);
            Hold(d, BlockedExitAction.Signal, AtOutsideWindow, 3.2f);
            d.Dial("114");
            Stay(d, AtOutsideWindow, 3f);
            Stay(d, Start, 1f);
            Assert.AreEqual(0f, d.RescueSeconds, 0.001f);
            Assert.IsFalse(d.Finished);
        }

        [Test]
        public void GuideGoesDoor_ThenCorridorWindows_ThenOutside()
        {
            var d = NewDrill();
            Assert.AreEqual(AtDoor.X, d.GuideTarget.X, 0.001f);
            Assert.AreEqual(GuideKind.Door, d.GuideTargetKind);
            Stay(d, AtDoor, 0.2f);
            Hold(d, BlockedExitAction.SealDoor, AtDoor, 3.2f);
            Assert.AreEqual(0.5f, d.GuideTarget.Z, 0.001f, "an open corridor window is next");
            Assert.AreEqual(GuideKind.CorridorWindow, d.GuideTargetKind);
            var layout = ExamRoom();
            for (int i = 0; i < 3; i++)
            {
                Stay(d, layout.CorridorWindows[i], 0.2f);
                Hold(d, BlockedExitAction.CloseWindow, layout.CorridorWindows[i], 1.7f);
            }
            Assert.AreEqual(6.0f, d.GuideTarget.Z, 0.001f, "then the outside windows");
            Assert.AreEqual(GuideKind.OutsideWindow, d.GuideTargetKind);
        }

        [Test]
        public void TimeRunsOut_At180Seconds()
        {
            var d = NewDrill();
            Stay(d, Start, 181f);
            Assert.IsTrue(d.Finished);
            Assert.AreEqual(BlockedExitFail.TimeUp, d.Fail);
        }

        [Test]
        public void LostTracking_PausesTheClock()
        {
            var d = NewDrill();
            for (int i = 0; i < 100; i++) d.Tick(Step, Start, Standing, false);
            Assert.AreEqual(0f, d.Elapsed, 0.001f);
            Assert.IsFalse(d.Revealed);
        }
    }
}
