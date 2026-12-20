# Tổng hợp thay đổi & Chuẩn bị bản Android (`scenario-blocked-exit`)

Cập nhật: **19/12/2026** | Nhánh hiện tại: `scenario-blocked-exit` (commit gốc `6d76a09`)

---

## 1. Môi trường Unity & Dọn dẹp hệ thống
- **Cài đặt đúng phiên bản Unity `6000.6.7f1`** (`b22767f04f04`) kèm **Android Build Support** (OpenJDK, Android NDK r27c, CMake, Android SDK Build/Platform Tools, Platforms 34/36/37).
- **Gỡ bỏ các bản Unity cũ:** `6000.6.0f1` và `6000.6.4f1` (giải phóng ổ C).
- **Khôi phục `ProjectSettings/ProjectVersion.txt`** về đúng `6000.6.7f1`.

## 2. Build APK Android (Mục 1)
- Chỉnh local `AndroidMinSdkVersion` trong `ProjectSettings/ProjectSettings.asset` từ `34` xuống `24` (mức tối thiểu của Google ARCore).
- Build lại thành công bằng **Unity `6000.6.7f1`** qua `FireSafety.EditorTools.BuildMenus.BuildAndroid` (IL2CPP, ARM64, OpenGL ES 3, Portrait, Google ARCore, scene `Assets/Scenes/FireDrill_Scenario1.unity`):
  - **File đầu ra:** `Builds/FireSafetyAR.apk` (`39,337,602` bytes, build xong lúc `19/12/2026 22:23`, `ExitCode = 0`).
  - **Log build:** `Logs/android_build_6000_6_7.log`.

## 3. Dọn repo & Cập nhật tài liệu (Mục 3)
- **Cập nhật `README.md`:** Bổ sung mô tả 3 kịch bản (`classroom_fire`, `corridor_smoke` sắp ra mắt, `blocked_exit`), cấu trúc thư mục `Assets/FireSafety/`, hướng dẫn mở & build Android/iOS, và giữ nguyên mục Credits/Licenses (vẫn đánh dấu license model Exit sign cần xác nhận trước khi nộp).
- **Xoá file cũ/rác local:**
  - Xoá `android.apk` (bản build cũ ngày 13/12 ở thư mục gốc) để tránh cài nhầm.
  - Xoá thư mục `build/` rỗng (chỉ chứa log dừng build cũ).
- **Lưu ý Git (quan trọng):**
  - Các file `ProjectSettings/*`, `Assets/Settings/*`, `Assets/XR/XRGeneralSettings.asset` đang có thay đổi local do chuyển nền tảng sang Android và hạ `AndroidMinSdkVersion = 24`. **Không commit/push** các file này lên GitHub khi chưa thống nhất với Đức Anh để tránh ảnh hưởng cấu hình iOS.
  - `Week5_Member2_Update.docx` và `CHANGES.md` là file tài liệu/ghi chú cá nhân ở local (không bắt buộc đưa lên nhánh code).

## 4. Việc cần bạn trực tiếp thực hiện (Mục 2 & trước hạn nộp 23/12 13:30)
*(Các mục cần thao tác trên điện thoại thật và lớp học không thể chạy tự động trên PC)*:
1. **Cài & test trước `Builds/FireSafetyAR.apk`** trên điện thoại Android (có **Google Play Services for AR**):
   - Chạy trọn 1 lượt **Kịch bản 3 (`Lối thoát duy nhất bị chặn`)** và **Kịch bản 1 (`Cháy trong lớp học`)**.
   - Ghi/chụp lại mọi lỗi hoặc chỗ khó thao tác (bắt tường/cửa sổ, nút giữ 2–3s, bán kính đứng 0.8 m, FPS) gửi Đức Anh.
2. **Sáng thứ 2 (21/12) – User Test tại lớp (5–10 bạn):**
   - Cho các bạn trải nghiệm trực tiếp ở phòng học tầng 4.
   - Thu thập đủ **pre-quiz, post-quiz, bảng hỏi SUS** và nhận xét.
3. **Trước 13:30 thứ 4 (23/12):**
   - Xác nhận rõ license của model Exit sign trong `README.md` (hoặc thay model).
   - Kéo bản fix cuối của Đức Anh, gộp nhánh về `main` và tạo **Release `v1.0`**.
   - Hoàn thiện **Demo clip (2–3 phút)**, **Presentation clip (10–12 phút)** và **Final Report (20–30 trang)**.
