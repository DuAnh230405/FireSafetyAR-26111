# FireSafetyAR-26111

**AR Fire and Emergency Safety Drill** — Ứng dụng thực tế tăng cường (AR) mô phỏng diễn tập thoát hiểm khi có cháy (Unity 6000.6.7f1, URP, AR Foundation / ARCore / ARKit, Input System).

- **Course:** Augmented Reality – 20261 (Project 26111)
- **Team:** Trần Đức Anh (20231557), Đoàn Văn Phú (20231621)

---

## Implemented Scenarios (`Assets/FireSafety/`)

1. **Kịch bản 1 – Cháy trong lớp học (`classroom_fire`)**
   - Quét sàn & hiệu chuẩn 2 điểm (điểm xuất phát `S`, cửa thoát `E`).
   - Diễn tập: tránh vùng lửa lan tại Cửa A, cúi thấp dưới lớp khói đang hạ dần (theo dõi thanh **Khí thở**), bỏ lại đồ đạc, thoát qua Cửa B và giữ vị trí tại **Điểm tập kết** trong 3 giây.
   - Chấm điểm (0–100, đạt từ 70), bảng checklist hành động đúng/sai và 9 câu quiz ôn tập.
2. **Kịch bản 2 – Khói trong hành lang (`corridor_smoke`)**
   - Hiển thị trạng thái **Sắp ra mắt** (Coming soon).
3. **Kịch bản 3 – Lối thoát duy nhất bị chặn (`blocked_exit`)**
   - Quét mặt phẳng ngang & dọc, đánh dấu cửa chính (ngưỡng cửa + tay nắm) và các cửa sổ dãy **Hành lang** / **Bãi đỗ xe**.
   - Diễn tập: thử cửa bằng mu bàn tay (không mở cửa nóng), chèn khe cửa ngăn khói, đóng hết cửa sổ hành lang, sang cửa sổ bãi đỗ xe ra hiệu đèn pin, gọi **114**, chờ xe thang cứu hộ 5 giây và làm quiz 5 câu.
4. **Kịch bản 4 – Đám cháy nhỏ trong lớp (`small_fire`)**
   - Đánh dấu cửa, đám cháy nhỏ và bình chữa cháy; phát hiện cháy, nhặt bình và thao tác cận cảnh trực tiếp lên mô hình 3D (`FireExtinguisher_ABC4.glb` & `VirtualHand.glb`): kiểm tra đồng hồ áp suất, rút chốt an toàn.
   - Phun dập lửa theo quy trình **PASS** (ngắm gốc lửa từ khoảng cách 1,5–2,5 m + quét ngang qua lại), theo dõi đám cháy sau khi tắt hoặc thoát ra cửa và gọi **114** nếu lửa lan rộng.

---

## Project Structure

- `Assets/FireSafety/Runtime/` — Luồng điều khiển (`DrillDirector`), quy tắc (`DrillRules`, `BlockedExitDrill`), dữ liệu (`ScenarioData`, `BlockedExitTuning`), hiển thị AR & UI tiếng Việt (`VN`, `VNBlockedExit`).
- `Assets/FireSafety/Data/scenario_data.json` — Tham số tuning, bố cục kịch bản và câu hỏi quiz.
- `Assets/FireSafety/Editor/` — Menu dựng scene (`Fire Safety > Build Scenario 1 Scene`), sandbox (`BlockedExit_Sandbox`), và cấu hình build (`BuildMenus`).
- `Assets/FireSafety/Tests/EditMode/` — Bộ kiểm thử đơn vị (EditMode tests).
- `Assets/Scenes/FireDrill_Scenario1.unity` — Scene chính để build.

---

## How to Open & Build

1. Mở project bằng **Unity `6000.6.7f1`** (khuyên dùng đúng phiên bản này để tránh re-import).
2. Mở scene `Assets/Scenes/FireDrill_Scenario1.unity`.
3. **Chạy thử trong Editor:** Bấm Play (hoặc mở `Assets/Scenes/BlockedExit_Sandbox.unity` cho kịch bản 3).
4. **Build Android (APK):**
   - Chuyển nền tảng sang **Android**, kiểm tra **XR Plug-in Management > Google ARCore** đã bật.
   - Đặt **Player > Other Settings > Minimum API Level = 24** (nếu máy đích chạy Android 7.0+).
   - Chạy menu **`Fire Safety > Android > Build APK`** → xuất ra `Builds/FireSafetyAR.apk`.
   - Cài lên điện thoại Android có cài sẵn **Google Play Services for AR**.
5. **Build iOS (Xcode):**
   - Chạy menu **`Fire Safety > iOS > Build Xcode project`** → mở Xcode ký và cài lên iPhone.

> **Lưu ý Git:** Không commit các thay đổi phát sinh trong `ProjectSettings/` khi đổi nền tảng Android/iOS nếu chưa thống nhất giữa các thành viên.

---

## Credits & Licenses

- **4 kg ABC Extinguisher & Virtual Hand models:** `FireExtinguisher_ABC4.glb`, `VirtualHand.glb` – generated procedurally in-house (`Tools/ExtinguisherModel/`)
- **Exit sign model:** `library-maze-exit-sign-green-baked-1024.glb` (Sketchfab) – *licence to be confirmed before final submission*
- **Fire Extinguisher 2:** Cameron "cron" Fraser (OpenGameArt), CC BY-SA 4.0
- **Free Stylized Smoke Effects Pack:** Maiami Studio (Unity Asset Store EULA)
- **Particle Pack:** Unity Technologies (Unity Asset Store EULA)
