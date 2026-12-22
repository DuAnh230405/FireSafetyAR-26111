namespace FireSafety
{
    /// <summary>Vietnamese strings of the "small fire in the classroom" (extinguisher) scenario.</summary>
    public static class VNExtinguisher
    {
        public const string Title = "Kịch bản 1: Đám cháy nhỏ trong lớp";
        public const string BriefTitle = "Tình huống";
        public const string BriefBody = "Bạn đang ở trong lớp thì thùng rác cuối lớp bốc khói. Cửa chính là lối thoát duy nhất, gần cửa có một bình chữa cháy.\n\nHãy quan sát và tự quyết định: DẬP LỬA hay RỜI PHÒNG.";
        public const string BriefPractice = "LUYỆN TẬP – có gợi ý từng bước";
        public const string BriefTest = "KIỂM TRA";
        public const string BriefTestNote = "Tình huống ngẫu nhiên, không có gợi ý";
        public const string SituationSmall = "Lửa nhỏ";
        public const string SituationLow = "Bình lỗi áp";
        public const string SituationLarge = "Lửa lớn";
        public const string SituationReignite = "Cháy lại";
        public const string EmbersHint = "Còn khói đen: có thể cháy lại! Đứng tại chỗ, giữ bình sẵn sàng";
        public const string Reignited = "Lửa bùng lại! Phun ngay vào gốc lửa";
        public const string SlowReaction = "Phun lại ngay, đừng để lửa lớn lên";
        public const string FailEmbers = "Rời đi khi còn khói đen: lửa bùng lại mà không ai trông.";
        public const string ModePractice = "Luyện tập";
        public const string ModeTest = "Kiểm tra";

        // Marking (instructor).
        public const string MarkDoor = "Chạm vào ngưỡng cửa chính";
        public const string MarkFire = "Chạm lên sàn chỗ đặt thùng rác bén lửa (cách cửa ít nhất 2 m)";
        public const string MarkFireTooNear = "Chỗ này quá gần cửa. Chọn chỗ cách cửa ít nhất 2 m";
        public const string MarkExtinguisher = "Chạm vào tường chỗ treo bình chữa cháy, hoặc bấm Bỏ qua để đặt cạnh cửa";
        public const string MarkDoorTitle = "Bước 1/3 – Cửa chính";
        public const string MarkDoorBody = "Đứng trong lớp, hướng camera vào cửa chính và chạm vào SÀN ngay ngưỡng cửa. Đây là lối thoát khi không dập được lửa.";
        public const string MarkFireTitle = "Bước 2/3 – Chỗ cháy";
        public const string MarkFireBody = "Chạm lên SÀN chỗ đặt thùng rác bén lửa, ví dụ cuối lớp, cách cửa chính ít nhất 2 m (nên 3 m). Dẹp lối đi quanh chỗ đó.";
        public const string MarkExtTitle = "Bước 3/3 – Bình chữa cháy";
        public const string MarkExtBody = "Chạm lên SÀN ngay dưới chỗ treo bình chữa cháy, nên gần cửa. Không có chỗ treo thì bấm Bỏ qua: app đặt bình cạnh cửa.";
        public const string MarkSkip = "Bỏ qua (đặt cạnh cửa)";
        public const string MarkUndo = "Xóa điểm vừa chạm";
        public const string MarkFloorMiss = "Chưa thấy sàn ở chỗ chạm. Hướng camera xuống sàn rồi chạm lại.";
        public const string MarkFireTooNearFormat = "Chỗ này chỉ cách cửa {0:0.0} m. Chọn chỗ cách cửa ít nhất 2 m (nên 3 m).";
        public const string MarkAddedDoor = "Đã đánh dấu cửa chính.";
        public const string MarkAddedFire = "Đã đánh dấu chỗ cháy.";
        public const string MarkerDoor = "CỬA CHÍNH";
        public const string MarkerFire = "CHỖ CHÁY";
        public const string GuideExtinguisher = "Bình chữa cháy";
        public const string GuideDoor = "Cửa chính";
        public const string ActPullPin = "Rút chốt";
        public const string HudTitle = "Đám cháy nhỏ trong lớp";
        public const string HudPickUp = "Lấy bình\n(giữ 1 giây)";
        public const string HudLeave = "Ra ngoài,\nđóng cửa\n(giữ 2 giây)";
        public const string HudReport = "Báo cho\nbảo vệ";

        // Banner messages.
        public const string Smoke = "Thùng rác đang bốc khói…";
        public const string Flames = "Cháy! Hô hoạn để mọi người biết";
        public const string Alarmed = "Lửa còn nhỏ, lối ra thông thoáng. Lấy bình chữa cháy gần cửa";
        public const string Observe = "Đã hô hoạn. Quan sát: lửa còn nhỏ hay đã lớn?";
        public const string LargeFire = "Lửa đã quá lớn! Không dập, rời khỏi phòng ngay";
        public const string TooLargeTaken = "Lửa quá lớn cho một bình! Bỏ bình, rời khỏi phòng";
        public const string NoPressure = "Đúng: vạch đỏ là hết áp suất. Bỏ bình, rời khỏi phòng";
        public const string NoPressureLeave = "Bình không dùng được. Rời khỏi phòng, đóng cửa lại";
        public const string TooClose = "Quá gần lửa! Lùi lại, đứng cách 1,5–2 m";
        public const string WrongSide = "Cửa phải ở SAU LƯNG bạn. Vòng lại để giữ lối thoát";
        public const string TestSmoke = "Có gì đó đang bốc khói…";
        public const string TestFire = "Có cháy! Xử lý theo những gì bạn đã học";
        public const string TestHolding = "Bạn đang cầm bình. Chạm và kéo trực tiếp trên bình";
        public const string TestOut = "Lửa đã tắt. Bạn làm gì tiếp theo?";
        public const string TestLeft = "Bạn đã ra ngoài. Làm gì tiếp theo?";
        public const string PickUpHint = "Chạm giữ vào bình (hoặc nút Lấy bình) 1 giây";
        public const string GaugeQuestion = "Chạm vào ĐỒNG HỒ trên bình để kiểm tra áp suất (vuốt để xoay bình)";
        public const string GaugeOk = "Đúng: kim ở vạch xanh, bình đủ áp suất";
        public const string GaugeWrong = "Nhìn lại kim đồng hồ: vùng xanh là đủ áp suất, vùng đỏ là không dùng được";
        public const string PullPinHint = "Đặt ngón tay lên màn hình và KÉO để rút chốt an toàn";
        public const string GaugeAsk = "Kim đồng hồ đang chỉ vào vùng nào?";
        public const string PartGauge = "Đồng hồ áp suất";
        public const string PartPin = "Chốt an toàn";
        public const string PartPinPull = "Chốt an toàn: kéo ra";
        public const string PartLever = "Cò bóp";
        public const string PartNozzle = "Vòi phun";
        public const string TipGaugeFirst = "Kiểm tra đồng hồ áp suất trước khi dùng bình";
        public const string TipPinAfterGauge = "Xong đồng hồ rồi mới rút chốt";
        public const string TipNozzle = "Vòi phun: khi bóp cò, hướng vòi vào GỐC lửa";
        public const string TipLeverLater = "Cò bóp: chỉ bóp được sau khi rút chốt";
        public const string PinKeepPulling = "Kéo tiếp cho chốt tuột hẳn ra";
        public const string ReadyToSpray = "Nhấc ngón tay ra, hướng vòi vào gốc lửa rồi GIỮ nút Bóp cò";
        public const string PinPulled = "Đã rút chốt. Nhắm vào gốc lửa";
        public const string AimHint = "Hướng loa phun vào gốc lửa, đứng cách 1,5–2,5 m";
        public const string TriggerLocked = "Chưa rút chốt! Cò không bóp được";
        public const string SqueezeHint = "Giữ nút cò để phun";
        public const string SweepHint = "Lia điện thoại qua lại ↔";
        public const string Extinguished = "Đã dập tắt! Tiếp tục nhìn vào chỗ cháy";
        public const string WatchFormat = "Theo dõi chỗ cháy… {0} giây";
        public const string WatchDone = "Lửa không bùng lại. Báo cho bảo vệ";
        public const string Spread = "Lửa đã lan, rời khỏi phòng!";
        public const string OutOfPowder = "Hết bột mà lửa chưa tắt. Rời khỏi phòng ngay!";
        public const string LeaveFormat = "Ra khỏi phòng! Còn {0} giây";
        public const string LeaveHint = "Giữ nút để ra ngoài và đóng cửa lại";
        public const string LeftRoom = "Đã ra ngoài và đóng cửa. Gọi 114";
        public const string WrongNumberFormat = "Sai số {0}! Số báo cháy là 114";

        // Crosshair hints.
        public const string AimGood = "Đúng gốc lửa";
        public const string AimPoint = "Hướng vào đám cháy";
        public const string AimLower = "Nhắm thấp xuống gốc lửa";
        public const string AimHigher = "Nhắm cao lên một chút";
        public const string AimCloser = "Tiến lại gần";
        public const string AimBack = "Lùi lại";

        // Buttons.
        public const string ActAlarm = "Hô hoạn";
        public const string ActPickUp = "Lấy bình (giữ 1 giây)";
        public const string ActGaugeGreen = "Kim ở vạch xanh";
        public const string ActGaugeRed = "Kim ở vạch đỏ";
        public const string ActTrigger = "Bóp cò";
        public const string ActReport = "Báo cho bảo vệ";
        public const string ActLeave = "Ra ngoài và đóng cửa (giữ 2 giây)";
        public const string ActCall = "Gọi điện";

        // Meters.
        public const string MeterPowder = "BỘT";
        public const string MeterFire = "LỬA";

        // Result.
        public const string ResultOut = "Đã dập tắt đám cháy";
        public const string ResultEscaped = "Rời phòng an toàn (tối đa 80 điểm: đám cháy này còn dập được)";
        public const string ResultRightEscape = "Rời phòng đúng lúc, đúng cách";
        public const string FailStayed = "Ở lại trong phòng quá 20 giây sau khi lửa đã lan.";
        public const string FailTime = "Hết giờ.";
        public const string PowderUsedFormat = "Đã dùng {0:0.0} / {1:0} giây bột, {2:0}% vào gốc lửa";

        public static string Step(ExtinguisherStep s)
        {
            switch (s)
            {
                case ExtinguisherStep.RaiseAlarm: return "Hô hoạn";
                case ExtinguisherStep.GetExtinguisher: return "Lấy bình chữa cháy";
                case ExtinguisherStep.CheckGauge: return "Xem đồng hồ áp suất";
                case ExtinguisherStep.PullPin: return "Rút chốt";
                case ExtinguisherStep.Aim: return "Nhắm gốc lửa";
                case ExtinguisherStep.Squeeze: return "Bóp cò";
                case ExtinguisherStep.Sweep: return "Quét qua lại";
                case ExtinguisherStep.Watch: return "Theo dõi chỗ cháy";
                case ExtinguisherStep.Report: return "Báo cho bảo vệ";
                case ExtinguisherStep.GoToDoor: return "Tới cửa chính";
                case ExtinguisherStep.LeaveRoom: return "Ra ngoài, đóng cửa";
                case ExtinguisherStep.Call: return "Gọi 114";
                default: return string.Empty;
            }
        }

        public static string Aim(AimFeedback f)
        {
            switch (f)
            {
                case AimFeedback.Good: return AimGood;
                case AimFeedback.PointAtFire: return AimPoint;
                case AimFeedback.AimLower: return AimLower;
                case AimFeedback.AimHigher: return AimHigher;
                case AimFeedback.MoveCloser: return AimCloser;
                case AimFeedback.StepBack: return AimBack;
                default: return string.Empty;
            }
        }

        /// <summary>The one-line hint for the current moment (practice mode).</summary>
        public static string Hint(ExtinguisherDrill d, ExtinguisherTuning rules)
        {
            if (d.Phase == ExtinguisherPhase.Smouldering && !d.PickedUp) return d.Alarmed ? Observe : Smoke;
            if (d.Phase == ExtinguisherPhase.MustLeave && !d.LeftRoom)
            {
                if (d.NearDoor) return LeaveHint;
                if (d.Spread)
                {
                    int left = (int)System.Math.Ceiling(System.Math.Max(0f, rules.leaveAfterSpreadSeconds - d.MustLeaveSeconds));
                    return string.Format(LeaveFormat, left);
                }
                if (d.LeaveCause == LeaveCause.NoPressure) return NoPressureLeave;
                if (d.LeaveCause == LeaveCause.TooLarge) return LargeFire;
                return OutOfPowder;
            }
            if (d.ShouldEscape && d.Alarmed) return d.NearDoor ? LeaveHint : LargeFire;
            if (d.LeftRoom) return LeftRoom;
            if (d.EmbersLeft) return EmbersHint;
            if (d.Phase == ExtinguisherPhase.Out)
            {
                if (d.WatchSeconds >= rules.watchSeconds) return WatchDone;
                int left = (int)System.Math.Ceiling(rules.watchSeconds - d.WatchSeconds);
                return string.Format(WatchFormat, left);
            }
            switch (d.NextStep)
            {
                case ExtinguisherStep.RaiseAlarm: return Flames;
                case ExtinguisherStep.GetExtinguisher: return d.NearExtinguisher ? PickUpHint : Alarmed;
                case ExtinguisherStep.CheckGauge: return GaugeQuestion;
                case ExtinguisherStep.PullPin: return PullPinHint;
                case ExtinguisherStep.Aim: return AimHint;
                case ExtinguisherStep.Squeeze: return SqueezeHint;
                case ExtinguisherStep.Sweep: return d.ShouldSweep ? SweepHint : AimGood;
                default: return string.Empty;
            }
        }

        /// <summary>Test mode: says what is happening and how the controls work, never what to do.</summary>
        public static string TestHint(ExtinguisherDrill d)
        {
            if (d.LeftRoom) return TestLeft;
            if (d.Phase == ExtinguisherPhase.Out) return TestOut;
            if (d.CanCheckGauge || d.CanPullPin) return TestHolding;
            return d.FlamesShown ? TestFire : TestSmoke;
        }

        public static string Situation(FireSituation s)
        {
            switch (s)
            {
                case FireSituation.LowPressure: return SituationLow;
                case FireSituation.LargeFire: return SituationLarge;
                case FireSituation.Reignition: return SituationReignite;
                default: return SituationSmall;
            }
        }

        public static string Good(ExtinguisherGood g)
        {
            switch (g)
            {
                case ExtinguisherGood.RaisedAlarm: return "Hô hoạn trước khi cầm bình";
                case ExtinguisherGood.CheckedGauge: return "Xem đồng hồ áp suất trước khi dùng";
                case ExtinguisherGood.PulledPin: return "Rút chốt an toàn";
                case ExtinguisherGood.AimedAtBase: return "Phun vào gốc lửa";
                case ExtinguisherGood.Swept: return "Quét qua lại khi phun";
                case ExtinguisherGood.Extinguished: return "Dập tắt đám cháy";
                case ExtinguisherGood.Watched: return "Theo dõi 5 giây sau khi lửa tắt";
                case ExtinguisherGood.LeftAndClosedDoor: return "Rời phòng và đóng cửa sau lưng";
                case ExtinguisherGood.Called114: return "Gọi 114";
                case ExtinguisherGood.HandledReignition: return "Dập được lửa khi bùng cháy lại";
                case ExtinguisherGood.RightDecision: return "Quyết định đúng: rời phòng khi không dập được";
                default: return string.Empty;
            }
        }

        public static string Bad(ExtinguisherMistake m)
        {
            switch (m)
            {
                case ExtinguisherMistake.NoAlarm: return "Không hô hoạn trước khi cầm bình (−10): mọi người cần biết để thoát và hỗ trợ";
                case ExtinguisherMistake.TriggerWithPin: return "Bóp cò khi chưa rút chốt (−10): rút chốt luôn là bước đầu tiên";
                case ExtinguisherMistake.WrongSide: return "Cửa không ở sau lưng khi phun (−10): luôn giữ lối thoát phía sau";
                case ExtinguisherMistake.WastedPowder: return "Phun nhiều lên ngọn lửa (−10): bột chỉ có tác dụng ở gốc lửa";
                case ExtinguisherMistake.TooClose: return "Đứng quá gần lửa (−10): bắt đầu cách 1,5–2 m";
                case ExtinguisherMistake.NotWatched: return "Không theo dõi sau khi dập (−10): lửa có thể bùng lại";
                case ExtinguisherMistake.FoughtLargeFire: return "Lấy bình để dập đám cháy đã lớn (−10): lửa lớn thì rời phòng ngay";
                case ExtinguisherMistake.SlowToReact: return "Phản ứng chậm khi lửa bùng lại (−10): luôn giữ bình sẵn sàng khi theo dõi";
                case ExtinguisherMistake.SlowToLeave: return "Rời phòng quá muộn (−10): lửa lớn lan rất nhanh, đừng chờ";
                case ExtinguisherMistake.WrongNumber: return "Gọi sai số (−10): 114 là số Cảnh sát PCCC và CNCH";
                default: return string.Empty;
            }
        }

        public static string FailReason(ExtinguisherFail f)
        {
            switch (f)
            {
                case ExtinguisherFail.StayedAfterSpread: return FailStayed;
                case ExtinguisherFail.TimeUp: return FailTime;
                case ExtinguisherFail.LeftEmbers: return FailEmbers;
                default: return string.Empty;
            }
        }

        public static string PowderUsed(ExtinguisherDrill d, ExtinguisherTuning rules)
        {
            float share = d.SprayedSeconds > 0f ? 100f * d.BaseSeconds / d.SprayedSeconds : 0f;
            return string.Format(PowderUsedFormat, d.SprayedSeconds, rules.powderSeconds, share);
        }
    }
}
