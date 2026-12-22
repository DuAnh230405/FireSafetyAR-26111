# FireSafetyAR-26111 — AR Fire & Emergency Safety Drill

Ứng dụng **Thực tế tăng cường (Augmented Reality)** mô phỏng diễn tập thoát hiểm và xử lý sự cố cháy nổ ngay trong không gian phòng học thực tế, giúp người học rèn luyện phản xạ cơ thể (quan sát, thử cửa, cúi thấp tránh khói, thao tác bình chữa cháy theo quy trình **PASS**, gọi cứu hộ **114**) thay vì chỉ học lý thuyết thụ động.

| Thông tin | Chi tiết |
|---|---|
| **Học phần** | Augmented Reality – 20261 (Mã đồ án: **26111**) |
| **Thành viên** | Trần Đức Anh (`20231557`) · Đoàn Văn Phú (`20231621`) |
| **Engine & Đồ hoạ** | Unity `6000.6.7f1` · Universal Render Pipeline (URP) |
| **Nền tảng AR** | AR Foundation `6.6.2` · Google ARCore (Android API 24+) · Apple ARKit (iOS 15+) |
| **Input & Kiểm thử** | Unity Input System mới · NUnit EditMode Tests (`66/66` tests) |

---

## 1. Các kịch bản diễn tập

| ID (`scenario_data.json`) | Kịch bản | Kỹ năng & Tương tác AR chính | Trạng thái |
|---|---|---|---|
| `small_fire` | **Đám cháy nhỏ trong lớp** | Đánh dấu cửa/đám cháy/bình; nhặt bình; thao tác 3D cận cảnh (**chạm đồng hồ áp suất, vuốt rút chốt**); ngắm gốc lửa 1,5–2,5 m & quét ngang (**PASS**); thoát và gọi **114** nếu lửa lan rộng. | Hoạt động |
| `blocked_exit` | **Lối thoát duy nhất bị chặn** | Quét mặt phẳng ngang & dọc, đánh dấu cửa chính + dãy cửa sổ; **thử cửa nóng** bằng mu bàn tay (không mở cửa), **chèn khe cửa**, **đóng cửa sổ hành lang**, sang cửa sổ bãi đỗ xe **ra hiệu**, gọi **114** & chờ cứu hộ. | Hoạt động |
| `classroom_fire` | **Cháy trong lớp học** | Quét sàn & hiệu chuẩn 2 điểm (`S` → `E`); cúi thấp dưới lớp khói đang hạ dần (giữ thanh **Khí thở**), bỏ lại đồ đạc cá nhân, vòng tránh vùng lửa Cửa A, thoát qua Cửa B và giữ vị trí tại **Điểm tập kết** 3 giây. | Hoạt động |
| `corridor_smoke` | **Khói trong hành lang** | Tìm lối thoát hiểm qua hành lang nhiều khói theo biển chỉ dẫn. | Sắp ra mắt |

Mỗi lượt diễn tập kết thúc bằng **Thẻ kết quả (Điểm 0–100, Sao 0–3, Checklist hành động Đúng/Sai kèm lý do)** và phần **Câu hỏi ôn tập (Debrief Quiz)** tiếng Việt có giải thích chi tiết.

---

## 2. Cấu trúc thư mục dự án

```text
FireSafetyAR-26111/
├── Assets/
│   ├── FireSafety/                         # Module chính của ứng dụng (3 assemblies độc lập)
│   │   ├── Data/
│   │   │   └── scenario_data.json          # Toàn bộ tham số tuning, bố cục kịch bản & câu hỏi quiz (UTF-8)
│   │   ├── Models/                         # Mô hình 3D nội bộ cho tương tác cận cảnh
│   │   │   ├── FireExtinguisher_ABC4.glb   # Bình bột chữa cháy ABC 4 kg (thân, chốt, đồng hồ, vòi)
│   │   │   └── VirtualHand.glb             # Bàn tay ảo kiểm tra nhiệt độ cửa / thao tác bình
│   │   ├── Materials/                      # Vật liệu URP (khói, vùng nguy hiểm, cửa, điểm đánh dấu...)
│   │   ├── Runtime/                        # [Assembly: FireSafety] Logic & giao diện thời gian chạy
│   │   │   ├── DrillDirector.cs            # Bộ điều phối vòng đời chung & Kịch bản 1
│   │   │   ├── DrillDirector.BlockedExit.cs# Điều phối AR & sự kiện cho Kịch bản Lối thoát bị chặn
│   │   │   ├── DrillDirector.SmallFire.cs  # Điều phối AR & tương tác bình 3D cho Kịch bản Đám cháy nhỏ
│   │   │   ├── Data/                       # Lớp dữ liệu đọc JSON (ScenarioData, BlockedExitTuning, ExtinguisherTuning)
│   │   │   ├── Logic/                      # Công thức & máy trạng thái thuần C# (DrillRules, BlockedExitDrill, ExtinguisherDrill, RoomFrame, Triggers)
│   │   │   ├── Visuals/                    # Dựng cảnh AR 3D, lửa, lớp khói, đạo cụ (ScenarioStage, BlockedExitStage, SmallFireStage, HazardVisuals)
│   │   │   ├── UI/                         # Giao diện uGUI tạo bằng code (DrillScreens, DrillHudKit, HudSprites, VN*)
│   │   │   ├── Platform/                   # Âm thanh còi/lửa tạo bằng code, rung Haptics (iOS/Android), FPS & CSV log
│   │   │   └── Sandbox/                    # Chế độ giả lập phòng ảo test nhanh bằng chuột + bàn phím trong Editor
│   │   ├── Editor/                         # [Assembly: FireSafety.Editor] Công cụ tự động hoá trong Unity Editor
│   │   │   ├── SceneSetup.cs               # Dựng tự động scene AR chuẩn với XR Origin
│   │   │   ├── BuildMenus.cs               # Menu cấu hình & xuất bản nhanh cho Android (APK) và iOS (Xcode)
│   │   │   └── StagePreview.cs             # Xem trước & kết xuất bố cục kịch bản ngay trong Editor
│   │   └── Tests/EditMode/                 # [Assembly: FireSafety.Tests] 66 bài kiểm thử đơn vị (NUnit)
│   │
│   ├── Prefabs/                            # Prefab hiệu ứng hạt lửa, khói, bình chữa cháy và biển EXIT
│   ├── Plugins/iOS/                        # Plugin Objective-C++ gọi UIImpactFeedbackGenerator trên iPhone
│   ├── Scenes/
│   │   ├── FireDrill_Scenario1.unity       # Scene chính dùng để build lên thiết bị Android & iOS
│   │   └── BlockedExit_Sandbox.unity       # Scene phòng ảo thử nghiệm nhanh trong Unity Editor
│   ├── ThirdParty/                         # Tài nguyên 3D bên thứ ba (biển EXIT, bình chữa cháy mẫu)
│   └── XR/                                 # Cấu hình XR Plug-in Management (ARCore, ARKit, XR Simulation)
│
├── Tools/ExtinguisherModel/                # Script Python sinh thủ tục mô hình bình ABC 4 kg & bàn tay ảo (.glb)
├── Packages/manifest.json                  # Danh sách package Unity (AR Foundation, XRI, URP, glTFast...)
├── ProjectSettings/                        # Thiết lập dự án Unity 6000.6.7f1
├── CHANGES.md                              # Nhật ký theo dõi chi tiết các đợt cập nhật & nâng cấp UI/Android
└── README.md                               # Tài liệu hướng dẫn dự án
```

---

## 3. Hướng dẫn mở dự án & Chạy thử

### Yêu cầu môi trường
- **Unity Editor:** đúng phiên bản **`6000.6.7f1`** (cài kèm module *Android Build Support* hoặc *iOS Build Support*).
- **Thiết bị thực tế:**
  - **Android:** Android 7.0+ (API 24+), hỗ trợ ARCore và đã cài **Google Play Services for AR**.
  - **iOS:** iPhone hỗ trợ ARKit, chạy **iOS 15.0+**.

### Chạy thử trong Unity Editor (không cần điện thoại)
1. Mở project bằng **Unity `6000.6.7f1`**.
2. Mở scene `Assets/Scenes/FireDrill_Scenario1.unity` (hoặc `Assets/Scenes/BlockedExit_Sandbox.unity`) và bấm **Play**.
3. Dùng chuột & bàn phím (`WASD` di chuyển, giữ chuột phải xoay góc nhìn, `C` cúi người) để kiểm tra toàn bộ luồng kịch bản.

### Chạy kiểm thử tự động (EditMode Tests)
- Trong Unity Editor, mở **`Window > General > Test Runner > EditMode > Run All`** (66/66 bài kiểm thử logic, công thức điểm, khí thở, PASS và dữ liệu JSON).

---

## 4. Hướng dẫn Build lên thiết bị

### Build Android (`.apk`)
1. Vào **`File > Build Profiles > Android > Switch Platform`**.
2. Kiểm tra **`Edit > Project Settings > XR Plug-in Management`** (tab Android) đã tích **Google ARCore**.
3. Trong **`Player > Other Settings`**, đặt **Minimum API Level = Android 7.0 'Nougat' (API Level 24)**.
4. Đảm bảo danh sách scene build chỉ bật `Assets/Scenes/FireDrill_Scenario1.unity`.
5. Chạy menu **`Fire Safety > Android > Build APK`** → file xuất ra tại `Builds/FireSafetyAR.apk`.

### Build iOS (Xcode Project)
1. Trên macOS, chạy menu **`Fire Safety > iOS > Build Xcode project`** → xuất project tại `Builds/iOS`.
2. Mở project trong **Xcode**, chọn Team ký tự động (*Automatically manage signing*) và cài lên iPhone.

> **Quy tắc làm việc nhóm trên Git:** Không commit các thay đổi tự động trong `ProjectSettings/` khi chuyển đổi nền tảng build giữa macOS (iOS) và Windows (Android) nếu chưa thống nhất để tránh ghi đè cấu hình của nhau.

---

## 5. Bản quyền & Nguồn tài nguyên (Credits & Licenses)

| Tài nguyên | Nguồn / Tác giả | Giấy phép |
|---|---|---|
| `FireExtinguisher_ABC4.glb`, `VirtualHand.glb` | Nhóm tự sinh bằng mã nguồn trong `Tools/ExtinguisherModel/` | Nội bộ dự án |
| `extinguisher.fbx` (Fire Extinguisher 2) | Cameron "cron" Fraser (OpenGameArt) | CC BY-SA 4.0 |
| `library-maze-exit-sign-green-baked-1024.glb` | Sketchfab | *Cần xác nhận giấy phép trước khi nộp bản cuối* |
| Free Stylized Smoke Effects Pack | Maiami Studio | Unity Asset Store EULA |
| Particle Pack | Unity Technologies | Unity Asset Store EULA |
