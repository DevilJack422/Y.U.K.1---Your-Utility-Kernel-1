---
description: Quy chuẩn viết code Single Source of Truth (SSOT) & Cấm Magic Number cho dự án Y.U.K.1
---

# QUY TRÌNH SINGLE SOURCE OF TRUTH & CẤM MAGIC NUMBER (Y.U.K.1)

Mọi tính năng mới hoặc lần tái cấu trúc (refactor) trong dự án **Y.U.K.1** bắt buộc phải tuân thủ nghiêm ngặt 3 nguyên tắc sau trước khi hoàn thành:

## 1. Cấm Magic Number & Magic String
- **Tuyệt đối không** gõ cứng con số nghiệp vụ, kích thước lưới, khoảng thời gian (ms/giây), ngưỡng biên (`Clamp`), đơn vị quy đổi (`1024`), hoặc tên Resource Key của Theme trực tiếp bên trong thân hàm.
- *(Ngoại lệ cho phép: các hằng số toán học và chỉ mục cơ bản như `0`, `1`, `-1`, `/ 2`, `% 2`).*
- **Quy tắc đặt vị trí hằng số:**
  - Nếu hằng số **chỉ dùng nội bộ trong 1 class**: khai báo `private const` (hoặc `private static readonly`) ngay đầu class đó với tên tường minh có kèm đơn vị (VD: `AnimationIntervalMs`, `GpuCounterRefreshIntervalSeconds`).
  - Nếu hằng số **dùng chung từ 2 file trở lên** (như `LedGridSize`, `ThemeKeys`, `BytesPerKilobyte`, giá trị `Defaults`): bắt buộc gom vào **1 file gốc duy nhất** `Constants/AppConstants.cs`.

## 2. Nguyên tắc "1 Biến gốc — 1 Hàm gốc — 1 Class/Interface gốc"
Trước khi tạo bất kỳ biến, hàm hay class mới nào, bắt buộc thực hiện bước kiểm tra 3 câu hỏi sau:
1. **Đã có Biến / Hằng số gốc chưa?** Nếu giá trị (tên app, URL mặc định, kích thước lưới, tên màu Theme, hệ số đơn vị) đã tồn tại trong `AppConstants.cs` hoặc `AppSettings.cs`, bắt buộc tái sử dụng thay vì khai báo lại.
2. **Đã có Hàm gốc chưa?** Nếu 2 nơi trở lên có cùng logic tính toán, chuẩn hóa dữ liệu (`ClampPercent`), định dạng đơn vị (`FormatSpeed`), hoặc dọn dẹp tài nguyên (`DisposeGpuCounters`), phải trích xuất thành **1 hàm gốc duy nhất** (mở rộng bằng tham số nếu cần) thay vì copy-paste.
3. **Đã có Class / Interface gốc chưa?** Nếu nhiều class chia sẻ chung vòng đời hoặc thuộc tính/hành vi (VD: các Service cần quản lý tài nguyên `IDisposable`), phải kế thừa từ **1 Base Class hoặc Interface gốc** (VD: `DisposableServiceBase`) thay vì viết lặp lại ở từng class.

## 3. Quy tắc "Sửa tại 1 điểm duy nhất" (Audit Checklist trước khi Build)
Trước khi báo hoàn thành một giai đoạn, tự rà soát 4 mục sau:
- [ ] Không còn con số/chuỗi cấu hình gõ cứng rải rác trong thân hàm.
- [ ] Thay đổi một thông số nghiệp vụ (VD: đổi lưới LED từ 16×16 sang 20×20, hoặc đổi URL Ollama mặc định) chỉ cần sửa tại **đúng 1 dòng duy nhất**.
- [ ] Không cấp phát mảng/object tạm không cần thiết bên trong vòng lặp Timer tốc độ cao (`100ms` – `1500ms`) để giữ RAM nền `< 50MB`.
- [ ] `dotnet build` đạt `0 Warning, 0 Error`.
