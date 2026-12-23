# FireSafetyAR-26111 — AR Fire & Emergency Safety Drill

Ứng dụng **Thực tế tăng cường (Augmented Reality)** mô phỏng diễn tập thoát hiểm và xử lý sự cố cháy nổ ngay trong không gian phòng học thực tế, giúp người học rèn luyện phản xạ cơ thể (quan sát, thử cửa, cúi thấp tránh khói, thao tác bình chữa cháy theo quy trình **PASS**, gọi cứu hộ **114**) thay vì chỉ học lý thuyết thụ động.

| Thông tin | Chi tiết |
|---|---|
| **Học phần** | Augmented Reality – 20261 (Mã đồ án: **26111**) |
| **Thành viên** | Trần Đức Anh (`20231557`) · Đoàn Văn Phú (`20231621`) |
| **Engine & Đồ hoạ** | Unity `6000.6.7f1` · Universal Render Pipeline (URP) |
| **Nền tảng AR** | AR Foundation `6.6.2` · Google ARCore (Android API 24+) · Apple ARKit (iOS 15+) |
| **Input & Kiểm thử** | Unity Input System mới · NUnit EditMode Tests (`86/86` tests) |

---

## 1. Các kịch bản diễn tập

| # | ID (`scenario_data.json`) | Kịch bản | Cách phản ứng được dạy |
|---|---|---|---|
| 1 (chính) | `small_fire` | **Đám cháy nhỏ trong lớp** | Quyết định dập lửa bằng bình bột theo **PASS**, hay rời phòng, đóng cửa và gọi **114** |
| 2 | `blocked_exit` | **Lối thoát duy nhất bị chặn** | Ở lại: thử cửa bằng mu bàn tay, không mở cửa nóng, chèn khe, đóng cửa sổ hành lang, ra hiệu, gọi **114** |
| 3 | `classroom_fire` | **Cháy trong lớp học** | Thoát ra: cúi thấp dưới lớp khói, bỏ lại đồ đạc, qua Cửa B, đến điểm tập kết |

> **Tiến độ:** Kịch bản 1 đã hoàn thiện và là trọng tâm của dự án. Kịch bản 2 (khoảng 70%) và Kịch bản 3 (khoảng 50%) chơi được trọn lượt nhưng còn đang hoàn thiện; trong app chúng nằm ở mục "Đang hoàn thiện". Cả hai chưa có chế độ Luyện tập/Kiểm tra, AR Anchor và cách tính điểm mới khi không đạt; Kịch bản 3 còn thiếu mũi tên dẫn hướng, HUD mới và bộ câu hỏi riêng.

### Kịch bản 1 (chính): bốn tình huống

Người hướng dẫn quét sàn rồi chạm 3 điểm: ngưỡng cửa chính, chỗ cháy (cách cửa ít nhất 2 m) và chỗ để bình.

| Tình huống | Dấu hiệu | Xử lý đúng |
|---|---|---|
| Lửa nhỏ | Lửa vừa miệng thùng, kim ở vạch xanh | Dập theo PASS, theo dõi 5 giây, báo bảo vệ |
| Cháy lại | Lửa tắt nhưng còn khói đen, để quá 6 giây thì bùng lại | Giữ bình, phun thêm vào tàn |
| Bình lỗi áp | Kim ở vạch đỏ | Bấm chuông, rời phòng, đóng cửa, gọi 114 |
| Lửa lớn | Lửa cao, lan sang bên | Không lấy bình, bấm chuông, rời phòng ngay, gọi 114 |

- **Luyện tập:** tự chọn tình huống, có gợi ý từng bước. **Kiểm tra:** tình huống ngẫu nhiên, không gợi ý.
- **Bình bột có 12 giây.** Phun vào gốc lửa và quét qua lại thì khoảng 3 giây là tắt; phun lên ngọn lửa thì hết bột trước.
- **Điểm** = 100 − 10 × số lỗi − 0,5 × số giây quá 75. Đạt từ 70, sao ở mức 70/80/90. Hết 150 giây là thua. Khi **không đạt** (bị bỏng, ở lại sau khi lửa lan, hết giờ...), chỉ tính các bước đã làm đúng: 100 × số bước đúng ÷ số bước cần làm − 10 × số lỗi, tối đa 69.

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
│   │   │   └── VirtualHand.glb             # Bàn tay ảo kiểm tra nhiệt độ cửa
│   │   ├── Materials/                      # Vật liệu URP (khói, vùng nguy hiểm, cửa, điểm đánh dấu...)
│   │   ├── Resources/                      # Ảnh đồng hồ áp suất vạch đỏ (tình huống Bình lỗi áp)
│   │   ├── Runtime/                        # [Assembly: FireSafety] Logic & giao diện thời gian chạy
│   │   │   ├── DrillDirector.cs            # Bộ điều phối vòng đời chung & Kịch bản 3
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
│   │   │   ├── Kb1Snapshots.cs             # Menu Fire Safety > Snapshots of Scenario 1: chụp thử các màn hình KB1
│   │   │   └── StagePreview.cs             # Xem trước & kết xuất bố cục kịch bản ngay trong Editor
│   │   └── Tests/EditMode/                 # [Assembly: FireSafety.Tests] 86 bài kiểm thử đơn vị (NUnit)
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
- Trong Unity Editor, mở **`Window > General > Test Runner > EditMode > Run All`** (86/86 bài kiểm thử logic, công thức điểm, khí thở, PASS và dữ liệu JSON).

---

## 4. Hướng dẫn Build lên thiết bị

### Build Android (`.apk`)
1. Vào **`File > Build Profiles > Android > Switch Platform`**.
2. Kiểm tra **`Edit > Project Settings > XR Plug-in Management`** (tab Android) đã tích **Google ARCore**.
3. Không cần chỉnh **Minimum API Level**: menu build ở bước 5 tự đặt Android 7.0 (API Level 24).
4. Đảm bảo danh sách scene build chỉ bật `Assets/Scenes/FireDrill_Scenario1.unity`.
5. Chạy menu **`Fire Safety > Android > Build APK`** → file xuất ra tại `Builds/FireSafetyAR.apk`.

### Build iOS (Xcode Project)
1. Trên macOS, chạy menu **`Fire Safety > iOS > Build Xcode project`** → xuất project tại `Builds/iOS`.
2. Mở project trong **Xcode**, chọn Team ký tự động (*Automatically manage signing*) và cài lên iPhone.

> **Quy tắc làm việc nhóm trên Git:** Không commit các thay đổi tự động trong `ProjectSettings/` khi chuyển đổi nền tảng build giữa macOS (iOS) và Windows (Android) nếu chưa thống nhất để tránh ghi đè cấu hình của nhau. Mỗi lần commit hoặc push phải ghi một mục vào `CHANGES.md`.

---

## 5. Bản quyền & Nguồn tài nguyên (Credits & Licenses)

| Tài nguyên | Nguồn / Tác giả | Giấy phép |
|---|---|---|
| `FireExtinguisher_ABC4.glb`, `VirtualHand.glb` | Nhóm tự sinh bằng mã nguồn trong `Tools/ExtinguisherModel/` | Nội bộ dự án |
| `extinguisher.fbx` (Fire Extinguisher 2) | Cameron "cron" Fraser (OpenGameArt) | CC BY-SA 4.0 |
| `library-maze-exit-sign-green-baked-1024.glb` | “Low Poly Green Running Man Exit Sign” của JeffK ([Sketchfab](https://sketchfab.com/3d-models/low-poly-green-running-man-exit-sign-5f0889c3f49544ac86080148d423b943)) | CC BY 4.0 |
| Free Stylized Smoke Effects Pack | Maiami Studio | Unity Asset Store EULA |
| Particle Pack | Unity Technologies | Unity Companion License |
