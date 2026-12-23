# Nhật ký thay đổi dự án (`CHANGES.md`)

> File này ghi lại mọi thay đổi của cả nhóm (Trần Đức Anh, Đoàn Văn Phú). **Mỗi lần commit hoặc push đều phải thêm một mục ở đây**: ngày, người làm, nhánh, đã đổi gì, đã kiểm chứng gì. Mục mới nhất nằm trên cùng.

---

## [23/12/2026 - Đợt 5] Sửa lại Android tối thiểu: API 26 (Trần Đức Anh)

Nhánh `main`, sau commit `d56c7a2`. Trạng thái: biên dịch không lỗi, 86/86 test đạt trong Unity; không cần build lại APK.

- APK bản phát hành `v1.0` đọc ra Minimum API Level = 26 (Android 8.0), không phải 24 như mục Đợt 4 ghi, dù menu build đã đặt 24.
- Menu `Fire Safety > Android > Build APK` nay đặt thẳng API 26; README ghi Android 8.0 (API 26). APK `v1.0` vẫn dùng được, không đổi.
- `BuildMenus.cs`, `README.md`.

---

## [23/12/2026 - Đợt 4] Android tối thiểu API 24, README ghi tiến độ, gộp vào `main` (Trần Đức Anh)

Sau commit `2847324`. Trạng thái: biên dịch không lỗi, 86/86 test đạt trong Unity; chưa build lại APK với cấu hình mới.

- Menu `Fire Safety > Android > Build APK` tự đặt Minimum API Level = 24 (Android 7.0). Trước đây dự án để API 34 theo mẫu của Unity, nên máy dưới Android 14 không cài được.
- README ghi tiến độ: Kịch bản 1 đã hoàn thiện, Kịch bản 2 khoảng 70%, Kịch bản 3 khoảng 50%, kèm phần còn thiếu.
- Gộp nhánh `scenario-blocked-exit` vào `main`.
- `BuildMenus.cs`, `README.md`.

---

## [23/12/2026 - Đợt 3] Menu ghi rõ Kịch bản 2 và 3 đang hoàn thiện (Trần Đức Anh)

Nhánh `scenario-blocked-exit`, sau commit `2847324`. Trạng thái: biên dịch không lỗi, 86/86 test đạt trong Unity; đã xem ảnh kết xuất của menu, chưa thử trên Android.

- Kịch bản 1 đứng đầu, nút xanh, có nhãn "KỊCH BẢN CHÍNH" và mô tả.
- Kịch bản 2 và 3 nằm chung một thẻ xám "ĐANG HOÀN THIỆN", kèm một dòng ghi chú. Vẫn bấm vào chơi thử được.
- Bật hoặc tắt nhãn này bằng `inProgress` của từng kịch bản trong `scenario_data.json`.
- `DrillScreens.cs`, `VN.cs`, `ScenarioData.cs`, `scenario_data.json`, `Kb1Snapshots.cs`.

---

## [23/12/2026 - Đợt 2] Biển EXIT trên cửa chính ở Kịch bản 1 (Trần Đức Anh)

Nhánh `scenario-blocked-exit`, sau commit `2847324`. Trạng thái: biên dịch không lỗi, 86/86 test đạt trong Unity; đã cài lên iPhone 12 Pro Max, chưa kiểm tra vị trí biển trong phòng thật. Chưa thử trên Android.

- Gắn biển EXIT có sẵn của dự án (`Prefab_ExitSign`) phía trên cửa chính đã đánh dấu, cao khoảng 2,2 m, quay mặt vào phòng. Dùng cho cả 4 tình huống và cả 2 chế độ.
- Biển bám theo AR Anchor cùng đám cháy và bình, nên không trôi khi AR hiệu chỉnh.
- `Props.cs`, `SmallFireStage.cs`, `DrillDirector.SmallFire.cs`, `Kb1Snapshots.cs`.

---

## [23/12/2026] Sửa cách chấm điểm khi không đạt ở Kịch bản 1 (Trần Đức Anh)

Nhánh `scenario-blocked-exit`, sau commit `9cd8506`. Trạng thái: biên dịch không lỗi, 86/86 test đạt trong Unity (10:46 ngày 23/12); chưa thử trên iPhone và Android.

- Lỗi cũ: đứng sát lửa đến khi bị bỏng, không làm bước nào, vẫn được 90 điểm, vì điểm chỉ trừ lỗi từ 100 mà không xét các bước chưa làm.
- Khi không đạt, điểm = 100 × số bước đúng ÷ số bước cần làm − 10 × số lỗi, tối đa 69. Không làm gì thì được 0 điểm.
- Bước cần làm: lửa nhỏ và cháy lại có 6 bước (hô hoán, đọc đồng hồ, rút chốt, phun vào gốc, dập tắt, theo dõi); bình lỗi áp có 5 (hô hoán, đọc đồng hồ, bấm chuông, rời phòng và đóng cửa, gọi 114); lửa lớn có 4 (hô hoán, bấm chuông, rời phòng và đóng cửa, gọi 114).
- Màn kết quả khi không đạt liệt kê các bước "Chưa làm". Công thức cho lượt đạt giữ nguyên.
- Thêm 3 test. Kịch bản 2 vẫn dùng cách chấm cũ.
- `ExtinguisherDrill.cs`, `DrillDirector.SmallFire.cs`, `VNExtinguisher.cs`, `ExtinguisherTests.cs`, `ExtinguisherTextTests.cs`, README.

---

## [22/12/2026 - Đợt 2] Chỉ đường và cách lấy bình trong Kịch bản 1 (Trần Đức Anh)

Nhánh `scenario-blocked-exit`, sau commit `bb55005`. Trạng thái: biên dịch không lỗi, 83/83 test đạt trong Unity; bản cuối chưa thử trên iPhone và Android.

- Thêm mũi tên chạy trên sàn dẫn tới mục tiêu: xanh dương tới bình, cam tới đám cháy, xanh lá ra cửa; vòng tròn và viên đá tại bình và cửa.
- Mũi tên trên màn hình giờ chỉ cả tới đám cháy sau khi rút chốt (trước đây biến mất), và mờ đi khi đã nhìn đúng hướng.
- Chế độ Kiểm tra: hiện vị trí cửa chính và bình kèm khoảng cách, không nói nên đi đâu; khi app báo phải rời phòng thì có mũi tên ra cửa.
- Lấy bình: phải đứng gần **và** hướng camera vào bình; quay đi khi đang giữ thì hủy. Đứng gần mà chưa nhìn vào bình thì app nhắc và mũi tên chỉ về phía bình.
- Lấy bình có chuyển động: đang giữ thì bình nghiêng và nhấc nhẹ, đủ 1 giây thì được nhấc khỏi chỗ và đưa vào tay trong 1,2 giây (trước đây hiện ngay trên tay). Khi bỏ bình thì bình hạ xuống khỏi khung hình.
- Sửa lỗi lửa tắt khi ra khỏi cửa: lửa và khói vẫn cháy tiếp sau khi rời phòng, tiếng lửa nhỏ lại vì cửa đã đóng.
- Rút chốt đúng cơ chế thật: phải nắm vào khuyên chốt và kéo theo trục của chốt (lệch khoảng 30 độ vẫn được). Trước đây vuốt bất kỳ đâu, hướng nào cũng rút được. Kéo sai hướng thì app nhắc, không trừ điểm. Nút "Rút chốt" dự phòng hiện sau 15 giây (trước là 6).
- Bước rút chốt: người chơi tự xoay bình (vuốt trên thân bình), app không xoay sẵn nữa. Hướng kéo đúng thay đổi theo góc bình; chốt còn chĩa về phía người chơi (dưới 30 độ) thì chưa rút được, phải xoay tiếp. Bình xoay theo đúng chiều ngón tay (trước đây bị ngược).
- Tìm đám cháy (cả 2 chế độ): vì AR không có mùi, ngay khi có mùi khét màn hình hiện mũi tên chỉ hướng tới chỗ cháy. Nút "Hô hoán" chỉ hiện sau khi camera đã thấy khói hoặc lửa ở thùng rác; trước đó cũng chưa lấy bình hay rời phòng được. Lửa bùng sau khi thấy khói ít nhất 2 giây (tối đa 15 giây dù chưa tìm ra), thời gian lửa lan không tính lúc còn âm ỉ mà chưa tìm ra.
- Đổi "Hô hoạn" thành "Hô hoán": chỉ là hét to, chuông không còn tự reo.
- Chuông báo cháy: khi không dập được (lửa lớn, bình lỗi áp, hết bột) thì hiện nút "Bấm chuông báo cháy" trên màn hình; bấm xong mới ra cửa và gọi 114. Rời phòng mà chưa bấm chuông bị trừ 10 điểm, trừ khi lửa đã lan. Chế độ Kiểm tra luôn có nút này khi lửa đang cháy để không lộ đáp án.
- Cháy lại: lửa tắt mà còn khói đen thì phun tiếp được. Thả cò rồi phun thêm 1,5 giây vào gốc là tàn tắt hẳn, lửa không bùng lại. Thời gian bùng lại 6 giây (trước là 4). Thời gian theo dõi 5 giây chỉ tính khi không còn tàn.
- Đứng sát lửa (dưới 1 m): sau 2 giây trừ 10 điểm và đếm ngược, quá 7 giây liên tục thì không đạt (bị bỏng). Lùi lại là hết đếm.
- Lửa lớn lan sau 40 giây (trước là 30) vì có thêm bước bấm chuông.
- Pop-up "DẤU HIỆU" (cả 2 chế độ) cho những thứ AR không truyền được: mùi khét lúc đầu (chưa thấy khói), khói bốc lên, hơi nóng khi lửa lớn, còn mùi khét và khói đen khi còn tàn, mùi nhạt dần khi đã tắt hẳn, khói lọt qua khe cửa khi đã ra ngoài.
- README: cập nhật số test (83) và thời gian bùng lại (6 giây).
- `ExtinguisherDrill.cs`, `DrillDirector.SmallFire.cs`, `SmallFireStage.cs`, `DrillHudKit.cs`, `VNExtinguisher.cs`, `Kb1Snapshots.cs`, `ExtinguisherTests.cs`, `ExtinguisherTextTests.cs`, `HudProgress.cs`, `HudProgressTests.cs`, `ExtinguisherTuning.cs`, `scenario_data.json`.

---

## [22/12/2026] Tối ưu Kịch bản 1 "Đám cháy nhỏ trong lớp" & ghép giao diện của Phú (Trần Đức Anh)

Nhánh `scenario-blocked-exit`, tiếp theo commit `d520a62`. Trạng thái: đã chạy trên iPhone chiều 22/12, tạm ổn, còn chỉnh tiếp. Chưa thử trên Android.

### 1. Đánh số lại kịch bản
- KB1 = `small_fire` (kịch bản chính), KB2 = `blocked_exit`, KB3 = `classroom_fire`. Các mục cũ bên dưới dùng cách đánh số trước đó (`small_fire` là KB4).

### 2. Luật chơi (`ExtinguisherDrill.cs`, `ExtinguisherTuning.cs`, `scenario_data.json`)
- 4 tình huống: **Lửa nhỏ**, **Cháy lại** (còn tàn, bùng lại sau khi dập), **Bình lỗi áp** (kim ở vạch đỏ), **Lửa lớn** (phải rời phòng).
- 2 chế độ: **Luyện tập** (chọn tình huống, có gợi ý) và **Kiểm tra** (tình huống ngẫu nhiên, không gợi ý).
- Tính lỗi khi đứng quá gần, đứng sai phía so với cửa, cố dập lửa lớn, phản ứng chậm.
- Thời gian tối đa 150 giây (trước là 120), mốc bắt đầu trừ điểm thời gian 75 giây (trước là 60).
- File log ghi thêm chế độ, tình huống, lý do rời phòng, lượng bột, tỉ lệ phun trúng gốc lửa.

### 3. Hình ảnh & âm thanh (`SmallFireStage.cs`, `Services.cs`)
- Sửa lỗi ngọn lửa không đổi kích thước: lửa nhỏ giờ vừa miệng thùng, nhỏ lại khi bị xịt; lửa lớn cao và lan sang bên.
- Khói đen = còn tàn, khói trắng = đã tắt hẳn. Bột phun ra từ vòi, tung lên ở gốc lửa và để lại vệt trên sàn.
- Vòi phun và ống dẫn hiện khi xịt. Chuông báo cháy mới, tiếng lửa theo hướng, tiếng đóng cửa, khói mờ quanh màn hình khi lửa lan.
- Cảnh được neo bằng AR Anchor tại đám cháy.

### 4. Thao tác với bình (`DrillDirector.SmallFire.cs`, `DrillHudKit.cs`)
- Chạm vào đồng hồ thì phóng to để đọc kim; không còn nhãn che mặt đồng hồ.
- Rút chốt: bình xoay nghiêng để thấy khuyên chốt; vuốt ngắn được cộng dồn; vuốt bắt đầu từ nút "Bóp cò" vẫn rút được chốt và không bị trừ điểm.
- Chế độ Kiểm tra không hiện tên bộ phận.

### 4b. Âm thanh & rung (`Services.cs`, `DrillSounds.cs`, `Haptics.cs`, `FireSafetyHaptics.mm`)
- iPhone: app vẫn phát tiếng khi máy gạt sang chế độ im lặng (trước đây mất tiếng hoàn toàn).
- Làm lại tiếng lửa và tiếng đóng cửa cho nghe được trên loa điện thoại; tiếng lửa to nhỏ theo cỡ lửa và khoảng cách.
- Chuông tự nhỏ đi khi đang xịt; tiếng xịt tăng giảm mượt và yếu dần khi sắp hết bột.
- Thêm tiếng: bóp cò khi chưa rút chốt, chọn sai, chạm nút, kết thúc ĐẠT / KHÔNG ĐẠT.
- Rung theo ý nghĩa: đúng, cảnh báo, sai. Sửa lỗi rung "đứng quá gần" bị rung của bình xịt chặn mất.

### 5. Ghép nhánh `phu-ui-polish` (`96c17d7`)
- Đã ghép `DrillScreens.cs` và `DrillHudKit.cs` của Phú, không xung đột. `README.md` dùng bản của Phú làm nền, cập nhật thêm 4 tình huống, 2 chế độ và số test.
- Thẻ kết quả: dùng hết chiều cao màn hình và đưa lỗi sai lên đầu (trước đó chỉ hiện 6 dòng nên lỗi sai có thể bị khuất).
- Màn "Tình huống" dùng cùng kiểu khung với các màn khác.

### 6. Kiểm chứng
- `BuildMenus.cs`: menu `Fire Safety > iOS > Build Xcode project` tự chọn Append khi đã có dự án Xcode, giữ nguyên phần ký tên. Bản iOS xuất lúc 14:17 ngày 22/12.
- Unity `6000.6.7f1`: biên dịch không lỗi, **76/76** EditMode tests đạt.
- Thêm menu `Fire Safety > Snapshots of Scenario 1` (`Editor/Kb1Snapshots.cs`) để chụp thử các màn hình vào `Temp/kb1_*.png`.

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
