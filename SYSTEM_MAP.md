# Bản đồ hệ thống, mã nguồn và dữ liệu — NCKH Management

Ngày rà soát: 08/12/2026. Phạm vi: repo NCKH Management; trọng tâm là SPA React, ASP.NET Core Web API, PostgreSQL/EF Core, nghiệp vụ nghiên cứu khoa học, file storage, migrations, tests và scripts. Bản đồ được dựng từ source/configuration trong repo; không kết nối hoặc introspect database đang chạy.

## 1. Tổng quan kiến trúc

NCKH Management là ứng dụng web quản lý quy trình nghiên cứu khoa học theo vai trò. Repo có một frontend React SPA, một backend ASP.NET Core Web API và một PostgreSQL chạy qua Docker Compose. Backend dùng EF Core/Npgsql để truy cập DB, JWT để xác thực, MinIO theo S3 API để lưu file và Gotenberg để chuyển tài liệu DOCX sang PDF.

| Thành phần | Thư mục | Vai trò | Cổng local thường dùng |
|---|---|---|---|
| Frontend | `frontend/` | SPA React 19 + TypeScript, trang và route theo vai trò Admin, Khoa, Giảng viên, Sinh viên. | 5173 |
| Backend API | `backend/NckhManagement.Api/` | ASP.NET Core Web API .NET 9; controllers, services, EF entities/configurations, JWT, background workers. | 5000 |
| Database | `backend/docker-compose.yml` | PostgreSQL 17 Alpine, volume bền vững `nckh_pgdata`; container `nckh-postgres`. | Host mặc định 5432, cấu hình mẫu 5434 |
| Object storage | `backend/docker-compose.yml` | MinIO, tương thích S3; lưu tệp đề cương, báo cáo, chứng từ. | 9000 API, 9001 console |
| Document converter | `backend/docker-compose.yml` | Gotenberg chuyển đổi tài liệu theo HTTP từ backend. | 3000 |
| API tests | `backend/NckhManagement.Api.Tests/` | Kiểm tra policy, validator, thuật toán, service-support và quy tắc miền. | — |
| Frontend tests | `frontend/tests/` | Kiểm tra một số workflow điều hướng, đăng ký, scoring và UI contracts bằng Node test files. | — |
| SQL/Python scripts | `scripts/`, `backend/scripts/` | Seed/reset, dữ liệu demo, tiện ích và kiểm tra vận hành. Một số script xóa dữ liệu; cần đọc hướng dẫn trước khi chạy. | — |

### Luồng request chính

```text
Browser
  → React Router route + ProtectedRoute / role layout
  → frontend/src/services/* (Axios, Bearer JWT)
  → ASP.NET Core middleware (CORS, authentication, authorization, guards)
  → Controllers (HTTP contract)
  → Services (workflow, policy, permissions, side effects)
  → AppDbContext + Data/Configurations (EF Core/Npgsql)
  → PostgreSQL (schema do EF Core migrations quản lý)
  → JSON / tài liệu / trạng thái về SPA
```

Luồng file đi qua các service trong `Services/Files/`: API kiểm tra quyền/nghiệp vụ, đọc hoặc ghi object qua MinIO/S3, và có thể gọi Gotenberg khi cần chuyển đổi. Một số service chạy nền cho completion, nhắc Kanban và nhắc báo cáo cuối kỳ. Đây không phải microservice architecture: API và các worker nằm trong cùng project ASP.NET Core.

## 2. Cấu trúc repo cấp cao

| Đường dẫn | Nội dung |
|---|---|
| `backend/NckhManagement.Api/` | Ứng dụng Web API: `Controllers/`, `Services/`, `Models/`, `Data/`, `Security/`, `Helpers/`, `Migrations/`, `Program.cs`. |
| `backend/NckhManagement.Api.Tests/` | Unit/policy tests phân theo domain như Budget, Completion, DefenseScheduling, DuplicateChecks, FinalReport, Kanban, Midterm và Outlines. |
| `backend/docker-compose.yml` | PostgreSQL, MinIO, Gotenberg và named volumes local. |
| `backend/.env.example` | Mẫu cấu hình dùng cho Compose và API; `.env` local không được commit. |
| `frontend/src/` | `pages/`, `components/`, `layouts/`, `routes/`, `services/`, `hooks/`, `types/`, `utils/`, `styles/`, `assets/`. |
| `frontend/public/` | Tài nguyên tĩnh. |
| `frontend/tests/` | Các test workflow/component/API wiring bằng Node test runner; xem `frontend/package.json` để biết script đã khai báo. |
| `scripts/*.sql` | Các bộ seed và thao tác dữ liệu thủ công theo scenario. Không thay thế migrations. |
| `scripts/demo/` | Công cụ Python điều khiển demo qua API; README mô tả điều kiện, backup và trình tự chạy. |
| `scripts/demo_reset_2022_2026/` | Bộ clean/seed lịch sử theo giai đoạn 2022–2026; chỉ dành cho local/test. `00_clean_all.sql` xóa dữ liệu nghiệp vụ trong schema `public`. |
| `README.md` | Cài đặt, khởi chạy, biến môi trường và lệnh thường dùng. |
| `backend/backend-guide.md`, `frontend/frontend-guide.md` | Quy ước code, cấu trúc, migrations và môi trường cho từng phần. |
| `UPDATELOG.md` | Nhật ký thay đổi; không phải nguồn schema có thẩm quyền. |

`bin/`, `obj/`, `frontend/node_modules/` và `frontend/dist/` là đầu ra/phụ thuộc sinh tự động, không phải mã nguồn cần chỉnh sửa. Repo hiện không khai báo pipeline CI trong root manifest/README đã rà soát; không nên giả định có kiểm tra CI bắt buộc nếu chưa xác minh cấu hình GitHub bên ngoài.

## 3. Frontend — cấu trúc, vai trò và chức năng

### Cấu trúc mã nguồn

| Folder/file | Trách nhiệm |
|---|---|
| `src/main.tsx`, `src/App.tsx` | Bootstrap ứng dụng React và root component. |
| `src/routes/AppRoutes.tsx` | Khai báo route và lồng route theo vai trò; `ProtectedRoute` bảo vệ route yêu cầu đăng nhập/vai trò. |
| `src/routes/menuRoutes.tsx`, `src/routes/notificationRoutes.tsx`, `src/routes/paths.ts` | Tạo route từ menu, route thông báo/tài khoản và đường dẫn dùng chung. |
| `src/layouts/` | Layout theo vai trò hiện tại và layout role-specific. |
| `src/components/layout/NavItems.ts` | Menu/sidebar cho Admin, Khoa, Giảng viên và Sinh viên; menu code thể hiện các nhóm use case. |
| `src/pages/` | Màn hình nghiệp vụ; phần lớn gom theo domain hoặc vai trò. |
| `src/components/` | UI tái sử dụng, gồm audit, config change, báo cáo, Kanban, thông báo, outline và topic. |
| `src/services/` | Axios API client và các service gọi endpoint theo nghiệp vụ. |
| `src/hooks/` | Hook cho auth, health, audit, duplicate checking và notifications. |
| `src/types/`, `src/utils/`, `src/styles/` | DTO/UI types, format/label/auth helpers, CSS toàn cục và thông báo. |

`services/api.ts` gắn Bearer token vào request. Khi nhận 401 (trừ login), nó xóa auth state và điều hướng về login; lỗi mạng hoặc 503 hiện toast dùng chung. API base URL lấy từ `VITE_API_BASE_URL`, mặc định development là `http://localhost:5000/api` và production là `/api`.

### Các không gian route theo vai trò

| Prefix | Người dùng/chức năng |
|---|---|
| `/login`, `/change-password`, `/403` | Đăng nhập, đổi mật khẩu bắt buộc, trang không đủ quyền. |
| `/admin/**` | Dashboard; tài khoản; gán vai trò nghiệp vụ; cấu hình đợt; định mức kinh phí; yêu cầu thay đổi cấu hình; audit; theo dõi nhóm/GVHD; tra cứu/lưu trữ; cấu hình thông báo. |
| `/khoa/**` | Dashboard; duyệt đề tài/đề cương/ngoại lệ; gán phản biện; giám sát tiến độ và điều kiện bảo vệ; hội đồng/phòng/lịch; công bố điểm/phúc khảo; nghiệm thu/lưu trữ; ngân sách; cấu hình đợt. |
| `/giangvien/**` | Dashboard; đề tài GV đăng; duyệt nhóm/đề xuất; kiểm tra/phản biện đề cương; xác nhận thực hiện; theo dõi tiến độ; duyệt giữa kỳ; chấm quá trình/cuối kỳ; hội đồng; phúc khảo; lịch rảnh; kinh phí và archive. |
| `/sinhvien/**` | Dashboard; nhóm/lời mời; chọn đề tài GV đăng hoặc đề xuất; nộp đề cương; Kanban; kinh phí; báo cáo giữa kỳ/cuối kỳ; kết quả bảo vệ; chỉnh sửa sau bảo vệ; phúc khảo; ngoại lệ; hồ sơ/archive. |
| `/profile`, `/notifications`, `/topics/:topicId` | Màn hình dùng chung có yêu cầu đăng nhập; topic detail chia sẻ giữa các vai trò. |

Route inventory trên là phân nhóm chức năng; route thực tế có thể redirect hoặc được tạo từ menu. Đọc `AppRoutes.tsx` và `menuRoutes.tsx` trước khi thay đổi URL hoặc quyền hiển thị. Quyền ở UI không thay thế kiểm tra quyền phía API.

### Luồng nghiệp vụ tiêu biểu

1. Admin cấu hình đợt nghiên cứu, thời hạn/mốc, rubric và định mức kinh phí.
2. Sinh viên tạo nhóm, mời thành viên và đăng ký đề tài GV đăng hoặc gửi đề xuất; GVHD và Khoa xử lý theo trạng thái.
3. Nhóm nộp đề cương; GVHD đánh giá, Khoa phân công phản biện và xác nhận trước khi bắt đầu thực hiện.
4. Nhóm theo dõi Kanban, nộp báo cáo giữa kỳ/cuối kỳ, tài liệu và sản phẩm; GVHD/GVPB/Khoa duyệt/chấm theo workflow.
5. Khoa kiểm tra điều kiện, lập hội đồng/phòng/khung giờ, xếp lịch; hội đồng nhập/chốt điểm; kết quả có thể phát sinh chỉnh sửa sau bảo vệ hoặc phúc khảo.
6. Hoàn tất nghiệm thu, đầu ra và hồ sơ lưu trữ; có audit, thông báo và báo cáo theo quyền.

## 4. Backend — controllers, services và vai trò

Backend hiện là một ASP.NET Core Web API project, không phải bộ ba project API/domain/infrastructure tách riêng. Mẫu phổ biến: `Controller → Service/Policy → AppDbContext`; một số logic thuần được tách thành policy/helper để test độc lập.

| Folder/file | Trách nhiệm |
|---|---|
| `Controllers/` | HTTP entry points, route, request/response và gắn authorization. Endpoint là các route `/api/**`; nhiều controller được chia theo nghiệp vụ. |
| `Services/` | Quy tắc miền, chuyển trạng thái, nghiệp vụ duyệt, điều phối truy vấn và side effects; phần lớn domain có folder riêng. |
| `Models/Entities/` | Entity EF Core và quan hệ dữ liệu. |
| `Models/DTOs/` | Hợp đồng request/response; DTO được nhóm theo domain (auth, audit, budget, registrations, topics, scheduling, notifications...). |
| `Models/Enums/` | Vai trò, trạng thái và loại nghiệp vụ. Enum lưu chuỗi khi mapping cấu hình yêu cầu. |
| `Data/AppDbContext.cs` | Tập hợp DbSet; tự nạp mọi `IEntityTypeConfiguration` trong assembly. |
| `Data/Configurations/` | Ánh xạ bảng/cột, constraint, index, precision, enum conversion và delete behavior. Đây là nguồn mapping entity → PostgreSQL. |
| `Migrations/` | EF Core migrations và `AppDbContextModelSnapshot.cs`; nguồn thay đổi schema do ứng dụng quản lý. |
| `Security/` | JWT settings/token service, authentication setup và local Development Admin adapter. |
| `Helpers/` | Connection string resolution, password helpers và các hàm cross-cutting khác. |
| `Services/Files/` | S3/MinIO file storage, options và converter DOCX/PDF. |
| `Services/Notifications/`, `Services/Completion/`, `Services/Kanban/`, `Services/FinalReport/` | Thông báo và một số worker nhắc việc/chạy nền được đăng ký tại `Program.cs`. |

### Nhóm API theo controller/prefix

| API prefix / controller | Nhóm endpoint |
|---|---|
| `/api/auth`, `/api/profile`, `/api/admin/accounts`, `/api/admin/business-assignments` | Login, logout, đổi mật khẩu, profile, tài khoản và gán vai trò. |
| `/api/dashboard` | Dashboard theo người dùng/role. |
| `/api/registrations` | Danh sách và cấu hình đợt, validate/activate/close, deadlines và rubric. |
| `/api/topics`, `/api/groups`, `/api/students`, `/api/topic-proposals`, `/api/faculty/topic-approvals` | Danh mục/đề xuất đề tài, nhóm, thành viên, đăng ký, duyệt Khoa và lịch sử phiên bản. Một số controller cùng route prefix nên xác định method/controller cụ thể trước khi sửa contract. |
| `/api/topic-exception-requests`, `/api/config-change-requests` | Yêu cầu ngoại lệ/hạn chế và đề xuất sửa cấu hình giữa đợt. |
| `/api/outlines`, `/api/midterm`, `/api/kanban`, `/api/final-reports` | Đề cương, tiến độ thực hiện, báo cáo giữa kỳ/cuối kỳ, file, review và grading. |
| `/api/budget` | Cấu hình định mức, dự toán, hạng mục, chi phí, duyệt và export PDF. |
| `/api/research-operations/**` | Danh sách đợt/tiến độ, điều kiện nghiệm thu-bảo vệ, phòng, hội đồng, lịch và yêu cầu đổi lịch. |
| `/api/defense-results`, `/api/appeals` | Chấm/chốt/công bố điểm, biên bản, chỉnh sửa sau bảo vệ, kết quả và phúc khảo. |
| `/api/completion/**` | Workflow hoàn thành, nghiệm thu, archive, xuất dữ liệu/tài liệu và ban/hạn chế đăng ký. |
| `/api/v1/audit-logs`, `/api/notifications/**` | Nhật ký audit, inbox/unread, templates, preview và gửi thông báo. |
| `/api/v1/duplicate-checks` | Phân tích trùng lặp đề tài/phiên bản. |
| `/api/health/db`, `/api/health/schema`, `/api/health/registration-auth` | Health và diagnostics; các endpoint schema/auth diagnostic chỉ có ở Development, endpoint auth diagnostic giới hạn loopback. |

Đây là inventory ở mức nhóm, không phải OpenAPI contract hoàn chỉnh. Kiểm tra attribute route, HTTP verb, authorization và DTO ngay trong controller/service trước khi tích hợp hoặc thay đổi API.

### Xác thực và middleware

- JWT Bearer là cơ chế đăng nhập client/API; frontend lưu auth state ở browser và gửi token trong `Authorization`.
- Vai trò hệ thống gồm `SinhVien`, `GiangVien`, `Khoa`, `Admin`; nhiều use case còn cần kiểm tra quan hệ cụ thể (nhóm, GVHD, phản biện, Khoa, hội đồng), không chỉ role chung.
- `Program.cs` đăng ký CORS theo `CORS_ALLOWED_ORIGINS`, authentication/authorization, DbContext, services và hosted workers.
- Nếu JWT claim yêu cầu đổi mật khẩu, middleware chặn API nghiệp vụ bằng 403, chỉ cho phép đổi mật khẩu và logout.
- Cơ chế Local Admin/Development identity là tiện ích phát triển có điều kiện; không xem là SSO hoặc cách xác thực production.
- DB schema readiness cho registration và OpenAPI được bật có điều kiện trong Development; middleware không tự chạy migration.

## 5. Database — entity groups và quan hệ miền

Database là PostgreSQL 17. `AppDbContext` khai báo 42 DbSet/nhóm entity ứng dụng; cấu hình chi tiết nằm ở 39 file trong `Data/Configurations/`. Tên bảng/cột thường là chữ thường không dấu; tên entity C# tiếng Việt. Entity/DbSet không phải lúc nào cũng thể hiện đầy đủ mọi index, check constraint, foreign key hoặc default—hãy kiểm tra configuration và migration.

### Bản đồ bảng theo domain

| Domain | Entity/table PostgreSQL tiêu biểu | Vai trò |
|---|---|---|
| Tài khoản và đợt | `NguoiDung` → `nguoidung`; `DotDangKy` → `dotdangky`; `MocThoiGian` → `mocthoigian`; `TieuChiRubric` → `tieuchirubric`; `CauHinhDot` → `cauhinhdot`; `LichSuCauHinhDot` → `lichsucauhinhdot`; `PhienDangNhap` → `phiendangnhap`; `CamDangKy` → `camdangky`. | Người dùng/role, chu kỳ nghiên cứu, thời hạn, cấu hình, phiên đăng nhập và hạn chế đăng ký. |
| Đề tài và nhóm | `DeTai` → `detai`; `PhienBanDeTai` → `phienbandetai`; `NhomSinhVien` → `nhomsinhvien`; `ThanhVienNhom` → `thanhviennhom`; `YeuCau` → `yeucau`; `VaiTroGiangVien` → `vaitrogiangvien`. | Đề tài theo đợt, lịch sử đề xuất, nhóm/thành viên/lời mời, yêu cầu thay đổi và assignment vai trò giảng viên. |
| Đề cương/báo cáo/tài liệu | `TaiLieu` → `tailieu`; `PhanBienTaiLieu` → `phanbientailieu`; `GiaiDoan` → `giaidoan`; `NghiemThu` → `nghiemthu`; `SanPhamDauRa` → `sanphamdaura`. | Versioned documents, phản biện, tiến độ/giai đoạn, nghiệm thu và sản phẩm. Kiểm tra model/config vì thông tin file và metadata có thể nằm ở các entity liên quan. |
| Kanban | `CongViec` → `congviec`; `BinhLuan` → `binhluan`. | Công việc và trao đổi gắn với thực hiện đề tài; hierarchy/state được mở rộng qua các migrations Kanban. |
| Bảo vệ và điểm | `HoiDong` → `hoidong`; `ThanhVienHoiDong` → `thanhvienhoidong`; `LichBaoVe` → `lichbaove`; `LichRanhGiangVien` → `lichranhgiangvien`; `PhongBaoVe` → `phongbaove`; `KhungPhongBaoVe` → `khungphongbaove`; `DiemDanhGia` → `diemdanhgia`; `ChiTietDiem` → `chitietdiem`; `TongHopDiem` → `tonghopdiem`; `PhucKhao` → `phuckhao`. | Hội đồng, thành viên, lịch/phòng, rubric/chấm điểm, tổng hợp/công bố và phúc khảo. |
| Archive và đầu ra | `ChiMucLuuTru` → `chimucluutru`; `HoSoLuuTru` → `hosoluutru`; `ChiTietHoSoLuuTru` → `chitiethosoluutru`; `ChungNhan` → `chungnhan`. | Chỉ mục tìm kiếm hồ sơ, hồ sơ/chi tiết, chứng nhận và dữ liệu hoàn thành. |
| Audit/thông báo | `NhatKyHeThong` → `nhatkyhethong`; `ThongBao` → `thongbao`; `MauThongBao` → `mauthongbao`. | Audit trail, thông báo người dùng, mẫu và quy trình gửi. |
| Kinh phí | `CauHinhKinhPhiDot` → `cauhinhkinhphidot`; `DuToanKinhPhi` → `dutoankinhphi`; `HangMucDuToan` → `hangmucdutoan`; `KhoanChiKinhPhi` → `khoanchikinhphi`. | Định mức mỗi đợt, phiên bản dự toán, các hạng mục, khoản chi/tạm ứng/thanh toán/hoàn ứng và phê duyệt. |

> Bảng trên là bản đồ domain, không phải data dictionary từng cột. Ví dụ, `NguoiDungConfiguration` ánh xạ PK `manguoidung`, mã số/email duy nhất, hash mật khẩu và enum role thành chuỗi; `DeTaiConfiguration` ánh xạ khóa đợt/người tạo, status, điểm, lưu trữ/hủy và các check/index. Các cấu hình tài chính kiểm tra số tiền, tỷ lệ tạm ứng và trạng thái. Xem file configuration tương ứng để biết chính xác kiểu/cột/constraint.

### Quan hệ và invariant đáng chú ý

- `dotdangky` là trục thời gian/cấu hình; đề tài gắn với đợt và người tạo. Không xóa/sửa đợt đã có dữ liệu mà không xem FK/delete behavior.
- `detai` liên kết nhóm, creator, GVHD, trạng thái và các phiên bản/tài liệu/workflow; trạng thái được chuẩn hóa qua các migrations lifecycle. Không tự suy ra state hợp lệ chỉ từ nhãn trên UI.
- Group, membership, invitations/requests và role assignment quyết định actor nào được thao tác trên một đề tài; luôn truy theo service policy và authorization.
- Điểm/biên bản/lịch bảo vệ liên quan hội đồng, thành viên, phòng và trạng thái đề tài. Xếp lịch tạo các chuyển trạng thái tiếp theo.
- Tài liệu lưu trữ có metadata DB và object storage riêng; reset DB không đảm bảo xóa object ở MinIO.
- Trạng thái DB phần lớn được lưu chuỗi; CHECK constraints/EF configuration định nghĩa tập giá trị hợp lệ cho các domain có validation ở DB.
- Tiền kinh phí dùng `numeric` với precision đã cấu hình; không chuyển sang kiểu floating-point khi thêm logic tính toán.

## 6. EF Core migrations và thay đổi schema

Migration hiện có từ `20261102065957_InitialCreate` đến `20261206130204_AddForcePasswordChange` (29 migration chính, không tính file Designer/snapshot). Những nhóm thay đổi lớn đã quan sát:

| Giai đoạn migration | Nội dung |
|---|---|
| 02/11/2026 | Schema ban đầu; thêm yêu cầu và lịch sử cấu hình đợt. |
| 04–08/11/2026 | Ràng buộc audit/registration, notification, login session và khóa tài khoản. |
| 11–15/11/2026 | Duyệt/hủy đề tài, chuyển vòng đời và hợp nhất trạng thái topic. |
| 16–17/11/2026 | Hỗ trợ đề cương, xác nhận thực hiện, cấu trúc Kanban và bước review giữa kỳ. |
| 21–28/11/2026 | Lịch rảnh, điểm chi tiết/tổng hợp, nghiệm thu/archive, phúc khảo, phòng/lịch hội đồng và chỉ mục kỹ thuật archive. |
| 02–06/12/2026 | Review báo cáo cuối kỳ, audit xóa lịch nháp, backfill trạng thái lịch bảo vệ, quản lý kinh phí và đổi mật khẩu bắt buộc. |

Quy trình local theo README/backend guide:

```powershell
cd backend\NckhManagement.Api
dotnet ef migrations add TenMigration
dotnet ef database update
```

Trước khi commit migration: kiểm tra cả file migration, Designer và model snapshot; xác nhận mapping Entity/Configuration khớp; chạy test/build; không sửa/xóa migration đã chia sẻ hoặc đã được áp dụng. SQL seed không được xem là schema migration và không tự tạo lịch sử trong `__EFMigrationsHistory`.

## 7. Scripts, seed data và thao tác database

| Bộ công cụ | Mục tiêu | Lưu ý |
|---|---|---|
| `scripts/seed_*.sql` | Dữ liệu demo theo từng use case (tài khoản, đề tài, registration, trạng thái workflow, cuối kỳ). | Các script có thể phụ thuộc lẫn nhau; đọc SQL trước khi chạy và kiểm tra DB target. Không xem là fixture tự động an toàn. |
| `scripts/demo/` | Sao lưu/dựng DB demo và chạy kịch bản workflow qua API thật. | README yêu cầu local/test, Docker, .NET/EF CLI/Python; reset có bước backup nhưng vẫn phá hủy DB đích. Đọc hướng dẫn đầy đủ trước khi thực thi. |
| `scripts/demo_reset_2022_2026/00_clean_all.sql` | Xóa dữ liệu các bảng ứng dụng schema `public`, kể cả tài khoản, nhưng giữ schema và `__EFMigrationsHistory`. | Chỉ chạy local/test. Yêu cầu psql variable xác nhận chính xác `confirm_full_reset=ERASE_ALL_APP_DATA`; không đưa lệnh này vào production runbook. |
| `scripts/demo_reset_2022_2026/01_seed_accounts_rounds.sql` | Tạo nhóm account demo và các đợt 2022–2026; đợt mới nhất chỉ có cấu hình. | Chạy sau clean; chỉ trong DB local/test. |
| `scripts/demo_reset_2022_2026/02_seed_historical_projects.sql` | Tạo nhóm/đề tài và dữ liệu lịch sử cho các đợt đã kết thúc. | Chạy sau seed account/round. |
| `backend/scripts/seed-notification-demo.sql` | Dữ liệu mẫu riêng cho notifications. | Xác minh schema và DB target trước khi chạy. |

Khi dùng bộ reset lịch sử: chạy theo thứ tự `00_clean_all.sql` → `01_seed_accounts_rounds.sql` → `02_seed_historical_projects.sql`. Thực hiện từ PowerShell tại repo root; hướng dẫn câu lệnh đầy đủ nằm trong `scripts/demo_reset_2022_2026/scripts.txt`. Không chạy clean script trên production hoặc DB dùng chung. Trước khi chạy bất kỳ SQL nào, kiểm tra hostname/container/database thực tế; tên container đơn thuần không chứng minh đây là môi trường an toàn.

## 8. File storage và xử lý tài liệu

- Backend cấu hình `IFileStorage` bằng implementation S3 (`S3FileStorage`); local Compose cung cấp MinIO, endpoint mặc định mẫu là `http://localhost:9000`.
- Bucket mặc định trong `.env.example` là `nckh-files`; credentials MinIO phải được cấu hình trong `.env` local, không ghi vào tài liệu hoặc `VITE_*`.
- Tài liệu converter là dependency HTTP riêng (`GotenbergDocumentConverter`) với timeout cấu hình; Compose publish cổng 3000.
- Endpoint download/upload thường kiểm tra quyền trong controller/service trước khi truy xuất file. DB giữ metadata/quan hệ; binary lưu ngoài PostgreSQL.
- Backup/clean database không đồng nghĩa đã backup/xóa MinIO. Kiểm tra riêng named volume `nckh_miniodata`, bucket và retention trước mọi thao tác dữ liệu.
- Một số seed/demo dùng bucket khác với bucket mặc định; không kết luận file của kịch bản demo sẽ bị dọn cùng database.

## 9. Build, chạy local và kiểm thử

### Khởi chạy local

README mô tả thứ tự: cấu hình env → PostgreSQL/MinIO/Gotenberg → API → frontend.

```powershell
Copy-Item backend\.env.example backend\.env
Copy-Item frontend\.env.example frontend\.env
Set-Location backend
docker compose up -d
Set-Location NckhManagement.Api
dotnet run
```

Ở terminal khác:

```powershell
Set-Location frontend
npm ci
npm run dev
```

API mặc định tại `http://localhost:5000`, Vite tại `http://localhost:5173`. Kiểm tra DB bằng `http://localhost:5000/api/health/db`. CORS origin phải khớp frontend; đổi cổng/domain cần cập nhật `CORS_ALLOWED_ORIGINS` và khởi động lại API.

### Lệnh khai báo trong manifest

| Mục đích | Lệnh |
|---|---|
| Frontend dev/build/lint/preview | `npm --prefix frontend run dev`, `npm --prefix frontend run build`, `npm --prefix frontend run lint`, `npm --prefix frontend run preview` |
| API dev/build/test | `dotnet run --project backend/NckhManagement.Api`, `dotnet build backend/NckhManagement.Api`, `dotnet test backend/NckhManagement.Api.Tests` |
| EF update | `dotnet ef database update --project backend/NckhManagement.Api --startup-project backend/NckhManagement.Api` |
| Frontend targeted workflow test | `npm --prefix frontend run test:registrations` |

Frontend build chạy TypeScript project build rồi Vite; lint dùng Oxlint. Các file test ở `frontend/tests/` nhiều hơn scripts test được công khai trong `frontend/package.json`, nên không giả định `npm test` sẽ chạy toàn bộ. Backend tests dùng .NET test project. Build/test không cần database thật trừ test cụ thể có integration dependency.

## 10. Environment và secrets

| Vị trí/tên biến | Ý nghĩa |
|---|---|
| `backend/.env` | Env local được API nạp bằng DotNetEnv và Compose dùng cho Postgres/MinIO. Không commit. |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_PORT` | Tạo database/container và publish cổng PostgreSQL. |
| `DB_HOST` | Host DB từ API; `localhost` khi API chạy ngoài Compose, service/container hostname khi API nằm trong network Compose. |
| `ASPNETCORE_ENVIRONMENT`, `ASPNETCORE_URLS`, `CORS_ALLOWED_ORIGINS` | Runtime environment, bind URL và allowlist frontend origins. |
| `Jwt__Issuer`, `Jwt__Audience`, `Jwt__SigningKey`, `Jwt__AccessTokenMinutes` | JWT issuer/audience/signing key/TTL. Signing key production cần đủ mạnh; development key ngẫu nhiên có thể làm token mất hiệu lực khi restart. |
| `Storage__Endpoint`, `Storage__AccessKey`, `Storage__SecretKey`, `Storage__Bucket` | S3/MinIO connection và bucket. |
| `Converter__Url`, `Converter__TimeoutSeconds` | Gotenberg URL và timeout cấu hình. |
| `frontend/.env` → `VITE_API_BASE_URL` | API URL phía browser. Mọi `VITE_*` được bundle công khai; không chứa token, password hay connection string. |

`.env.example` chứa placeholder, không phải cấu hình production. Không chép secret thật vào file này hoặc tài liệu. API yêu cầu JWT signing key phù hợp ngoài Development. Thay đổi credentials PostgreSQL sau lần khởi tạo volume không tự đổi credentials của cluster hiện có; cần theo quy trình DB riêng, không dùng `docker compose down -v` nếu còn dữ liệu cần giữ.

## 11. Điểm cần kiểm tra và giới hạn của bản đồ

1. Bản đồ dựa trên code/migrations trong checkout; không xác nhận schema của database local/remote đang chạy hay migrations đã được deploy.
2. Không liệt kê mọi cột, FK, index, default, trigger hoặc authorization rule. `Data/Configurations/` và migrations là nguồn chính xác cho schema; service/controller là nguồn nghiệp vụ.
3. Tên route/màn hình và menu không đảm bảo endpoint tương ứng đã mở cho mọi role. Backend authorization và resource ownership mới là quyết định cuối.
4. Trạng thái đề tài, đề cương, tài liệu, chấm điểm, lịch, nghiệm thu và kinh phí trải qua nhiều migration; phải đọc transition/policy hiện hành, không suy ra từ một seed hoặc enum đơn.
5. Dữ liệu demo và seed lịch sử không đại diện production. Một số script có tác dụng xóa hoặc thay dữ liệu; không chạy trên production, staging dùng chung hay DB chưa xác định rõ đích.
6. File object ở MinIO có vòng đời độc lập với PostgreSQL; backup/restore phải phối hợp cả DB lẫn volume/bucket.
7. Local Development Admin/notification identity và diagnostics là công cụ local; không bật/đưa nguyên cấu hình sang production.
8. Chưa xác minh deployment topology, secrets manager, CI bắt buộc, backup schedule hoặc production storage từ code đã rà soát; kiểm tra tài liệu vận hành của môi trường trước khi thay đổi.

## 12. Cách dùng file này khi bắt đầu công việc

1. Xác định vai trò và route trong `frontend/src/routes/AppRoutes.tsx`; xem menu/use case tương ứng trong `frontend/src/components/layout/NavItems.ts`.
2. Tìm page/component và service frontend đang gọi; kiểm tra DTO/type và error handling trong cùng flow.
3. Tìm API route/controller theo prefix, đọc authorization, DTO và service trước khi đổi behavior.
4. Lần service xuống entity/configuration; xác định migration gốc và migration gần nhất đã thay schema/table/status.
5. Với file, lần riêng `Services/Files/` và các thiết lập MinIO/Gotenberg; không giả định dữ liệu file nằm hoàn toàn trong PostgreSQL.
6. Chạy test domain liên quan, `dotnet test` hoặc frontend build/lint/test script tương ứng; xác nhận contract cả phía frontend lẫn backend.
7. Với SQL seed/reset, đọc README/script, xác nhận rõ local/test database target và dữ liệu cần giữ; không dùng clean/reset trên production.
8. Khi thêm schema, tạo migration mới và cập nhật model/configuration/tests đồng bộ; không chỉnh migration đã chia sẻ.
