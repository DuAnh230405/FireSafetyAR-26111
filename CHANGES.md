# Nhật ký thay đổi dự án (`CHANGES.md`)

> File này ghi nhận **toàn bộ mọi thay đổi** được thực hiện trên nhánh & máy phát triển Android/UI (Đoàn Văn Phú). Mọi chỉnh sửa tiếp theo đều sẽ được cập nhật vào đây.

---

## [22/12/2026 - Đợt 2] Chuẩn hoá lại bố cục `README.md`
- Tổ chức lại toàn bộ `README.md` theo chuẩn tài liệu kỹ thuật: bảng thông số công nghệ, bảng tổng hợp 4 kịch bản, **cây thư mục trực quan (`├──` / `└──`)** giải thích rõ vai trò của 3 assembly (`FireSafety`, `FireSafety.Editor`, `FireSafety.Tests`) cùng các thư mục liên quan, hướng dẫn chạy thử/kiểm thử EditMode, quy trình build Android & iOS, và bảng bản quyền tài nguyên.

---

## [22/12/2026] Nâng cấp toàn bộ giao diện & trải nghiệm người dùng (UI/UX Overhaul)

Mục tiêu: Đồng bộ thẩm mỹ toàn bộ màn hình theo hệ thống bo góc/bảng màu `HudSprites` + `HudPalette`, ưu tiên **dễ đọc ngoài sáng, dễ thao tác bằng 1 tay trên điện thoại AR và không bao giờ bị tràn/cắt chữ tiếng Việt**.

### 1. `Assets/FireSafety/Runtime/UI/DrillScreens.cs`
- **Hệ thống khối cơ sở (`NewCard`, `Button`, `AbsoluteButton`, `FitText`, `AddTextShadow`):**
  - Chuyển toàn bộ khung thẻ và nút bấm từ hình chữ nhật vuông góc sang bo góc 9-slice (`HudSprites.Rounded`).
  - Bổ sung `AddTextShadow` giúp chữ trắng nổi rõ trên cả nền sáng lẫn nền tối; thêm `FitText` tự co cỡ chữ khi câu tiếng Việt dài.
- **Màn Trang chủ (`ShowHome`) & Chọn kịch bản (`ShowScenarioMenu`):**
  - Đóng khung tiêu đề, phụ đề màu hổ phách và ghi chú diện tích vào thẻ trung tâm; tách thẻ cảnh báo an toàn bán trong suốt ở đáy màn hình.
  - Gom từng kịch bản (nút chọn + mô tả) vào riêng một thẻ bo góc; phân biệt rõ kịch bản đang mở (`HudPalette.Safe`) và kịch bản *Sắp ra mắt* (`HudPalette.Neutral` làm mờ).
- **Màn Quét sàn & Đánh dấu phòng (`ShowInstruction`, `ShowMarkWindows`, `ShowInstructionWithButtons`):**
  - Tăng độ tương phản nền thẻ hướng dẫn (`alpha = 0.88`) để đọc rõ khi chĩa camera vào cửa sổ lớp học sáng.
  - Thu gọn nút `Thoát` về góc phải dưới ở màn Quét sàn để mở rộng tối đa tầm nhìn mặt sàn ở giữa màn hình.
  - Làm rõ trạng thái tab đang chọn (`Hành lang` cam / `Bãi đỗ xe` xanh dương) so với tab chưa chọn (xám mờ) để người hướng dẫn không đánh dấu nhầm dãy cửa sổ.
- **Màn Đếm ngược (`ShowBigMessage`) & HUD Kịch bản 1 (`BuildHud`, `SetActions`):**
  - Đặt huy hiệu nền tối bo góc sau chữ đếm ngược lớn (`3 - 2 - 1`) để không bị chìm vào tường trắng.
  - Đổi nút `Thoát` trên thanh đầu HUD sang màu trung tính (`HudPalette.Neutral`, tránh màu đỏ dễ nhầm với cảnh báo nguy hiểm).
  - Bo góc và cắt khung `RectMask2D` cho thanh **KHÍ THỞ** (`AirBar`) cũng như hiệu ứng giữ nút (`HoldFill`).
- **Màn Kết quả Kịch bản 1 (`ShowResult`):**
  - Thay ký tự Unicode `★ / ☆` (dễ bị lỗi ô vuông trên một số font Android) bằng biểu tượng vector `HudSprites.Star` sắc nét.
  - Chia bố cục thành 3 thẻ rõ ràng (Điểm & Sao → Thông số Thời gian/Khí thở/FPS → Danh sách hành động Đúng/Sai dùng icon `HudSprites.Check` / `HudSprites.Cross` trên nền bo góc tô màu nhẹ).
  - Gom 2 nút phụ (`Thử lại`, `Trang chủ`) nằm ngang dưới nút chính (`Câu hỏi ôn tập`) để không bao giờ bị tràn chiều dọc màn hình.
- **Màn Quiz ôn tập dùng chung cho mọi kịch bản (`ShowQuestion`, `ShowAnswer`, `ShowQuizSummary`):**
  - Thêm **thanh tiến độ câu hỏi (Quiz Progress Bar)** ngay dưới tiêu đề `Câu X/Y`.
  - Đóng khung câu hỏi riêng; các phương án trả lời gắn nhãn **`A.`, `B.`, `C.`, `D.`** căn trái dễ đọc nhanh và dễ chạm bằng ngón cái.
  - Màn giải thích đáp án (`ShowAnswer`) bổ sung huy hiệu icon Đúng/Sai lớn, tách riêng thẻ **Đáp án đúng** và thẻ **Giải thích**.
  - Màn tổng kết Quiz (`ShowQuizSummary`) hiển thị thêm hàng sao đánh giá trực quan theo tỷ lệ câu đúng.

### 2. `Assets/FireSafety/Runtime/UI/DrillHudKit.cs` (HUD chung của KB3 & KB4)
- **Thanh trạng thái trên cùng & Nút hành động (`BuildTopBar`, `BuildPrimary`, `BuildSecondary`):**
  - Thêm đổ bóng (`AddShadow`) cho đồng hồ, tên bước và nhãn nút hành động để đọc rõ trên nền camera thực tế.
  - Tăng độ tương phản vòng nền tiến độ (`Track`) của nút tròn chính khi là nút **Giữ (Hold)** (`white, alpha = 0.28`) giúp người chơi nhận biết ngay nút cần nhấn giữ và thấy rõ vòng chạy trên nền sàn tối.
- **Bàn phím gọi khẩn cấp 114 (`ShowKeypad`, `RefreshKeypadText`):**
  - Thêm khung hiển thị số bo góc kèm chữ gợi ý mờ (`"Nhập số…"` + nhắc gọi `114`) khi chưa bấm phím, chuyển chữ trắng lớn `96px` khi nhập số.
  - Bổ sung nền tròn rõ ràng cho 2 nút **`Đóng`** và **`Xóa`** (trước đây chỉ có chữ trôi trên nền đen dễ bấm trượt).
- **Thẻ Kết quả KB3 & KB4 (`ShowResult`):**
  - Bổ sung nền bo góc tô màu nhẹ theo trạng thái Đúng/Sai cho từng dòng nhận xét giúp tách biệt rõ các câu giải thích dài.
  - Nới khoảng đệm an toàn phía dưới (`620px`) để danh sách nhận xét không bao giờ đè lên hàng 3 nút `Làm quiz / Thử lại / Trang chủ` trên các màn hình tỷ lệ ngắn.

### 3. Cập nhật `README.md` & Kiểm chứng tự động
- Cập nhật `README.md` bổ sung mô tả **Kịch bản 4 (`small_fire`)** và ghi nhận nguồn 2 model nội bộ `FireExtinguisher_ABC4.glb`, `VirtualHand.glb` (`Tools/ExtinguisherModel/`).
- Chạy bộ kiểm thử **Unity EditMode Tests (`6000.6.7f1`)**: **66/66 tests Passed**, không phát sinh lỗi hay cảnh báo biên dịch.
- Đẩy các thay đổi sạch (`DrillScreens.cs`, `DrillHudKit.cs`, `README.md`, `CHANGES.md`) lên nhánh `phu-ui-polish` (không đụng tới `ProjectSettings/*`).

---

## [21/12/2026] Đồng bộ Kịch bản 4 (`d520a62`) & Build APK Android
- Kéo commit `d520a62` trên nhánh `scenario-blocked-exit` (bổ sung KB4 dùng bình chữa cháy 3D + `DrillHudKit` + `Haptics`).
- Giữ cấu hình local `AndroidMinSdkVersion = 24` và xuất thành công `Builds/FireSafetyAR.apk` (`40.04 MB`, Unity `6000.6.7f1`, `ExitCode = 0`).

---

## [18/12 – 20/12/2026] Chuẩn bị môi trường Unity `6000.6.7f1` & Tài liệu
- Cài đặt **Unity `6000.6.7f1`** kèm Android Build Support (OpenJDK, NDK r27c, SDK); gỡ bỏ các bản cũ `6000.6.0f1` và `6000.6.4f1`.
- Cập nhật `README.md`, dọn file rác cũ (`android.apk` gốc ngày 13/12, thư mục `build/`), đẩy tài liệu lên nhánh `phu-android-docs` (`6825c81`).
- Giữ nguyên tắc không commit/push `ProjectSettings/*` khi chuyển nền tảng để bảo toàn cấu hình iOS của nhóm.
