using System;
using NUnit.Framework;

namespace FireSafety.Tests
{
    public class ExtinguisherTests
    {
        const float Dt = 0.1f;
        const float H = 1.4f;

        // Door at the origin, fire 4 m in front of it, extinguisher 0.5 m to the right of the door.
        static readonly FloorPoint Door = new FloorPoint(0f, 0f);
        static readonly FloorPoint Fire = new FloorPoint(0f, 4f);
        static readonly FloorPoint Ext = new FloorPoint(0.5f, 0.3f);
        // 2 m from the fire with the door behind.
        static readonly FloorPoint SprayPos = new FloorPoint(0f, 2f);

        static ExtinguisherDrill Make(ExtinguisherTuning t = null, FireSituation situation = FireSituation.SmallFire)
        {
            var layout = new ExtinguisherLayout { Door = Door, Fire = Fire, Extinguisher = Ext };
            return new ExtinguisherDrill(new DrillTuning(), t ?? new ExtinguisherTuning(), layout, Door, H, situation);
        }

        static AimDirection AtBase(FloorPoint from, float side = 0f)
        {
            return AimDirection.Towards(from, H, new FloorPoint(Fire.X + side, Fire.Z), 0.15f);
        }

        static AimDirection AtFlames(FloorPoint from)
        {
            return AimDirection.Towards(from, H, Fire, 0.8f);
        }

        static void Run(ExtinguisherDrill d, float seconds, FloorPoint at, AimDirection aim)
        {
            int n = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < n && !d.Finished; i++) d.Tick(Dt, at, H, aim);
        }

        /// <summary>Spray while sweeping left-right across the base, one full sweep per second.</summary>
        static float SweepUntilOut(ExtinguisherDrill d, float maxSeconds)
        {
            float t = 0f;
            d.SetTrigger(true);
            while (t < maxSeconds && !d.FireOut && !d.Finished && d.PowderLeft > 0f)
            {
                float side = 0.25f * (float)Math.Sin(2.0 * Math.PI * t);
                d.Tick(Dt, SprayPos, H, AtBase(SprayPos, side));
                t += Dt;
            }
            d.SetTrigger(false);
            return t;
        }

        /// <summary>Alarm, pick up, gauge, pin; ends standing at the spray position.</summary>
        static void Prepare(ExtinguisherDrill d, bool alarm = true)
        {
            Run(d, 1f, Door, AtFlames(Door));
            if (alarm) d.RaiseAlarm();
            Assert.IsTrue(d.StartHold(ExtinguisherAction.PickUp), "can pick up at the door");
            Run(d, 1.1f, Ext, AtFlames(Ext));
            Assert.IsTrue(d.PickedUp, "picked up");
            Assert.IsTrue(d.CheckGauge(true), "gauge");
            Assert.IsTrue(d.PullPin(), "pin");
            // Walk to 2 m from the fire and wait for the flames (they show at 5 s).
            Run(d, 3.5f, SprayPos, AtBase(SprayPos));
            Assert.IsTrue(d.FlamesShown, "flames by now");
        }

        [Test]
        public void SprayingTheEmbersPreventsTheFlareUp()
        {
            var d = Make(null, FireSituation.Reignition);
            Prepare(d);
            SweepUntilOut(d, 9f);
            d.SetTrigger(true);
            Assert.IsTrue(d.EmbersLeft);
            Assert.AreEqual(ExtinguisherStep.CoolEmbers, d.NextStep);
            Run(d, 2f, SprayPos, AtBase(SprayPos));
            Assert.IsTrue(d.EmbersCooled && !d.EmbersLeft);
            d.SetTrigger(false);
            Run(d, 5.1f, SprayPos, AtBase(SprayPos));
            Assert.IsFalse(d.Reignited, "it does not come back");
            Assert.IsTrue(d.Report());
            Assert.AreEqual(0, d.Mistakes.Count);
            Assert.AreEqual(100f, d.Score, 0.01f);
            Assert.IsTrue(Contains(d.Done, ExtinguisherGood.CooledEmbers));
        }

        [Test]
        public void TheBurstThatPutsItOutDoesNotCoolTheEmbersByItself()
        {
            var d = Make(null, FireSituation.Reignition);
            Prepare(d);
            d.SetTrigger(true);
            for (int i = 0; i < 400 && !d.FireOut; i++) d.Tick(Dt, SprayPos, H, AtBase(SprayPos));
            Assume(d.FireOut || d.PowderLeft <= 0f);
            for (int i = 0; i < 20; i++) { d.SetTrigger(true); d.Tick(Dt, SprayPos, H, AtBase(SprayPos)); }
            Assert.IsFalse(d.EmbersCooled, "the trigger was never let go");
        }

        static void Assume(bool ok) { Assert.IsTrue(ok, "set-up"); }

        [Test]
        public void StayingRightAtTheFireEndsInABurn()
        {
            var close = new FloorPoint(0f, 3.3f);
            var d = Make();
            Prepare(d);
            Run(d, 1.5f, close, AtFlames(close));
            Assert.IsTrue(d.BurnCountdown < 0f, "no countdown before the warning");
            Run(d, 3f, close, AtFlames(close));
            Assert.IsTrue(d.BurnCountdown > 0f && !d.Finished);
            Run(d, 0.5f, SprayPos, AtFlames(SprayPos));
            Assert.IsTrue(d.BurnCountdown < 0f, "stepping back is enough");
            Run(d, 6.5f, close, AtFlames(close));
            Assert.IsFalse(d.Finished);
            Run(d, 1f, close, AtFlames(close));
            Assert.AreEqual(ExtinguisherFail.Burned, d.Fail);
            Assert.IsFalse(d.Passed);
        }

        [Test]
        public void DoingNothingScoresZero()
        {
            foreach (FireSituation s in Enum.GetValues(typeof(FireSituation)))
            {
                var idle = Make(null, s);
                Run(idle, 200f, Door, AtFlames(Door));
                Assert.IsTrue(idle.Finished && !idle.Passed, s.ToString());
                Assert.AreEqual(0f, idle.Score, 0.01f, s.ToString());
                Assert.IsTrue(idle.Missing.Count >= 4, s.ToString());
            }

            // Walks straight up to the fire and stays there.
            var close = new FloorPoint(0f, 3.3f);
            var burned = Make(null, FireSituation.LowPressure);
            Run(burned, 30f, close, AtFlames(close));
            Assert.AreEqual(ExtinguisherFail.Burned, burned.Fail);
            Assert.AreEqual(0f, burned.Score, 0.01f);
            Assert.AreEqual(5, burned.Missing.Count);
        }

        [Test]
        public void AFailedRunScoresOnlyTheStepsDoneRight()
        {
            var close = new FloorPoint(0f, 3.3f);
            var d = Make();
            Prepare(d);
            Run(d, 8f, close, AtFlames(close));
            Assert.AreEqual(ExtinguisherFail.Burned, d.Fail);
            Assert.AreEqual(40f, d.Score, 0.01f, "3 of 6 steps, one mistake");
            Assert.AreEqual(3, d.Missing.Count);
            Assert.AreEqual(0, d.Stars);
        }

        [Test]
        public void AFailedRunStaysBelowThePassScore()
        {
            var d = Make(null, FireSituation.Reignition);
            Prepare(d);
            SweepUntilOut(d, 9f);
            Assert.IsTrue(d.EmbersLeft);
            d.Report();
            Assert.AreEqual(ExtinguisherFail.LeftEmbers, d.Fail);
            Assert.AreEqual(69f, d.Score, 0.01f);
        }

        [Test]
        public void LeavingWithoutTheBellIsAMistakeUnlessItHasSpread()
        {
            var d = Make(null, FireSituation.LargeFire);
            Run(d, 6f, Door, AtFlames(Door));
            Assert.IsFalse(new ExtinguisherDrill(new DrillTuning(), new ExtinguisherTuning(), new ExtinguisherLayout { Door = Door, Fire = Fire, Extinguisher = Ext }, Door, H).CanRingBell, "nothing burns yet");
            d.RaiseAlarm();
            Assert.IsFalse(d.BellRung, "shouting is not ringing");
            Assert.IsTrue(d.StartHold(ExtinguisherAction.LeaveRoom));
            Run(d, 2.1f, Door, AtFlames(Door));
            Assert.IsFalse(d.RingBell(), "too late, outside");
            Assert.IsTrue(d.Dial("114"));
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.NoBell);
            Assert.AreEqual(90f, d.Score, 0.01f);
        }

        [Test]
        public void NothingToDoUntilTheFireIsFound()
        {
            foreach (FireSituation f in Enum.GetValues(typeof(FireSituation)))
            {
                var d = Make(null, f);
                d.FireSeen = false;
                Run(d, 8f, Ext, AtFlames(Ext));
                Assert.IsFalse(d.FlamesShown, "the flames wait for the learner");
                Assert.IsFalse(d.RaiseAlarm(), "no alarm yet");
                Assert.IsFalse(d.CanPickUp || d.CanLeave, "no extinguisher, no leaving yet");
                Assert.AreEqual(Fire.X, d.GuideTarget.X);
                Assert.AreEqual(Fire.Z, d.GuideTarget.Z);
                d.FireSeen = true;
                Assert.IsTrue(d.CanRaiseAlarm && !d.FlamesShown, "found: shout");
                Run(d, 2.2f, Ext, AtFlames(Ext));
                Assert.IsTrue(d.FlamesShown, "flames shortly after");
            }
            // Never found: it burns and spreads all the same, and then the way out is offered.
            var lost = Make();
            lost.FireSeen = false;
            Run(lost, 16f, Door, AtFlames(Door));
            Assert.IsTrue(lost.FlamesShown);
            for (int i = 0; i < 60 && lost.Phase != ExtinguisherPhase.MustLeave; i++) Run(lost, 1f, Door, AtFlames(Door));
            Assert.IsTrue(lost.CanLeave && lost.CanRaiseAlarm, "not locked in");
        }

        [Test]
        public void PinComesOutOnlyTheRightWay()
        {
            // Way out: to the right. A full pull is 100 pixels.
            Assert.IsTrue(ExtinguisherDrill.PinSwipe01(100f, 0f, 1f, 0f, 100f) >= 0.99f, "straight out");
            Assert.IsTrue(ExtinguisherDrill.PinSwipe01(130f, 65f, 1f, 0f, 100f) >= 0.9f, "a thumb's arc still works");
            Assert.AreEqual(0f, ExtinguisherDrill.PinSwipe01(-200f, 0f, 1f, 0f, 100f), "pushing it in");
            Assert.AreEqual(0f, ExtinguisherDrill.PinSwipe01(0f, 200f, 1f, 0f, 100f), "up");
            Assert.AreEqual(0f, ExtinguisherDrill.PinSwipe01(0f, -200f, 1f, 0f, 100f), "down");
            Assert.AreEqual(0f, ExtinguisherDrill.PinSwipe01(50f, 160f, 1f, 0f, 100f), "mostly sideways");
        }

        [Test]
        public void PickUp_NeedsTheCameraOnTheExtinguisher()
        {
            var d = Make();
            Run(d, 1f, Door, AtFlames(Door));
            d.RaiseAlarm();
            Run(d, 0.5f, Ext, AtFlames(Ext));
            d.FacingExtinguisher = false;
            Assert.IsFalse(d.StartHold(ExtinguisherAction.PickUp), "looking away");
            d.FacingExtinguisher = true;
            Assert.IsTrue(d.StartHold(ExtinguisherAction.PickUp), "looking at it");
            Run(d, 0.4f, Ext, AtFlames(Ext));
            d.FacingExtinguisher = false;
            Run(d, 1.5f, Ext, AtFlames(Ext));
            Assert.IsFalse(d.PickedUp, "turning away cancels the hold");
        }

        [Test]
        public void FlamesShowAfterSmokeOnlyPhase()
        {
            var d = Make();
            Run(d, 4.9f, Door, AtFlames(Door));
            Assert.IsFalse(d.FlamesShown);
            Run(d, 0.2f, Door, AtFlames(Door));
            Assert.IsTrue(d.FlamesShown);
            Assert.AreEqual(ExtinguisherPhase.Burning, d.Phase);
        }

        [Test]
        public void AimClassification()
        {
            var t = new ExtinguisherTuning();
            Assert.AreEqual(AimZone.Base, ExtinguisherDrill.ClassifyAim(SprayPos, H, AtBase(SprayPos), Fire, t));
            Assert.AreEqual(AimZone.Flames, ExtinguisherDrill.ClassifyAim(SprayPos, H, AtFlames(SprayPos), Fire, t));
            Assert.AreEqual(AimZone.High, ExtinguisherDrill.ClassifyAim(SprayPos, H, AimDirection.Towards(SprayPos, H, Fire, 1.6f), Fire, t));
            Assert.AreEqual(AimZone.Low, ExtinguisherDrill.ClassifyAim(SprayPos, H, AimDirection.Towards(SprayPos, H, new FloorPoint(0f, 2.8f), 0f), Fire, t));
            Assert.AreEqual(AimZone.Off, ExtinguisherDrill.ClassifyAim(SprayPos, H, new AimDirection(0f, 0f, -1f), Fire, t), "facing away");
            Assert.AreEqual(AimZone.Off, ExtinguisherDrill.ClassifyAim(SprayPos, H, AimDirection.Towards(SprayPos, H, new FloorPoint(1.5f, 4f), 0.5f), Fire, t), "beside the fire");
            // Aiming at the floor just in front of the bin counts as the base.
            Assert.AreEqual(AimZone.Base, ExtinguisherDrill.ClassifyAim(SprayPos, H, AimDirection.Towards(SprayPos, H, new FloorPoint(0f, 3.6f), 0f), Fire, t));
        }

        [Test]
        public void SweepingTheBasePutsFireOutInAboutFiveSeconds()
        {
            var d = Make();
            Prepare(d);
            float t = SweepUntilOut(d, 9f);
            Assert.IsTrue(d.FireOut, "fire out");
            Assert.AreEqual(ExtinguisherPhase.Out, d.Phase);
            Assert.AreEqual(5f, t, 0.6f, "seconds of spray");
            Assert.Greater(d.PowderLeft, 3f, "powder left");
        }

        [Test]
        public void HoldingStillAtTheBaseRunsOutOfPowder()
        {
            var d = Make();
            Prepare(d);
            float healthAtEmpty = -1f;
            d.Changed += e => { if (e == ExtinguisherEvent.OutOfPowder) healthAtEmpty = d.FireHealth; };
            d.SetTrigger(true);
            Run(d, 10f, SprayPos, AtBase(SprayPos));
            Assert.IsFalse(d.FireOut);
            Assert.AreEqual(0f, d.PowderLeft, 0.001f);
            Assert.AreEqual(ExtinguisherPhase.MustLeave, d.Phase);
            Assert.AreEqual(100f - 8f * 9f, healthAtEmpty, 1f, "8 per second for 9 s");
            Assert.Greater(d.FireHealth, healthAtEmpty, "grows back once empty");
            Assert.AreEqual(ExtinguisherStep.RingBell, d.NextStep);
        }

        [Test]
        public void SprayingTheFlamesDoesNothingAndCountsAsWaste()
        {
            var d = Make();
            Prepare(d);
            d.SetTrigger(true);
            Run(d, 3f, SprayPos, AtFlames(SprayPos));
            d.SetTrigger(false);
            Assert.AreEqual(100f, d.FireHealth, 0.01f);
            Assert.AreEqual(AimFeedback.AimLower, d.Feedback);

            SweepUntilOut(d, 6f);
            Assert.IsTrue(d.FireOut, "out with the powder left");
            Run(d, 5.1f, SprayPos, AtBase(SprayPos));
            Assert.IsTrue(d.Report());
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.WastedPowder);
        }

        [Test]
        public void FireGrowsBackWhenSprayingStops()
        {
            var d = Make();
            Prepare(d);
            d.SetTrigger(true);
            Run(d, 2f, SprayPos, AtBase(SprayPos));
            d.SetTrigger(false);
            float h = d.FireHealth;
            Run(d, 2f, SprayPos, AtBase(SprayPos));
            Assert.AreEqual(h + 10f, d.FireHealth, 0.6f, "+5 per second");
        }

        [Test]
        public void TriggerWithPinInIsOneMistakeAndNoPowder()
        {
            var d = Make();
            Run(d, 1f, Door, AtFlames(Door));
            d.RaiseAlarm();
            d.StartHold(ExtinguisherAction.PickUp);
            Run(d, 1.1f, Ext, AtFlames(Ext));
            int locked = 0;
            d.Changed += e => { if (e == ExtinguisherEvent.TriggerLocked) locked++; };
            for (int i = 0; i < 2; i++)
            {
                d.SetTrigger(true);
                Run(d, 1f, SprayPos, AtBase(SprayPos));
                d.SetTrigger(false);
            }
            Assert.AreEqual(2, locked);
            Assert.AreEqual(9f, d.PowderLeft, 0.001f);
            Assert.AreEqual(1, d.Mistakes.Count);
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.TriggerWithPin);
        }

        [Test]
        public void PinNeedsGaugeCheckAndWrongGaugeAnswerIsNotAMistake()
        {
            var d = Make();
            Run(d, 1f, Door, AtFlames(Door));
            d.RaiseAlarm();
            d.StartHold(ExtinguisherAction.PickUp);
            Run(d, 1.1f, Ext, AtFlames(Ext));
            Assert.IsFalse(d.PullPin(), "gauge first");
            Assert.IsFalse(d.CheckGauge(false));
            Assert.IsFalse(d.GaugeChecked);
            Assert.AreEqual(0, d.Mistakes.Count);
            Assert.IsTrue(d.CheckGauge(true));
            Assert.IsTrue(d.PullPin());
        }

        [Test]
        public void PickingUpWithoutAlarmIsAMistake()
        {
            var d = Make();
            Prepare(d, alarm: false);
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.NoAlarm);
            Assert.IsTrue(d.RaiseAlarm(), "still allowed later");
            Assert.IsFalse(Contains(d.Done, ExtinguisherGood.RaisedAlarm), "late alarm earns nothing");
        }

        [Test]
        public void FullRunWithGoodTechniquePassesWithFullScore()
        {
            var d = Make();
            Prepare(d);
            SweepUntilOut(d, 9f);
            Assert.IsFalse(d.CanReport && d.WatchSeconds >= 5f);
            Run(d, 5.1f, SprayPos, AtBase(SprayPos));
            Assert.AreEqual(ExtinguisherStep.Report, d.NextStep);
            Assert.IsTrue(d.Report());
            Assert.IsTrue(d.Passed);
            Assert.AreEqual(0, d.Mistakes.Count);
            Assert.AreEqual(100f, d.Score, 0.01f);
            Assert.AreEqual(3, d.Stars);
            CollectionAssert.Contains(d.Done, ExtinguisherGood.Swept);
            CollectionAssert.Contains(d.Done, ExtinguisherGood.AimedAtBase);
            CollectionAssert.Contains(d.Done, ExtinguisherGood.Watched);
        }

        [Test]
        public void ReportingBeforeWatchingIsAMistake()
        {
            var d = Make();
            Prepare(d);
            SweepUntilOut(d, 9f);
            Run(d, 2f, SprayPos, AtBase(SprayPos));
            Assert.IsTrue(d.Report());
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.NotWatched);
            Assert.AreEqual(90f, d.Score, 0.01f);
        }

        [Test]
        public void LookingAwayDoesNotCountAsWatching()
        {
            var d = Make();
            Prepare(d);
            SweepUntilOut(d, 9f);
            float before = d.WatchSeconds;
            Run(d, 6f, SprayPos, new AimDirection(0f, 0f, -1f));
            Assert.AreEqual(before, d.WatchSeconds, 0.001f);
        }

        [Test]
        public void FireSpreadsAt40SecondsAndStayingFails()
        {
            var d = Make();
            Run(d, 40.1f, Door, AtFlames(Door));
            Assert.IsTrue(d.Spread);
            Assert.AreEqual(ExtinguisherPhase.MustLeave, d.Phase);
            Assert.AreEqual(Door.X, d.GuideTarget.X, 0.001f);
            Run(d, 21f, SprayPos, AtFlames(SprayPos));
            Assert.IsTrue(d.Finished);
            Assert.AreEqual(ExtinguisherFail.StayedAfterSpread, d.Fail);
        }

        [Test]
        public void ShortBurstThenWaitingStillSpreads()
        {
            var d = Make();
            float spreadAt = -1f;
            d.Changed += e => { if (e == ExtinguisherEvent.FireSpread) spreadAt = d.Elapsed; };
            Prepare(d);
            // One short burst at the base: the fire stays strong (above 70 %), then the learner just waits.
            d.SetTrigger(true);
            Run(d, 1f, SprayPos, AtBase(SprayPos));
            d.SetTrigger(false);
            Assert.Greater(d.FireStrength01, 0.7f);
            Run(d, 40f, SprayPos, AtBase(SprayPos));
            Assert.IsTrue(d.Spread, "spreads although the learner sprayed once");
            Assert.AreEqual(ExtinguisherPhase.MustLeave, d.Phase);
            Assert.AreEqual(40f, spreadAt, 1.5f, "40 s of strong fire in total (the burst did not drop it below 70 %)");
        }

        [Test]
        public void GoodTechniqueNeverSpreads()
        {
            var t = new ExtinguisherTuning { spreadSeconds = 12f };
            var d = Make(t);
            Prepare(d);
            SweepUntilOut(d, 9f);
            Assert.IsTrue(d.FireOut);
            Run(d, 30f, SprayPos, AtBase(SprayPos));
            Assert.IsFalse(d.Spread);
        }

        [Test]
        public void LeavingAndCallingAfterSpreadPassesCappedAt80()
        {
            var d = Make();
            Run(d, 1f, Door, AtFlames(Door));
            d.RaiseAlarm();
            Run(d, 39.5f, Door, AtFlames(Door));
            Assert.IsTrue(d.Spread);
            Assert.IsTrue(d.StartHold(ExtinguisherAction.LeaveRoom));
            Run(d, 2.1f, Door, AtFlames(Door));
            Assert.IsTrue(d.LeftRoom);
            Run(d, 30f, Door, AtFlames(Door));
            Assert.IsFalse(d.Finished, "outside the room the 20 s rule no longer applies");
            Assert.IsFalse(d.Dial("113"));
            Assert.IsTrue(d.Dial("114"));
            Assert.IsTrue(d.Finished);
            Assert.IsTrue(d.Escaped);
            Assert.IsTrue(d.Passed);
            Assert.AreEqual(80f, d.Score, 0.01f, "one wrong number is -10 from 100, then capped at 80");
            Assert.AreEqual(2, d.Stars);
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.WrongNumber);
        }

        [Test]
        public void StartingToSprayWithTheDoorInFrontIsAMistake()
        {
            var d = Make();
            Prepare(d);
            // Stand beyond the fire so the door is on the same side as the fire.
            var wrong = new FloorPoint(0f, 6f);
            d.SetTrigger(true);
            Run(d, 0.5f, wrong, AimDirection.Towards(wrong, H, Fire, 0.15f));
            d.SetTrigger(false);
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.WrongSide);
        }

        [Test]
        public void StandingTooCloseForMoreThanTwoSecondsIsOneMistake()
        {
            var d = Make();
            Prepare(d);
            var close = new FloorPoint(0f, 3.3f);
            Run(d, 1.5f, close, AtFlames(close));
            Assert.AreEqual(0, d.Mistakes.Count);
            Run(d, 5f, close, AtFlames(close));
            Assert.AreEqual(1, d.Mistakes.Count);
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.TooClose);
            Assert.AreEqual(AimFeedback.StepBack, d.Feedback);
        }

        [Test]
        public void TooFarDoesNoDamage()
        {
            var d = Make();
            Prepare(d);
            var far = new FloorPoint(0f, 0.6f);
            d.SetTrigger(true);
            Run(d, 2f, far, AtBase(far));
            Assert.AreEqual(100f, d.FireHealth, 0.01f);
            Assert.AreEqual(AimFeedback.MoveCloser, d.Feedback);
        }

        [Test]
        public void TimesOutAt120Seconds()
        {
            var t = new ExtinguisherTuning { spreadSeconds = 1000f };
            var d = Make(t);
            Run(d, 121f, Door, AtFlames(Door));
            Assert.IsTrue(d.Finished);
            Assert.AreEqual(ExtinguisherFail.TimeUp, d.Fail);
            Assert.AreEqual(0, d.Stars);
        }

        [Test]
        public void TrackingLossPausesTheClock()
        {
            var d = Make();
            for (int i = 0; i < 100; i++) d.Tick(Dt, Door, H, AtFlames(Door), tracking: false);
            Assert.AreEqual(0f, d.Elapsed, 0.001f);
            Assert.IsFalse(d.FlamesShown);
        }

        static void TakeExtinguisher(ExtinguisherDrill d)
        {
            Assert.IsTrue(d.StartHold(ExtinguisherAction.PickUp), "pick up");
            Run(d, 1.1f, Ext, AtFlames(Ext));
        }

        static void LeaveAndCall(ExtinguisherDrill d)
        {
            Run(d, 0.1f, Ext, AtFlames(Ext));
            Assert.IsTrue(d.RingBell(), "bell");
            Run(d, 0.1f, Door, AtFlames(Door));
            Assert.IsTrue(d.StartHold(ExtinguisherAction.LeaveRoom), "leave");
            Run(d, 2.1f, Door, AtFlames(Door));
            Assert.IsTrue(d.LeftRoom, "left");
            Assert.IsTrue(d.Dial("114"));
        }

        [Test]
        public void RedGaugeMeansLeaveForFullScore()
        {
            var d = Make(null, FireSituation.LowPressure);
            Run(d, 6f, Door, AtFlames(Door));
            d.RaiseAlarm();
            TakeExtinguisher(d);
            Assert.IsFalse(d.CheckGauge(true), "it is red");
            Assert.AreEqual(1, d.GaugeMisreads);
            Assert.IsTrue(d.CheckGauge(false));
            Assert.AreEqual(LeaveCause.NoPressure, d.LeaveCause);
            Assert.IsFalse(d.CanPullPin);
            Assert.IsFalse(d.HoldsUsableExtinguisher);
            LeaveAndCall(d);
            Assert.AreEqual(100f, d.Score, 0.01f);
            Assert.IsTrue(Contains(d.Done, ExtinguisherGood.RightDecision));
        }

        [Test]
        public void LargeFireLeavingAtOnceIsFullScore()
        {
            var d = Make(null, FireSituation.LargeFire);
            Run(d, 1f, Door, AtFlames(Door));
            d.RaiseAlarm();
            Assert.IsFalse(d.ShouldEscape, "only smoke so far");
            Run(d, 5f, Door, AtFlames(Door));
            Assert.IsTrue(d.ShouldEscape);
            Assert.AreEqual(ExtinguisherStep.RingBell, d.NextStep);
            Assert.AreEqual(Door.X, d.GuideTarget.X, "the bell is a button; the way is to the door");
            Assert.AreEqual(5, HudProgress.Extinguisher(d).Total);
            Assert.AreEqual(7, HudProgress.Extinguisher(d, false).Total, "test mode does not give it away");
            LeaveAndCall(d);
            Assert.AreEqual(100f, d.Score, 0.01f);
            Assert.AreEqual(3, d.Stars);
            Assert.IsFalse(d.Spread);
        }

        [Test]
        public void TakingTheExtinguisherToALargeFireIsAMistake()
        {
            var d = Make(null, FireSituation.LargeFire);
            Run(d, 6f, Door, AtFlames(Door));
            d.RaiseAlarm();
            TakeExtinguisher(d);
            Assert.AreEqual(ExtinguisherPhase.MustLeave, d.Phase);
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.FoughtLargeFire);
            Assert.IsFalse(d.CanCheckGauge);
            LeaveAndCall(d);
            Assert.AreEqual(90f, d.Score, 0.01f);
            Assert.IsFalse(Contains(d.Done, ExtinguisherGood.RightDecision));
        }

        [Test]
        public void HoldingItAlreadyWhenALargeFireShowsIsNoMistake()
        {
            var d = Make(null, FireSituation.LargeFire);
            Run(d, 1f, Door, AtFlames(Door));
            d.RaiseAlarm();
            TakeExtinguisher(d);
            Run(d, 4f, Door, AtFlames(Door));
            Assert.AreEqual(LeaveCause.TooLarge, d.LeaveCause);
            Assert.AreEqual(0, d.Mistakes.Count);
        }

        [Test]
        public void WaitingInALargeFireIsSlowAndThenFails()
        {
            var d = Make(null, FireSituation.LargeFire);
            Run(d, 30.2f, Door, AtFlames(Door));
            Assert.IsTrue(d.Spread);
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.SlowToLeave);
            Run(d, 21f, Door, AtFlames(Door));
            Assert.AreEqual(ExtinguisherFail.StayedAfterSpread, d.Fail);
        }

        [Test]
        public void ChoosingToLeaveAFireYouCouldPutOutIsCapped()
        {
            var d = Make();
            Run(d, 6f, Door, AtFlames(Door));
            d.RaiseAlarm();
            LeaveAndCall(d);
            Assert.AreEqual(80f, d.Score, 0.01f);
        }

        [Test]
        public void ReignitionPutOutAgainIsFullScore()
        {
            var d = Make(null, FireSituation.Reignition);
            Prepare(d);
            SweepUntilOut(d, 9f);
            Assert.IsTrue(d.EmbersLeft);
            Run(d, 4.2f, SprayPos, AtBase(SprayPos));
            Assert.IsTrue(d.Reignited);
            Assert.AreEqual(ExtinguisherPhase.Burning, d.Phase);
            SweepUntilOut(d, 9f);
            Assert.IsTrue(d.FireOut, "enough powder left for the second time");
            Assert.Less(d.ReactionSeconds, 1f);
            Run(d, 5.1f, SprayPos, AtBase(SprayPos));
            Assert.IsTrue(d.FireOut, "it only comes back once");
            Assert.IsTrue(d.Report());
            Assert.AreEqual(0, d.Mistakes.Count);
            Assert.AreEqual(100f, d.Score, 0.01f);
            Assert.IsTrue(Contains(d.Done, ExtinguisherGood.HandledReignition));
        }

        [Test]
        public void WalkingAwayFromEmbersFails()
        {
            var d = Make(null, FireSituation.Reignition);
            Prepare(d);
            SweepUntilOut(d, 9f);
            Run(d, 1f, SprayPos, AtBase(SprayPos));
            Assert.IsTrue(d.Report());
            Assert.IsFalse(d.Passed);
            Assert.AreEqual(ExtinguisherFail.LeftEmbers, d.Fail);
        }

        [Test]
        public void LookingAwayDuringReignitionIsASlowReaction()
        {
            var d = Make(null, FireSituation.Reignition);
            Prepare(d);
            SweepUntilOut(d, 9f);
            Run(d, 11f, SprayPos, new AimDirection(0f, 0f, -1f));
            CollectionAssert.Contains(d.Mistakes, ExtinguisherMistake.SlowToReact);
        }

        [Test]
        public void WarningsAreRaisedWhenTheMistakeHappens()
        {
            var d = Make();
            Prepare(d);
            int close = 0, side = 0;
            d.Changed += e =>
            {
                if (e == ExtinguisherEvent.TooCloseMistake) close++;
                if (e == ExtinguisherEvent.WrongSideMistake) side++;
            };
            var beyond = new FloorPoint(0f, 4.7f);
            Assert.IsTrue(d.DoorIsBehind);
            Run(d, 3f, beyond, AimDirection.Towards(beyond, H, Fire, 0.15f));
            Assert.IsTrue(d.TooCloseNow);
            Assert.IsFalse(d.DoorIsBehind);
            d.SetTrigger(true);
            Run(d, 0.5f, beyond, AimDirection.Towards(beyond, H, Fire, 0.15f));
            Assert.AreEqual(1, close);
            Assert.AreEqual(1, side);
        }

        static bool Contains(System.Collections.Generic.IReadOnlyList<ExtinguisherGood> list, ExtinguisherGood g)
        {
            foreach (var x in list) if (x == g) return true;
            return false;
        }
    }
}
