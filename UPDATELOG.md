# UPDATE LOG – UC04: Quản lý và cấu hình đợt nghiên cứu - 05/11/2026

## Frontend

- **Thêm `RegistrationListPage.tsx`:** Hiển thị danh sách đợt, tạo, sửa, xóa và quản lý trạng thái đợt nghiên cứu.
- **Thêm `RegistrationConfigurationPage.tsx`:** Xây dựng Wizard cấu hình đợt gồm 5 bước: Mốc thời gian, Quy định, Tiêu chí & trọng số, Hồ sơ & quy trình, Xác nhận.
- **Thêm `RegistrationConfigurationSelectionPage.tsx`:** Trang hướng dẫn người dùng chọn đợt cần cấu hình từ danh sách.
- **Thêm `registrationService.ts`:** Xử lý các request API quản lý đợt và cấu hình đợt.
- **Thêm `registrations.ts`:** Định nghĩa TypeScript types và dữ liệu mặc định của Wizard.
- **Thêm `uiHelpers.ts`:** Xử lý hiển thị trạng thái, thông báo lỗi và các giá trị giao diện.
- **Chỉnh `AppRoutes.tsx`:** Bổ sung route quản lý đợt, cấu hình đợt và chuyển hướng URL cũ.
- **Chỉnh `AdminSidebar.tsx` / `AdminLayout.tsx`:** Bổ sung menu, sửa highlight và tiêu đề trang.
- **Chỉnh giao diện Registration:** Đồng bộ bố cục, bảng và các thành phần với trang Audit Log.

## Backend

- **Thêm `RegistrationsController.cs`:** Cung cấp API CRUD đợt, lấy/lưu cấu hình, kiểm tra hợp lệ, kích hoạt và kết thúc đợt.
- **Thêm `RegistrationService.cs`:** Xử lý nghiệp vụ quản lý đợt, cấu hình, transaction và khóa cấu hình.
- **Thêm `RegistrationWizardValidator.cs`:** Kiểm tra tính hợp lệ của các mốc thời gian, quy định, rubric, trọng số và hồ sơ.
- **Thêm DTO `CreateRegistrationRequest`, `UpdateRegistrationRequest`:** Nhận dữ liệu tạo và cập nhật đợt.
- **Thêm các DTO trong `Models/DTOs/Registrations`:** Phục vụ danh sách, chi tiết đợt, cấu hình Wizard và kết quả validation.
- **Thêm `LocalAdminAuthenticationHandler.cs`:** Hỗ trợ xác thực Admin khi kiểm thử trên môi trường Development.
- **Chỉnh `Program.cs`:** Đăng ký các service, cấu hình xác thực, endpoint chẩn đoán và sửa đường dẫn đọc `.env`.
- **Chỉnh `RegistrationRequests.cs`:** Sửa validation attribute của DTO dạng `record` để khắc phục HTTP 500 khi tạo/cập nhật đợt.

## Database

- **Bổ sung thuộc tính trong `DOTDANGKY`:** `NgayKichHoat`, `ThuTuKichHoat`, `DaXoa`, `DuLieuWizardNhap` để hỗ trợ kích hoạt, xóa mềm và lưu cấu hình chưa hoàn tất.
- **Bổ sung `ThoiGianBatDau` trong `MOCTHOIGIAN`:** Lưu thời điểm mở của các mốc nghiệp vụ.
- **Bổ sung `MaNghiemThu` trong `CAMDANGKY`:** Liên kết bản ghi cấm đăng ký với lần nghiệm thu.
- **Thêm migration `RegistrationGuardIndexes`:** Bổ sung 3 unique index để tránh trùng mốc thời gian, trùng bản ghi cấm và ngăn nhiều đợt cùng kích hoạt.
- **Cập nhật EF Core Entity Configuration:** Ánh xạ các thuộc tính và ràng buộc database phục vụ UC04.

## Script

- **Thêm `scripts/seed_registration_2022_2026.sql`:** Tạo dữ liệu thử nghiệm gồm 10 đợt nghiên cứu tương ứng 10 học kỳ từ năm 2022 đến 2026, kèm cấu hình và các mốc thời gian.

## Sửa lỗi và hoàn thiện

- Sửa lỗi HTTP 401 khi kiểm thử Admin trên localhost.
- Sửa lỗi backend không đọc được cấu hình `DB_HOST`.
- Sửa HTTP 500 do validation DTO không đúng.
- Sửa lỗi menu Cấu hình đợt highlight nhầm Danh sách đợt.
- Tách trang Danh sách đợt và Cấu hình đợt, tránh hiển thị danh sách trùng lặp.
- Chuẩn hóa URL cấu hình thành `/admin/round-config/:id`.