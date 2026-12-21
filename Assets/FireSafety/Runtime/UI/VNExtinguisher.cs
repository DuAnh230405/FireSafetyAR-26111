namespace FireSafety
{
    /// <summary>Vietnamese strings of the "small fire in the classroom" (extinguisher) scenario.</summary>
    public static class VNExtinguisher
    {
        public const string Title = "Kịch bản 4: Đám cháy nhỏ trong lớp";
        public const string Intro = "Thùng rác cạnh bục giảng bốc khói rồi bén lửa. Lửa còn nhỏ, cửa chính sau lưng bạn vẫn thông thoáng. Gần cửa có bình bột ABC 4 kg.";

        // Marking (instructor).
        public const string MarkDoor = "Chạm vào ngưỡng cửa chính";
        public const string MarkFire = "Chạm lên sàn chỗ đặt thùng rác bén lửa (cách cửa ít nhất 3 m)";
        public const string MarkFireTooNear = "Chỗ này quá gần cửa. Chọn chỗ cách cửa ít nhất 3 m";
        public const string MarkExtinguisher = "Chạm vào tường chỗ treo bình chữa cháy, hoặc bấm Bỏ qua để đặt cạnh cửa";
        public const string MarkDoorTitle = "Bước 1/3 – Cửa chính";
        public const string MarkDoorBody = "Đứng trong lớp, hướng camera vào cửa chính và chạm vào SÀN ngay ngưỡng cửa. Đây là lối thoát khi không dập được lửa.";
        public const string MarkFireTitle = "Bước 2/3 – Chỗ cháy";
        public const string MarkFireBody = "Chạm lên SÀN chỗ đặt thùng rác bén lửa, ví dụ cạnh bục giảng, cách cửa chính ít nhất 3 m. Dẹp lối đi quanh chỗ đó.";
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
        public const string Alarmed = "Đã hô hoạn. Lấy bình chữa cháy cạnh cửa";
        public const string PickUpHint = "Chạm và giữ vào bình chữa cháy 1 giây";
        public const string GaugeQuestion = "Chạm vào ĐỒNG HỒ trên bình để kiểm tra áp suất (vuốt để xoay bình)";
        public const string GaugeOk = "Đúng: kim ở vạch xanh, bình đủ áp suất";
        public const string GaugeWrong = "Nhìn lại: kim nằm trong vùng xanh, giữa hai vùng đỏ. Vạch đỏ mới là hết áp suất";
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
        public const string ResultEscaped = "Rời phòng an toàn (tối đa 80 điểm vì lửa chưa được dập)";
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
            if (d.Phase == ExtinguisherPhase.Smouldering) return d.Alarmed ? Alarmed : Smoke;
            if (d.Phase == ExtinguisherPhase.MustLeave && !d.LeftRoom)
            {
                if (d.NearDoor) return LeaveHint;
                if (d.Spread)
                {
                    int left = (int)System.Math.Ceiling(System.Math.Max(0f, rules.leaveAfterSpreadSeconds - d.MustLeaveSeconds));
                    return string.Format(LeaveFormat, left);
                }
                return OutOfPowder;
            }
            if (d.LeftRoom) return LeftRoom;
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
