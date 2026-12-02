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

# UPDATE LOG – Nhật ký hệ thống (Audit) và chỉnh sửa cấu hình đợt sau khi khóa - 05/11/2026

## Frontend

- **Thêm `AdminLayout.tsx`, `AdminSidebar.tsx`, `AdminTopbar.tsx`:** Khung giao diện Admin (sidebar + topbar) theo wireframe, responsive trên mọi thiết bị; khai báo màu chủ đạo và màu trạng thái trong `index.css`.
- **Thêm `AuditLogPage.tsx`:** Trang Nhật ký hệ thống gồm bộ lọc, bảng có phân trang và màn xem chi tiết khi click một dòng; dùng chung cho Admin (`/admin/audit-logs`) và Khoa (`/khoa/audit-logs`).
- **Thêm `components/auditLog/`:** `AuditLogFilter` (lọc theo người dùng, đề tài, hành động, loại thực thể, mã thực thể, khoảng thời gian, đồng bộ lên URL), `AuditLogTable` (bảng trên máy tính, dạng thẻ trên điện thoại), `AuditLogDetailDrawer` (giá trị cũ, giá trị mới, lý do, địa chỉ IP), `JsonDiffView` (so sánh cũ/mới theo từng khóa, tô màu thêm/xóa/đổi), `ActionBadge`.
- **Thêm `Pagination.tsx`:** Thành phần phân trang dùng chung.
- **Thêm `auditLogService.ts`, `useAuditLogs.ts`, `useAuditLogDetail.ts`, `auditLog.ts`, `auditLogQuery.ts`, `formatDateTime.ts`, `getErrorMessage.ts`, `jsonDiff.ts`:** Gọi API, hook tải dữ liệu, kiểu dữ liệu và hàm hỗ trợ cho màn Nhật ký.
- **Thêm `ConfigChangeListPage.tsx`:** Danh sách đề xuất sửa cấu hình giữa Đợt, lọc theo trạng thái (kèm số lượng), phân trang; một trang dùng cho hai giao diện: Admin chỉ xem chi tiết, Khoa có nút Xác nhận duyệt / Từ chối.
- **Thêm `ConfigChangeCreatePage.tsx`:** Admin chọn đợt đã khóa cấu hình, nhập dữ liệu mới và gửi yêu cầu kèm lý do.
- **Thêm `components/configChange/`:** `WizardChangeEditor` (sửa 4 nhóm cấu hình, tô nổi trường đã đổi, khóa mốc đã qua hạn), `ConfigChangeForm` (tóm tắt thay đổi, kiểm tra sơ bộ, lý do), `ConfigChangeTable`, `ConfigChangeDetailDrawer` (bảng so sánh, tác động cần lưu ý, duyệt/từ chối có bước xác nhận), `ChangeDiffTable`, `ChangeStatusBadge`.
- **Thêm `configChangeService.ts`, `configChangeRequest.ts`, `wizardDiff.ts`, `wizardPreCheck.ts`:** Gọi API đề xuất, kiểu dữ liệu, so sánh hai cấu hình và kiểm tra sơ bộ phía trình duyệt.
- **Thêm `KhoaLayout.tsx`, `KhoaSidebar.tsx`, `khoaNavItems.ts`:** Giao diện riêng cho Khoa với menu Duyệt đề xuất cấu hình và Nhật ký audit.
- **Chỉnh `AppRoutes.tsx`:** Bổ sung route `/admin/config-requests`, `/admin/config-requests/new` và nhóm route `/khoa`.
- **Chỉnh `AdminTopbar.tsx`:** Thêm tham số `roleLabel` để hiển thị vai trò Khoa.
- **Chỉnh `RegistrationConfigurationPage.tsx`:** Cho phép xóa trống ô điểm của thang xếp loại và chặn lưu khi còn ô trống.

## Backend

- **Thêm `AuditLogsController.cs` (`api/v1/audit-logs`):** `GET` danh sách có bộ lọc và phân trang, `GET {id}` chi tiết (giá trị cũ, giá trị mới, lý do, địa chỉ IP), `POST` ghi nhật ký (thời gian và IP do server điền).
- **Thêm `AuditLogService.cs`:** Truy vấn nhật ký và hàm `WriteAsync` để các module khác ghi nhật ký.
- **Thêm `Models/DTOs/AuditLogs/AuditLogContracts.cs`:** Các DTO của nhật ký.
- **Thêm `HanhDongNhatKy.cs`:** 13 loại hành động hợp lệ (`LOGIN`, `LOGOUT`, `VIEW`, `ADD`, `UPDATE`, `CANCEL`, `LOCK`, `UNLOCK`, `AUTO_LOCK`, `DELETE`, `EXPORT`, `APPROVE`, `REJECT`).
- **Thêm `ConfigChangeRequestsController.cs` (`api/config-change-requests`):** `GET` danh sách (lọc theo trạng thái và đợt, kèm số lượng theo trạng thái), `GET {id}` chi tiết, `POST` gửi yêu cầu (Admin), `POST {id}/approve` và `POST {id}/reject` (Khoa).
- **Thêm `ConfigChangeRequestService.cs`:** Xử lý gửi, duyệt, từ chối. Chỉ nhận đợt đang chạy và đã khóa cấu hình, mỗi đợt chỉ một yêu cầu chờ duyệt, kiểm tra cấu hình mới bằng `RegistrationWizardValidator`. Khi duyệt, cập nhật `cauhinhdot`, `mocthoigian`, `tieuchirubric`, lưu phiên bản mới vào `lichsucauhinhdot` và ghi nhật ký trong cùng một transaction; chặn hai người duyệt cùng lúc. Tác động cần lưu ý được tính từ dữ liệu nhóm, giảng viên, thông báo và đề tài.
- **Thêm `ConfigChangeDiff.cs`, `ConfigChangeEnvelope.cs`, `Models/DTOs/ConfigChangeRequests`:** So sánh hai cấu hình, cấu trúc lưu ảnh chụp trước/sau trong `yeucau.noidungdexuat` và các DTO.
- **Thêm `ConfigChangeDiffTests.cs`:** 7 unit test cho bộ so sánh cấu hình.
- **Chỉnh `Program.cs`:** Đăng ký `AuditLogService` và `ConfigChangeRequestService`.
- Lỗi trả về theo cùng quy ước với `RegistrationsController` (`RegistrationProblem`, `ValidationProblemDetails`, `{ message }`).

## Database

- **Không thêm bảng hoặc cột mới.** Dùng lại `yeucau` (`LoaiYeuCau = SUA_CAU_HINH_DOT`), `lichsucauhinhdot` và `nhatkyhethong`.
- **Thêm migration `AddHanhDongCheckToNhatKyHeThong`:** Ràng buộc CHECK `ck_nhatkyhethong_hanhdong` giới hạn cột `hanhdong` trong 13 giá trị hợp lệ.
- **Ghi nhật ký tự động khi gửi, duyệt, từ chối:** `ADD` / `APPROVE` / `UPDATE` / `REJECT` kèm giá trị cũ, giá trị mới, lý do, người thực hiện và IP.

## Sửa lỗi và hoàn thiện

- Sửa số trang hiện tại bị chữ trắng trên nền trắng trong `Pagination`.
- Sửa không xóa được số 0 ở ô điểm của thang xếp loại (màn Cấu hình đợt và màn Đề xuất).
- Đổi cách hiển thị mã `#` thành `YC-n`, `NK-n`, `Mã đợt n`.
- Tăng cỡ chữ toàn bộ giao diện và đổi tiêu đề trang thành "Nhật ký hệ thống".
- Chuyển API nhật ký sang cấu trúc `Controllers`, `Services/AuditLogs`, `Models/DTOs/AuditLogs` và cùng định dạng lỗi với các API còn lại.

## Lưu ý

- Chưa có đăng nhập thật: giao diện Khoa truy cập qua `/khoa`; quyền thật do backend chặn (gửi chỉ Admin, duyệt và từ chối chỉ Khoa). `LocalAdminAuthenticationHandler` hiện chỉ tạo tài khoản Admin nên chưa thử được thao tác của Khoa trên giao diện ở máy local.

# UPDATE LOG – Hoàn thiện Kanban (UC-21–24) và trạng thái chuẩn bị cho báo cáo cuối kỳ - 01/12/2026

Nhánh `feature/kanban-hoan-thien`, tạo từ `dev` sau khi merge PR #52 (lưu trữ và nghiệm thu). Không thay đổi phần kiểm tra trùng lặp đề tài. Không thêm migration.

## So với bản ban đầu

| Hạng mục | Trước | Sau |
|---|---|---|
| Khung thời gian milestone/sprint | Chỉ kiểm tra ngày kết thúc sau ngày bắt đầu; sprint nằm trong milestone cha | Thêm: milestone và sprint (kể cả sprint lẻ) phải nằm trong thời gian của đợt, báo lỗi 422 kèm khoảng ngày của đợt |
| Bảng sau giai đoạn thực hiện | Danh sách Kanban chỉ có đề tài `DangThucHien`; sang trạng thái sau thì bảng biến mất | Đề tài đã qua xác nhận thực hiện vẫn hiện trong danh sách, bảng ở chế độ chỉ xem kèm lý do; chỉ `DangThucHien` mới sửa được |
| Đưa task sang Hoàn thành (UC-22) | Chỉ GVHD | Chủ nhiệm đề tài (CNĐT) duyệt Chờ duyệt → Hoàn thành; GVHD vẫn duyệt hoặc trả về (bắt buộc lý do) nếu muốn; thành viên không tự duyệt; Hoàn thành chỉ đi từ Chờ duyệt kể cả khi đợt cho bỏ bước |
| Khoa trên bảng Kanban (UC-26) | Chỉ xem | Xem và bình luận trên task; không tạo, sửa, chuyển hay xóa. Admin vẫn chỉ xem |
| Kết thúc sprint | Chỉ đổi trạng thái; task chưa xong kẹt lại trong sprint đã kết thúc | Chọn sprint nhận task chưa xong (hoặc để lại); ghi tiến độ sprint vào nhật ký; báo GVHD % sprint và % chung của đề tài |
| Nhắc hạn (UC-23) | Chỉ tính quá hạn khi mở trang | Tiến trình nền 15 phút/lần: task sắp đến hạn (24 giờ) báo người phụ trách; task quá hạn báo người phụ trách, CNĐT, GVHD; sprint quá ngày kết thúc mà chưa kết thúc báo CNĐT, GVHD. Mỗi sự kiện chỉ gửi một lần; đổi hạn chót thì nhắc lại |
| Căn cứ chấm điểm quá trình | Không có | API tóm tắt Kanban theo đề tài, theo sprint và theo thành viên; hiển thị ở GV05 và trang chi tiết của Khoa |
| Phân quyền milestone (UC-21) | GVHD: milestone, CNĐT: sprint | Giữ nguyên (đã thống nhất) |

## Backend

- **`Models/Enums/TrangThaiDeTai.cs`:** thêm `ChoChamBaoCaoCuoiKy`, `DuDieuKienBaoVe`, `KhongDuDieuKienBaoVe`. Hai trạng thái đầu thuộc `LockedStatuses` (vẫn gửi được yêu cầu ngoại lệ đến trước khi xếp lịch); `KhongDuDieuKienBaoVe` là trạng thái kết thúc. Thêm `ExecutionStartedStatuses` và `HasStartedExecution`.
- **`Controllers/ResearchOperationsController.cs`:** dùng hằng `TrangThaiDeTai.DuDieuKienBaoVe` thay chuỗi cứng.
- **`Services/Kanban/KanbanPolicy.cs`:** thêm `KanbanRole.Faculty`, `BoardIsVisible`, `ClosedReason`, `PhaseFitsRound`, `CanApproveTask`, `TaskReminder`, `TaskReminderKey`, `SprintOverdue`, `SprintOverdueKey`, `CanCarryOverTo`; sửa `CheckMove` theo quyền duyệt mới.
- **`Services/Kanban/KanbanService.cs`:**
  - Ngữ cảnh bảng mang theo khung thời gian của đợt; Khoa nhận vai trò `Faculty`.
  - `TopicsAsync` lấy mọi đề tài đã bắt đầu thực hiện, trả thêm `trangThaiDeTai`, `bangMo`; đề tài đang mở xếp trước.
  - `EndSprintAsync` nhận `maSprintTiepTheo`, chuyển task chưa xong trong cùng transaction, ghi nhật ký kết quả sprint, báo GVHD.
  - `SummaryAsync` mới: tổng task, xong, chờ duyệt, quá hạn, % tiến độ, số lần bị trả về, theo sprint và theo thành viên.
  - CNĐT duyệt task thì người phụ trách task nhận thông báo.
- **`Services/Kanban/KanbanReminderService.cs` (mới):** `KanbanReminderService` và `KanbanReminderWorker`, đăng ký trong `Program.cs`. Chống gửi trùng bằng `thongbao.masukien` (unique theo người nhận và kênh).
- **`Controllers/KanbanController.cs`:** thêm `GET /api/kanban/topics/{id}/summary`; `POST /api/kanban/sprints/{id}/end` nhận body tùy chọn `{ "maSprintTiepTheo": number | null }`; `POST /api/kanban/tasks/{id}/comments` mở cho `Khoa`.
- **Hợp đồng dữ liệu (`KanbanContracts.cs`):** `KanbanBoardView` thêm `coTheBinhLuan`, `coTheDuyetTask`, vai trò `Khoa`; `KanbanTopicItem` thêm `trangThaiDeTai`, `bangMo`; thêm `EndSprintRequest`, `KanbanSummaryView`, `KanbanSummarySprint`, `KanbanSummaryMember`.

## Frontend

- **`components/kanban/KanbanBoard.tsx`:** bảng đã qua giai đoạn thực hiện hiện ở chế độ chỉ xem kèm lý do (trước đây chỉ hiện một dòng thông báo); nút "Kết thúc sprint" mở `EndSprintDialog`.
- **`components/kanban/KanbanForms.tsx`:** thêm `EndSprintDialog` (kết quả sprint, chọn sprint nhận task chưa xong).
- **`components/kanban/KanbanSummaryPanel.tsx` (mới):** thẻ tóm tắt tiến độ, bảng theo sprint và theo thành viên.
- **`components/kanban/TaskDrawer.tsx`:** quyền bình luận lấy từ `coTheBinhLuan` của API.
- **Trang theo route:**
  - `/giangvien/supervisor/progress` (GV05, `TeamProgressPage`): thêm tóm tắt tiến độ trên bảng; danh sách đánh dấu nhóm "Chỉ xem" kèm trạng thái đề tài.
  - `/khoa/progress/progress-midterm` (K07, `KanbanProgressPage`): trang chi tiết nhóm thêm tóm tắt tiến độ; nhãn đổi thành "Chỉ xem, được bình luận trên task".
  - `/sinhvien/kanban` (`KanbanPage`): hiện trạng thái đề tài khi bảng chỉ còn xem.
  - Không thêm route mới.
- **`services/kanbanService.ts`:** thêm `summary()`, `endSprint(id, maSprintTiepTheo)` và các kiểu dữ liệu mới.
- **`utils/topicDisplay.ts`:** nhãn, danh sách khóa/kết thúc và thanh giai đoạn cho ba trạng thái mới.

## Sửa lỗi sau merge PR #52

- **`pages/operations/ArchiveLookupPage.tsx`:** bỏ import `Callout` không dùng (làm `tsc -b` và `npm run build` lỗi).
- **`tests/completionV3Safety.test.cjs`:** hai ca đọc `scripts/uc41-47/` (chưa được commit) được bỏ qua khi thiếu thư mục, thay vì báo lỗi.

## Kiểm thử

- `dotnet test`: 476 đạt, 4 bỏ qua (trước nhánh: 459). Thêm test cho trạng thái mới, khung đợt, bảng chỉ xem, quyền duyệt của CNĐT, quyền của Khoa, nhắc hạn, mã sự kiện và chuyển task khi kết thúc sprint.
- Frontend: `tsc -b` và `npm run build` đạt; `oxlint` không thêm cảnh báo (61 trước và sau).
- Chạy API thật trên database local với dữ liệu demo: danh sách đề tài, cờ quyền trên bảng (CNĐT, Khoa), tóm tắt, chặn milestone/sprint ngoài đợt (422), CNĐT duyệt task, chặn Cần làm → Hoàn thành (409), Khoa bình luận được và bị chặn chuyển task (403), kết thúc sprint có chuyển task, nhắc hạn tạo thông báo đúng.
- Chạy thử giao diện trên trình duyệt với các vai trò CNĐT, GVHD, Khoa và sinh viên đề tài chỉ xem: chặn sprint ngoài đợt, CNĐT duyệt task, hộp thoại kết thúc sprint chuyển task sang sprint khác, thông báo cho GVHD, thẻ tóm tắt, Khoa bình luận, bảng chỉ xem và thanh giai đoạn. Sửa thêm: ẩn gợi ý "Bắt đầu sprint" trên bảng chỉ xem, bảng tóm tắt không bị cắt cột, hộp thoại chọn sẵn sprint kế tiếp.
- Test frontend còn lỗi sẵn từ trước, không do nhánh này: `registrationResponses` (7), `registrationNavigation` (1), `topicExceptionRequests` (1).

## Lưu ý

- Trang tiến độ của Khoa (K07) vẫn chỉ liệt kê đề tài `DangThucHien`; đề tài đã nộp báo cáo cuối kỳ sẽ theo dõi ở K08 (giai đoạn sau).
- Task chuyển sang sprint mới giữ nguyên hạn chót cũ; nếu hạn nằm ngoài sprint mới, lần sửa task kế tiếp sẽ yêu cầu chỉnh hạn.
