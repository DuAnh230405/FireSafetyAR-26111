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
