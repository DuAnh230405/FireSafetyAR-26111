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
        public const string EmbersHint = "Còn khói đen: tàn vẫn đỏ! Bóp cò phun thêm vào gốc";
        public const string EmbersNoPowder = "Còn khói đen mà đã hết bột: lửa có thể bùng lại, sẵn sàng rời phòng";
        public const string EmbersOut = "Tàn đã tắt, khói chuyển trắng. Tiếp tục theo dõi";
        public const string Reignited = "Lửa bùng lại! Phun ngay vào gốc lửa";
        public const string SlowReaction = "Phun lại ngay, đừng để lửa lớn lên";
        public const string FailBurned = "Đứng sát lửa quá lâu: ngoài đời bạn đã bị bỏng.";
        public const string BurnFormat = "Quá gần lửa! Lùi lại ngay, còn {0} giây";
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
        public const string GuideBell = "Chuông báo cháy";
        public const string HudBell = "Bấm\nchuông\nbáo cháy";
        public const string ShoutTitle = "BẠN HÔ TO";
        public const string Shout = "Cháy! Cháy! Mọi người ra ngoài!";
        public const string BellHere = "Không dập được: bấm CHUÔNG BÁO CHÁY rồi rời phòng";
        public const string BellRung = "Chuông đã reo. Ra cửa ngay";
        public const string GuideFire = "Đám cháy";
        public const string ActPullPin = "Rút chốt";
        public const string HudTitle = "Đám cháy nhỏ trong lớp";
        public const string HudPickUp = "Lấy bình\n(giữ 1 giây)";
        public const string HudLeave = "Ra ngoài,\nđóng cửa\n(giữ 2 giây)";
        public const string HudReport = "Báo cho\nbảo vệ";

        // Banner messages.
        public const string LookAround = "Có mùi khét! Quay điện thoại theo mũi tên để tìm";
        public const string LookSmoke = "Có khói! Quay điện thoại theo mũi tên để tìm";
        public const string LookFlames = "Có cháy! Quay điện thoại theo mũi tên để thấy đám cháy";
        public const string StepSearch = "Tìm đám cháy";
        public const string SearchSmell = "Mùi khét từ phía này";
        public const string SearchSmoke = "Khói từ phía này";
        public const string SearchUp = "Ngẩng máy lên";
        public const string SearchDown = "Hạ máy xuống";
        // Signs of fire (pop-up): what the nose, the skin and the eyes would tell.
        public const string SignTitle = "DẤU HIỆU";
        public const string SignSmell = "Có mùi khét, như nhựa cháy";
        public const string SignSmoke = "Khói bốc lên từ thùng rác";
        public const string SignHeat = "Hơi nóng phả vào mặt, khói cay mắt";
        public const string SignEmbers = "Vẫn còn mùi khét và khói đen";
        public const string SignClearing = "Mùi khét nhạt dần, chỉ còn khói trắng";
        public const string SignBehindDoor = "Lửa vẫn cháy, khói lọt qua khe cửa";
        public const string Smoke = "Thùng rác đang bốc khói! Hô hoán để mọi người biết";
        public const string Flames = "Cháy! Hô hoán để mọi người biết";
        public const string Alarmed = "Lửa còn nhỏ, lối ra thông thoáng. Lấy bình chữa cháy gần cửa";
        public const string Observe = "Đã hô hoán. Quan sát: lửa còn nhỏ hay đã lớn?";
        public const string LargeFire = "Lửa đã quá lớn! Không dập, bấm chuông rồi rời phòng";
        public const string TooLargeTaken = "Lửa quá lớn cho một bình! Bỏ bình, bấm chuông rồi ra ngoài";
        public const string NoPressure = "Đúng: vạch đỏ là hết áp suất. Bỏ bình, bấm chuông rồi ra ngoài";
        public const string TooClose = "Quá gần lửa! Lùi lại, đứng cách 1,5–2 m";
        public const string WrongSide = "Cửa phải ở SAU LƯNG bạn. Vòng lại để giữ lối thoát";
        public const string TestSmoke = "Có gì đó đang bốc khói…";
        public const string TestFire = "Có cháy! Xử lý theo những gì bạn đã học";
        public const string TestHolding = "Bạn đang cầm bình. Chạm và kéo trực tiếp trên bình";
        public const string TestOut = "Lửa đã tắt. Bạn làm gì tiếp theo?";
        public const string TestLeft = "Bạn đã ra ngoài, trong phòng vẫn cháy. Làm gì tiếp theo?";
        public const string FaceExtinguisher = "Hướng camera vào bình chữa cháy để lấy";
        public const string PickUpHint = "Chạm giữ vào bình (hoặc nút Lấy bình) 1 giây";
        public const string GaugeQuestion = "Chạm vào ĐỒNG HỒ trên bình để kiểm tra áp suất (vuốt để xoay bình)";
        public const string GaugeOk = "Đúng: kim ở vạch xanh, bình đủ áp suất";
        public const string GaugeWrong = "Nhìn lại kim đồng hồ: vùng xanh là đủ áp suất, vùng đỏ là không dùng được";
        public const string PullPinHint = "Đặt ngón tay vào KHUYÊN CHỐT, kéo theo hướng mũi tên";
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
        public const string PinTurnHint = "Vuốt để XOAY BÌNH tới khi thấy chốt từ bên cạnh";
        public const string PartPinTurn = "Chốt an toàn: xoay bình";
        public const string PinWrongWay = "Sai hướng, chốt không ra. Kéo theo hướng mũi tên";
        public const string PinWrongWayTest = "Chốt không ra theo hướng này";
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
        public const string OutOfPowder = "Hết bột mà lửa chưa tắt. Bấm chuông rồi rời phòng!";
        public const string LeaveFormat = "Ra khỏi phòng! Còn {0} giây";
        public const string LeaveHint = "Giữ nút để ra ngoài và đóng cửa lại";
        public const string LeftRoom = "Đã đóng cửa, lửa vẫn cháy bên trong. Gọi 114, không quay lại";
        public const string WrongNumberFormat = "Sai số {0}! Số báo cháy là 114";

        // Crosshair hints.
        public const string AimGood = "Đúng gốc lửa";
        public const string AimPoint = "Hướng vào đám cháy";
        public const string AimLower = "Nhắm thấp xuống gốc lửa";
        public const string AimHigher = "Nhắm cao lên một chút";
        public const string AimCloser = "Tiến lại gần";
        public const string AimBack = "Lùi lại";

        // Buttons.
        public const string ActAlarm = "Hô hoán";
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
                case ExtinguisherStep.RaiseAlarm: return "Hô hoán";
                case ExtinguisherStep.GetExtinguisher: return "Lấy bình chữa cháy";
                case ExtinguisherStep.CheckGauge: return "Xem đồng hồ áp suất";
                case ExtinguisherStep.PullPin: return "Rút chốt";
                case ExtinguisherStep.Aim: return "Nhắm gốc lửa";
                case ExtinguisherStep.Squeeze: return "Bóp cò";
                case ExtinguisherStep.Sweep: return "Quét qua lại";
                case ExtinguisherStep.Watch: return "Theo dõi chỗ cháy";
                case ExtinguisherStep.Report: return "Báo cho bảo vệ";
                case ExtinguisherStep.CoolEmbers: return "Phun thêm vào tàn";
                case ExtinguisherStep.RingBell: return "Bấm chuông báo cháy";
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

        /// <summary>Both modes: what the nose would tell, and that the arrow stands in for it.</summary>
        static string Look(ExtinguisherDrill d)
        {
            return d.FlamesShown ? LookFlames : d.SmellOnly ? LookAround : LookSmoke;
        }

        /// <summary>The one-line hint for the current moment (practice mode).</summary>
        public static string Hint(ExtinguisherDrill d, ExtinguisherTuning rules)
        {
            if (d.Searching) return Look(d);
            if (d.Phase == ExtinguisherPhase.Smouldering && !d.PickedUp) return d.Alarmed ? Observe : Smoke;
            if (d.NeedsBell && (d.Alarmed || d.Phase == ExtinguisherPhase.MustLeave)) return d.Situation == FireSituation.LargeFire ? LargeFire : BellHere;
            if (d.Phase == ExtinguisherPhase.MustLeave && !d.LeftRoom)
            {
                if (d.NearDoor) return LeaveHint;
                if (d.Spread)
                {
                    int left = (int)System.Math.Ceiling(System.Math.Max(0f, rules.leaveAfterSpreadSeconds - d.MustLeaveSeconds));
                    return string.Format(LeaveFormat, left);
                }
                return BellRung;
            }
            if (d.ShouldEscape && d.Alarmed) return d.NearDoor ? LeaveHint : BellRung;
            if (d.LeftRoom) return LeftRoom;
            if (d.EmbersLeft) return d.PowderLeft > 0f ? EmbersHint : EmbersNoPowder;
            if (d.Phase == ExtinguisherPhase.Out)
            {
                if (d.WatchSeconds >= rules.watchSeconds) return WatchDone;
                int left = (int)System.Math.Ceiling(rules.watchSeconds - d.WatchSeconds);
                return string.Format(WatchFormat, left);
            }
            switch (d.NextStep)
            {
                case ExtinguisherStep.RaiseAlarm: return Flames;
                case ExtinguisherStep.GetExtinguisher: return !d.NearExtinguisher ? Alarmed : d.FacingExtinguisher ? PickUpHint : FaceExtinguisher;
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
            if (d.Searching) return Look(d);
            if (d.LeftRoom) return TestLeft;
            if (d.Phase == ExtinguisherPhase.MustLeave) return d.NeedsBell ? BellHere : d.NearDoor ? LeaveHint : d.BellRung ? BellRung : Spread;
            if (d.Phase == ExtinguisherPhase.Out) return TestOut;
            if (d.CanCheckGauge || d.CanPullPin) return TestHolding;
            return d.FlamesShown ? TestFire : TestSmoke;
        }

        public static string Sign(FireSign s)
        {
            switch (s)
            {
                case FireSign.Smell: return SignSmell;
                case FireSign.Smoke: return SignSmoke;
                case FireSign.Heat: return SignHeat;
                case FireSign.Embers: return SignEmbers;
                case FireSign.Clearing: return SignClearing;
                case FireSign.BehindDoor: return SignBehindDoor;
                default: return string.Empty;
            }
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
                case ExtinguisherGood.RaisedAlarm: return "Hô hoán trước khi cầm bình";
                case ExtinguisherGood.CheckedGauge: return "Xem đồng hồ áp suất trước khi dùng";
                case ExtinguisherGood.PulledPin: return "Rút chốt an toàn";
                case ExtinguisherGood.AimedAtBase: return "Phun vào gốc lửa";
                case ExtinguisherGood.Swept: return "Quét qua lại khi phun";
                case ExtinguisherGood.Extinguished: return "Dập tắt đám cháy";
                case ExtinguisherGood.Watched: return "Theo dõi 5 giây sau khi lửa tắt";
                case ExtinguisherGood.LeftAndClosedDoor: return "Rời phòng và đóng cửa sau lưng";
                case ExtinguisherGood.Called114: return "Gọi 114";
                case ExtinguisherGood.CooledEmbers: return "Thấy khói đen, phun thêm cho tàn tắt hẳn";
                case ExtinguisherGood.RangBell: return "Bấm chuông báo cháy";
                case ExtinguisherGood.HandledReignition: return "Dập được lửa khi bùng cháy lại";
                case ExtinguisherGood.RightDecision: return "Quyết định đúng: rời phòng khi không dập được";
                default: return string.Empty;
            }
        }

        public static string NotDone(ExtinguisherGood g)
        {
            return "Chưa làm: " + Good(g);
        }

        public static string Bad(ExtinguisherMistake m)
        {
            switch (m)
            {
                case ExtinguisherMistake.NoAlarm: return "Không hô hoán trước khi cầm bình (−10): mọi người cần biết để thoát và hỗ trợ";
                case ExtinguisherMistake.TriggerWithPin: return "Bóp cò khi chưa rút chốt (−10): rút chốt luôn là bước đầu tiên";
                case ExtinguisherMistake.WrongSide: return "Cửa không ở sau lưng khi phun (−10): luôn giữ lối thoát phía sau";
                case ExtinguisherMistake.WastedPowder: return "Phun nhiều lên ngọn lửa (−10): bột chỉ có tác dụng ở gốc lửa";
                case ExtinguisherMistake.TooClose: return "Đứng quá gần lửa (−10): bắt đầu cách 1,5–2 m";
                case ExtinguisherMistake.NotWatched: return "Không theo dõi sau khi dập (−10): lửa có thể bùng lại";
                case ExtinguisherMistake.FoughtLargeFire: return "Lấy bình để dập đám cháy đã lớn (−10): lửa lớn thì rời phòng ngay";
                case ExtinguisherMistake.NoBell: return "Rời phòng mà không bấm chuông báo cháy (−10): cả tòa nhà cần được báo";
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
                case ExtinguisherFail.Burned: return FailBurned;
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
