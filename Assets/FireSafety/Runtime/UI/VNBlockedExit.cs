namespace FireSafety
{
    /// <summary>Vietnamese strings of the "only exit blocked" scenario.</summary>
    public static class VNBlockedExit
    {
        public const string Title = "Kịch bản 3: Lối thoát duy nhất bị chặn";
        public const string SandboxTag = "Bản thử trong Editor (phòng thi ảo)";

        // Banner messages.
        public const string Alarm = "BÁO ĐỘNG CHÁY! Đi theo đường dẫn tới cửa chính";
        public const string GoToDoor = "Tới cửa chính";
        public const string Revealed = "Khói tràn vào từ hành lang! Kiểm tra cửa trước khi mở";
        public const string DoorHot = "Cửa nóng: lửa ở ngoài hành lang. KHÔNG MỞ! Chèn khe cửa";
        public const string SealNow = "Giữ nút để chèn khe cửa";
        public const string BackToDoor = "Quay lại cửa chính để chèn khe";
        public const string DoorSealed = "Đã chèn khe cửa. Đóng các cửa sổ phía hành lang";
        public const string WindowClosedFormat = "Đã đóng. Còn {0} cửa sổ hành lang đang mở";
        public const string CloseWindowsFormat = "Đóng cửa sổ phía hành lang (còn {0} cái)";
        public const string AllWindowsClosed = "Đã đóng hết cửa sổ hành lang. Ra cửa sổ phía bãi đỗ xe";
        public const string GoToOutsideWindow = "Tới cửa sổ phía bãi đỗ xe: ra hiệu và gọi 114";
        public const string Signaled = "Người ở bãi đỗ xe đã thấy tín hiệu. Gọi 114 nếu chưa gọi";
        public const string Called = "Đã gọi 114: báo tầng 4, phòng…, cửa sổ phía bãi đỗ xe";
        public const string WrongNumberFormat = "Sai số {0}! Số báo cháy là 114";
        public const string WaitFormat = "Chờ xe thang ở cửa sổ… {0} giây";
        public const string BackToWindow = "Quay lại cửa sổ phía bãi đỗ xe chờ cứu hộ";
        public const string Rescued = "Xe thang từ bãi đỗ xe đã tiếp cận cửa sổ";
        public const string Crouch = "CÚI XUỐNG! Khói độc ở trên cao";

        // Action buttons.
        public const string ActTest = "Thử cửa bằng mu bàn tay (giữ 2 giây)";
        public const string ActOpen = "Mở cửa chính";
        public const string ActSeal = "Chèn khe cửa (giữ 3 giây)";
        public const string ActCloseWindow = "Đóng cửa sổ hành lang (giữ 1,5 giây)";
        public const string ActSignal = "Bật đèn pin ra hiệu (giữ 3 giây)";
        public const string ActClimb = "Trèo ra ngoài cửa sổ";
        public const string ActCall = "Gọi điện";
        public const string DialHint = "Gõ số rồi Enter để gọi, Esc để đóng";

        // Result.
        public const string Pass = "ĐẠT";
        public const string FailTitle = "KHÔNG ĐẠT";
        public const string ScoreFormat = "Điểm: {0} / 100   Sao: {1}   Thời gian: {2}";
        public const string FailOpenedDoor = "Mở cửa nóng: lửa và khói từ hành lang tràn vào lớp.";
        public const string FailClimbed = "Trèo ra cửa sổ tầng 4: nguy hiểm hơn ở lại chờ xe thang.";
        public const string FailSmoke = "Ngạt khói: đứng thẳng trên lớp khói quá lâu.";
        public const string FailTime = "Hết giờ.";
        public const string LowScore = "Được cứu nhưng điểm dưới 70.";

        public const string GoodTested = "Thử cửa trước khi mở";
        public const string GoodSealed = "Chèn khe cửa chặn khói";
        public const string GoodWindows = "Đóng hết cửa sổ phía hành lang";
        public const string GoodSignaled = "Ra hiệu bằng đèn pin xuống bãi đỗ xe";
        public const string GoodCalled = "Gọi 114 và báo vị trí";
        public const string GoodWaited = "Ở lại cửa sổ chờ cứu hộ";

        public const string BadWrongNumber = "Gọi sai số (−10): 114 là số Cảnh sát PCCC và CNCH";
        public const string BadNotSealed = "Không chèn khe cửa (−10): chặn khe giúp khói vào chậm hơn";
        public const string BadWindowOpen = "Còn cửa sổ hành lang mở (−10): khói lọt vào qua cửa sổ";

        public const string Controls = "WASD: đi   Chuột phải + kéo: nhìn   C: cúi/đứng   Q/E: hạ/nâng máy   F (giữ): hành động   O: mở cửa   X: trèo ra   T: gọi điện   G: dẫn đường   R: chơi lại";
        public const string Restart = "Bấm R để chơi lại";

        // Marking the openings in the real room (AR).
        public const string MarkDoorTitle = "Bước 1/2 – Cửa chính";
        public const string MarkDoorBody = "Đứng trong lớp, hướng camera vào cửa chính và chạm vào SÀN ngay ngưỡng cửa.";
        public const string MarkWindowsTitle = "Bước 2/2 – Các cửa sổ";
        public const string MarkWindowsBody = "Chạm vào MÉP DƯỚI từng cửa sổ, cả dãy phía hành lang và dãy phía bãi đỗ xe. Bấm XONG khi đã đánh dấu đủ.";
        public const string MarkCountFormat = "Đã đánh dấu: 1 cửa chính · {0} cửa sổ hành lang · {1} cửa sổ phía ngoài";
        public const string MarkNoHit = "Chưa bắt được tường hay sàn ở đó. Lia máy chậm quanh khung cửa rồi chạm lại.";
        public const string MarkDoorTooHighFormat = "Điểm chạm cao {0:0.00} m so với sàn, giống cửa sổ. Hãy chạm vào sàn ngay ngưỡng cửa chính.";
        public const string MarkLooksLikeDoorFormat = "Mép dưới chỉ {0:0.00} m, giống cửa ra vào. Hãy chạm vào mép dưới một cửa sổ.";
        public const string MarkUnknownFormat = "Mép dưới {0:0.00} m: chưa rõ là cửa hay cửa sổ. Hãy chạm đúng mép dưới khung cửa sổ.";
        public const string MarkTooClose = "Chỗ này đã được đánh dấu rồi.";
        public const string MarkAddedFormat = "Đã thêm: {0}";
        public const string MarkNeedOutside = "Cần ít nhất 1 cửa sổ phía bãi đỗ xe để ra hiệu.";
        public const string OpeningDoor = "Cửa chính";
        public const string OpeningCorridor = "Cửa sổ phía hành lang";
        public const string OpeningOutside = "Cửa sổ phía bãi đỗ xe";
        public const string BottomFormat = " (mép dưới {0:0.00} m)";
        public const string MarkDoneButton = "XONG – BẮT ĐẦU";
        public const string MarkUndoButton = "Xóa điểm vừa chạm";
        public const string MarkerDoor = "CỬA CHÍNH";
        public const string MarkerCorridor = "HÀNH LANG";
        public const string MarkerOutside = "BÃI ĐỖ XE";

        // Phone keypad.
        public const string KeypadCall = "GỌI";
        public const string KeypadDelete = "Xóa";
        public const string KeypadClose = "Đóng";
        public const string KeypadEmpty = "Nhập số…";

        /// <summary>The standing hint shown when no timed message is up.</summary>
        public static string StandingHint(BlockedExitDrill d, BlockedExitTuning rules)
        {
            if (d.Signaled && d.Called)
            {
                if (!d.NearOutsideWindow) return BackToWindow;
                int left = (int)System.Math.Ceiling(System.Math.Max(0f, rules.rescueWaitSeconds - d.RescueSeconds));
                return string.Format(WaitFormat, left);
            }
            if (!d.Revealed) return GoToDoor;
            if (!d.DoorSealed) return d.NearDoor ? SealNow : BackToDoor;
            if (d.OpenCorridorWindows > 0) return string.Format(CloseWindowsFormat, d.OpenCorridorWindows);
            return GoToOutsideWindow;
        }

        public static string Good(BlockedExitGood g)
        {
            switch (g)
            {
                case BlockedExitGood.TestedDoor: return GoodTested;
                case BlockedExitGood.SealedDoor: return GoodSealed;
                case BlockedExitGood.ClosedWindows: return GoodWindows;
                case BlockedExitGood.Signaled: return GoodSignaled;
                case BlockedExitGood.Called114: return GoodCalled;
                default: return GoodWaited;
            }
        }

        public static string Bad(BlockedExitMistake m)
        {
            switch (m)
            {
                case BlockedExitMistake.WrongNumber: return BadWrongNumber;
                case BlockedExitMistake.DoorNotSealed: return BadNotSealed;
                default: return BadWindowOpen;
            }
        }

        public static string FailReason(BlockedExitFail f)
        {
            switch (f)
            {
                case BlockedExitFail.OpenedHotDoor: return FailOpenedDoor;
                case BlockedExitFail.ClimbedOut: return FailClimbed;
                case BlockedExitFail.SmokeInhalation: return FailSmoke;
                case BlockedExitFail.TimeUp: return FailTime;
                default: return LowScore;
            }
        }
    }
}
