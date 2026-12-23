namespace FireSafety
{
    /// <summary>All Vietnamese UI strings in one place.</summary>
    public static class VN
    {
        public const string AppTitle = "DIỄN TẬP\nPHÒNG CHÁY CHỮA CHÁY";
        public const string AppSubtitle = "Thực tế tăng cường (AR)";
        public const string StartButton = "BẮT ĐẦU";
        public const string AreaNote = "Chuẩn bị một khoảng trống khoảng 4 × 6 m, không có vật cản.";
        public const string SafetyNote = "Đây chỉ là mô phỏng huấn luyện. Hãy chơi ở nơi an toàn, có người giám sát. Không dùng khi có cháy thật — khi có cháy thật, gọi 114.";

        public const string ScenarioMenuTitle = "CHỌN KỊCH BẢN";
        public const string MainScenario = "KỊCH BẢN CHÍNH";
        public const string InProgress = "ĐANG HOÀN THIỆN";
        public const string InProgressNote = "Bản chơi thử, chưa đầy đủ như Kịch bản 1.";
        public const string ComingSoon = "SẮP RA MẮT";
        public const string BackButton = "Quay lại";

        public const string ScanTitle = "Quét mặt sàn";
        public const string ScanBody = "Đưa điện thoại chậm rãi, hướng camera xuống sàn nhà để nhận diện mặt sàn.";
        public const string ScanReady = "Đã nhận được mặt sàn!\nChạm vào màn hình để hiệu chỉnh phòng.";

        public const string CalibStartTitle = "Bước 1/2 – Điểm xuất phát (S)";
        public const string CalibStartBody = "Đứng tại chỗ bạn sẽ bắt đầu, cầm điện thoại ngang tầm mắt và chạm vào sàn ngay trước chân.";
        public const string CalibEndTitle = "Bước 2/2 – Cửa thoát B (E)";
        public const string CalibEndBody = "Đi thẳng tới đầu kia của khoảng trống (vị trí cửa B), cầm máy ngang tầm mắt và chạm vào sàn.";
        public const string CalibNoFloor = "Không thấy mặt sàn ở đó. Hãy chạm vào vùng sàn đã quét.";
        public const string CalibLengthFormat = "Khoảng cách S – E là {0:0.0} m. Cần từ {1:0} đến {2:0} m, hãy chạm lại.";

        public const string CountdownPrefix = "Chuẩn bị\n";

        public const string QuitButton = "Thoát";
        public const string AirLabel = "KHÍ THỞ";
        public const string PerformanceMode = "Chế độ tiết kiệm";

        public const string HintStart = "Chuông báo cháy! Hãy thoát qua CỬA B.";
        public const string HintStayLow = "Có khói! Cúi thấp người xuống dưới lớp khói.";
        public const string HintNearFire = "Nguy hiểm! Tránh xa đám cháy.";
        public const string HintBagDwell = "Đừng mất thời gian vì đồ đạc – thoát ngay!";
        public const string HintBagPicked = "Sai: không mang theo ba lô, hãy bỏ lại đồ đạc.";
        public const string HintExtinguisher = "Sai: đám cháy đã lan rộng và nhiều khói – không tự dập, hãy thoát ngay.";
        public const string HintDoorA = "Sai: cửa A đang cháy! Hãy dùng CỬA B.";
        public const string HintGoAssembly = "Tốt! Hãy đi tới ĐIỂM TẬP KẾT.";
        public const string HintReturned = "Sai: không quay lại phòng đang cháy!";
        public const string HintHoldAssembly = "Đứng yên tại điểm tập kết…";
        public const string HintSkippedDoorB = "Bạn chưa đi qua cửa B.";

        public const string FailBurned = "Bị bỏng do đi vào đám cháy";
        public const string FailSmoke = "Ngạt khói do không cúi thấp";
        public const string FailTimeout = "Hết thời gian (180 giây)";
        public const string FailLowScore = "Điểm dưới 70";
        public const string FailMissedDoorB = "Không thoát qua cửa B";
        public const string FailNoAssembly = "Chưa tới điểm tập kết";

        public const string PassTitle = "ĐẠT";
        public const string FailTitle = "CHƯA ĐẠT";
        public const string ScoreLabel = "Điểm";
        public const string TimeLabel = "Thời gian";
        public const string HazardLabel = "Chạm vùng nguy hiểm";
        public const string WrongLabel = "Quyết định sai";
        public const string MinAirLabel = "Khí thở thấp nhất";
        public const string FpsLabel = "FPS trung bình / thấp nhất";
        public const string QuizButton = "CÂU HỎI ÔN TẬP";
        public const string RetryButton = "CHƠI LẠI";
        public const string HomeButton = "MÀN HÌNH CHÍNH";

        public const string ActStayLowOk = "Cúi thấp dưới lớp khói";
        public const string ActStayLowBad = "Hít phải khói vì đứng thẳng";
        public const string ActFireOk = "Tránh xa đám cháy ở cửa A";
        public const string ActFireBad = "Đi vào vùng lửa";
        public const string ActBagOk = "Bỏ lại ba lô, không mất thời gian";
        public const string ActBagDwell = "Dừng lại bên đồ đạc cá nhân";
        public const string ActBagPicked = "Quay lại lấy ba lô";
        public const string ActExtOk = "Không tự dập đám cháy đã lan rộng";
        public const string ActExtBad = "Cố lấy bình chữa cháy thay vì thoát";
        public const string ActDoorAOk = "Không chọn cửa A đang cháy";
        public const string ActDoorABad = "Đi về phía cửa A đang cháy";
        public const string ActDoorBOk = "Thoát qua cửa B – lối thoát an toàn";
        public const string ActDoorBBad = "Không đi qua cửa B";
        public const string ActReturnOk = "Không quay lại phòng sau khi thoát";
        public const string ActReturnBad = "Quay lại phòng đang cháy";
        public const string ActAssemblyOk = "Tập trung tại điểm tập kết";
        public const string ActAssemblyBad = "Không tới điểm tập kết";

        public const string QuizTitleFormat = "Câu {0}/{1}";
        public const string QuizCorrect = "CHÍNH XÁC!";
        public const string QuizWrong = "CHƯA ĐÚNG";
        public const string QuizAnswerPrefix = "Đáp án: ";
        public const string NextButton = "CÂU TIẾP";
        public const string FinishQuizButton = "XEM KẾT QUẢ";
        public const string QuizSummaryTitle = "HOÀN THÀNH ÔN TẬP";
        public const string QuizSummaryFormat = "Bạn trả lời đúng {0}/{1} câu";

        public const string AssemblySign = "ĐIỂM TẬP KẾT";
        public const string DoorALabel = "CỬA A";
        public const string DoorBLabel = "CỬA B";
    }
}
