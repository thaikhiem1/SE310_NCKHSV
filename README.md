# NCKH Management

Hệ thống quản lý nghiên cứu khoa học gồm backend (ASP.NET Core Web API) và frontend (React). Quy ước code chi tiết nằm trong [backend/backend-guide.md](backend/backend-guide.md) và [frontend/frontend-guide.md](frontend/frontend-guide.md).

## Công nghệ sử dụng

| Phần | Công nghệ |
|---|---|
| Backend | .NET 9, ASP.NET Core Web API, Entity Framework Core 9, Npgsql (provider PostgreSQL), DotNetEnv |
| Database | PostgreSQL 17, chạy bằng Docker Compose |
| Frontend | React 19, TypeScript, Vite, Tailwind CSS 4, React Router, Axios |

## Cấu trúc dự án

```text
.
├── backend/
│   ├── NckhManagement.Api/     # Web API (Controllers, Models, Data, Services, ...)
│   ├── docker-compose.yml      # PostgreSQL 17, MinIO (Object Storage), Gotenberg (PDF)
│   ├── .env.example            # Mẫu biến môi trường (commit)
│   └── .env                    # Biến môi trường thật (không commit)
├── frontend/
│   ├── src/                    # components, pages, layouts, routes, services, hooks, types, ...
│   ├── .env.example
│   └── .env
└── scripts/
    └── seed_full_demo.sql      # Dữ liệu mẫu đầy đủ cho toàn bộ 10 phân hệ (không phụ thuộc ngày hiện tại)
```

## Yêu cầu cài đặt

- [.NET SDK 9.0](https://dotnet.microsoft.com/download) trở lên
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (đang chạy)
- [Node.js](https://nodejs.org/) và npm
- EF Core CLI (bắt buộc để tạo bảng trước khi nạp seed):

```bash
dotnet tool install --global dotnet-ef
```

## Chạy dự án (Local)

Chạy theo thứ tự: **cấu hình `.env` → Docker services → Migration database → Nạp dữ liệu mẫu (tuỳ chọn) → Backend → Frontend**.

### 1. Cấu hình biến môi trường

```bash
cp backend/.env.example backend/.env
cp frontend/.env.example frontend/.env
```

Mở `backend/.env` và điền đầy đủ các giá trị còn trống/mẫu trước khi khởi chạy Docker và API:

- `POSTGRES_PASSWORD`: mật khẩu PostgreSQL (ví dụ `dev_password_123`). Nếu cổng `POSTGRES_PORT` (`5434`) đã bị dùng, đổi sang cổng trống.
- `Jwt__SigningKey`: chuỗi bí mật ký JWT (tối thiểu 32 ký tự, ví dụ `nckh_se310_local_jwt_signing_key_32_bytes`).
- `Storage__AccessKey` và `Storage__SecretKey`: tài khoản đăng nhập cho container MinIO (ví dụ `minioadmin` / `minioadmin123`, mật khẩu tối thiểu 8 ký tự).

### 2. Khởi chạy PostgreSQL, MinIO và Gotenberg

Từ thư mục gốc của repository:

```bash
docker compose -f backend/docker-compose.yml --env-file backend/.env up -d
```

Lệnh này khởi tạo 3 container: `nckh-postgres` (PostgreSQL 17), `nckh-minio` (lưu trữ tệp, port `9000` / console `9001`) và `nckh-converter` (Gotenberg chuyển đổi PDF, port `3000`).

### 3. Áp dụng Migration tạo schema database

API không tự động chạy migration khi khởi động, nên cần chạy lệnh sau từ thư mục `backend/NckhManagement.Api`:

```bash
cd backend/NckhManagement.Api
dotnet ef database update
```

### 4. Nạp dữ liệu mẫu đầy đủ (Seed Demo)

File [`scripts/seed_full_demo.sql`](scripts/seed_full_demo.sql) dọn sạch dữ liệu nghiệp vụ cũ (giữ nguyên schema và `__EFMigrationsHistory`), tạo tài khoản cho cả 4 vai trò và thiết lập 3 đợt nghiên cứu với mốc thời gian tính tương đối theo `now()` (các mốc không bắt buộc ngày bắt đầu để `thoigianbatdau = NULL`), giúp kiểm thử toàn bộ 10 phân hệ bất kể thời điểm chạy.

Quay lại thư mục gốc của repository (thay `postgres_user` và `nckh_management` nếu bạn đã đổi trong `backend/.env`):

```bash
docker cp scripts/seed_full_demo.sql nckh-postgres:/tmp/seed_full_demo.sql
docker exec -i nckh-postgres psql -U postgres_user -d nckh_management -v ON_ERROR_STOP=1 -f /tmp/seed_full_demo.sql
```

> Lưu ý: Script sẽ xóa toàn bộ dữ liệu nghiệp vụ hiện có trong schema `public` trước khi nạp lại. Chỉ chạy trên môi trường local/test.

### 5. Chạy backend

Từ thư mục `backend/NckhManagement.Api`:

```bash
cd backend/NckhManagement.Api
dotnet run
```

API chạy tại `http://localhost:5000`. Kiểm tra kết nối database:

```bash
curl http://localhost:5000/api/health/db
```

Kết quả đúng: `{"status":"Healthy"}`.

### 6. Chạy frontend

Mở terminal mới tại thư mục gốc của repository:

```bash
cd frontend
npm install
npm run dev
```

Mở `http://localhost:5173`. Trang chủ hiển thị "Backend & Database: Healthy" khi frontend gọi được backend.

## Tài khoản đăng nhập demo (sau khi nạp seed)

Tất cả tài khoản mẫu dùng chung mật khẩu: **`Pass@123`**

### Tài khoản quản trị & giảng viên

| Vai trò | Mã số (`maso`) | Email | Mật khẩu | Ngữ cảnh dữ liệu sẵn có |
|---|---|---|---|---|
| **Admin** | `AD001` | `ad001@nckh.edu.vn` | `Pass@123` | Quản lý toàn hệ thống, 3 đợt nghiên cứu (Lịch sử / Hiện tại / Nháp), mẫu thông báo, nhật ký audit |
| **Khoa** | `KH001` | `kh001@nckh.edu.vn` | `Pass@123` | Duyệt đề tài, phân công GVPB, xử lý yêu cầu đổi tên/đổi lịch, xét ĐĐK bảo vệ, công bố điểm, phúc khảo, nghiệm thu & miễn trừ cấm ĐK |
| **GVHD** | `GV001` | `gv001@nckh.edu.vn` | `Pass@123` | Hướng dẫn các nhóm ở Đợt 2 (duyệt đề xuất Nhóm 1, kiểm tra/duyệt báo cáo giữa kỳ Nhóm 3, duyệt/chấm kinh phí Nhóm 3) |
| **GVPB** | `GV002` | `gv002@nckh.edu.vn` | `Pass@123` | Phản biện Nhóm 4 (`ChoChamBaoCaoCuoiKy`) — có thể vào chấm điểm phản biện ngay |
| **Hội đồng (Chủ tịch)** | `GV003` | `gv003@nckh.edu.vn` | `Pass@123` | Chủ tịch Hội đồng CNPM 01 — chấm điểm & chốt biên bản cho Nhóm 5 (`DaXepLichBaoVe` đang đến giờ) |
| **Hội đồng (Thư ký)** | `GV004` | `gv004@nckh.edu.vn` | `Pass@123` | Thư ký Hội đồng CNPM 01 — chấm điểm hội đồng Nhóm 5, đã gửi 1 yêu cầu đổi lịch `ChoDuyet` |
| **Hội đồng (Ủy viên)** | `GV005` | `gv005@nckh.edu.vn` | `Pass@123` | Ủy viên Hội đồng CNPM 01 — chấm điểm hội đồng Nhóm 5 |

### Tài khoản sinh viên

| Mã số (`maso`) | Email | Mật khẩu | Trạng thái / Kịch bản test |
|---|---|---|---|
| `SV001`, `SV002` | `sv001@nckh.edu.vn`, `sv002@nckh.edu.vn` | `Pass@123` | **Đợt 2 – Nhóm 1**: đề tài `ChoGVHD` (chờ `GV001` duyệt); **Đợt 1**: đã `LuuTru` có chứng nhận `CN-2025-001` |
| `SV003`, `SV004` | `sv003@nckh.edu.vn`, `sv004@nckh.edu.vn` | `Pass@123` | **Đợt 2 – Nhóm 2**: `ChoNopDeCuong` + có 1 yêu cầu đổi tên đề tài `ChoDuyet` |
| `SV005`, `SV006` | `sv005@nckh.edu.vn`, `sv006@nckh.edu.vn` | `Pass@123` | **Đợt 2 – Nhóm 3**: `DangThucHien`, có Kanban (Milestone + Sprint + 4 Task), bình luận, báo cáo giữa kỳ `ChoDuyet`, dự toán kinh phí 10 triệu (`DaDuyet`), tạm ứng 3 triệu (`DaGiaiNgan`), thanh toán 1,5 triệu (`ChoGVHD`) |
| `SV007`, `SV008` | `sv007@nckh.edu.vn`, `sv008@nckh.edu.vn` | `Pass@123` | **Đợt 2 – Nhóm 4**: `ChoChamBaoCaoCuoiKy` (GVHD đã chấm 8.50, chờ `GV002` chấm GVPB) |
| `SV009`, `SV010` | `sv009@nckh.edu.vn`, `sv010@nckh.edu.vn` | `Pass@123` | **Đợt 2 – Nhóm 5**: `DaXepLichBaoVe` tại phòng `P.A101` (đã mở giờ chấm Hội đồng) |
| `SV011`, `SV012` | `sv011@nckh.edu.vn`, `sv012@nckh.edu.vn` | `Pass@123` | **Đợt 2 – Nhóm 6**: `DaCongBoKetQua` (7.85 – Khá) + đơn phúc khảo `ChoXuLy` |
| `SV013`, `SV014` | `sv013@nckh.edu.vn`, `sv014@nckh.edu.vn` | `Pass@123` | **Đợt 1 – Nhóm 7**: `ChoNopHoSoLuuTru` (đã qua hạn phúc khảo Đợt 1 → mở sẵn cổng nộp hồ sơ lưu trữ & nghiệm thu) |
| `SV015` | `sv015@nckh.edu.vn` | `Pass@123` | **Đợt 1**: `KhongDatNghiemThu`, đang bị `CamDangKy` (`DangHieuLuc` sang Đợt 2) để test miễn trừ lệnh cấm |
| `SV016`–`SV018` | `sv016@nckh.edu.vn`–`sv018@nckh.edu.vn` | `Pass@123` | Sinh viên tự do ở Đợt 2 (chưa vào nhóm) để test tạo nhóm, mời thành viên và đăng ký 3 đề tài `GVDang` |

## Biến môi trường

### Backend (`backend/.env`)

| Biến | Ý nghĩa |
|---|---|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Thông tin database; dùng cho cả Docker Compose và API |
| `POSTGRES_PORT` | Cổng PostgreSQL trên máy host |
| `DB_HOST` | Host database mà API kết nối (`localhost`; dùng `postgres` nếu API chạy trong Docker) |
| `ASPNETCORE_ENVIRONMENT` | Môi trường chạy (`Development`) |
| `ASPNETCORE_URLS` | URL backend lắng nghe (`http://localhost:5000`) |
| `CORS_ALLOWED_ORIGINS` | Danh sách origin frontend được gọi API, phân tách bằng dấu phẩy |
| `Jwt__SigningKey` | Khóa bí mật ký JWT access token (tối thiểu 32 ký tự) |
| `Storage__Endpoint`, `Storage__Bucket` | Endpoint MinIO (`http://localhost:9000`) và tên bucket lưu tệp (`nckh-files`) |
| `Storage__AccessKey`, `Storage__SecretKey` | Thông tin xác thực MinIO (dùng chung cho cả container `nckh-minio` và API) |
| `Converter__Url` | URL dịch vụ Gotenberg chuyển đổi tài liệu sang PDF (`http://localhost:3000`) |

API đọc `.env` tự động và ghép connection string từ các biến trên. Có thể ghi đè bằng `ConnectionStrings__DefaultConnection`.

### Frontend (`frontend/.env`)

| Biến | Ý nghĩa |
|---|---|
| `VITE_API_BASE_URL` | URL gốc của API (`http://localhost:5000/api`) |

Mọi biến `VITE_*` đều lộ ra trình duyệt, không đặt secret ở đây. Sau khi sửa `.env`, khởi động lại Vite.

## Kết nối frontend – backend (CORS)

Frontend phải chạy đúng cổng `5173` (đã khóa bằng `strictPort` trong `vite.config.ts`) để khớp `CORS_ALLOWED_ORIGINS` của backend. Nếu đổi cổng hoặc domain frontend, cập nhật biến này rồi chạy lại backend.

## Migration (backend)

```bash
cd backend/NckhManagement.Api
dotnet ef migrations add TenMigration
dotnet ef database update
```

Quy trình làm việc nhóm với migration xem mục 4 của [backend-guide.md](backend/backend-guide.md).

## Lệnh thường dùng

| Việc | Lệnh |
|---|---|
| Build backend | `dotnet build` (trong `backend/NckhManagement.Api`) |
| Dừng database | `docker compose down` (trong `backend`) |
| Build frontend | `npm run build` (trong `frontend`) |
| Lint frontend | `npm run lint` |
| Xem bản build frontend | `npm run preview` |

## Xử lý sự cố

- **`Port 5173 is already in use`**: còn tiến trình Vite cũ đang chạy; tắt nó rồi chạy lại.
- **Docker báo `port is already allocated`**: đổi `POSTGRES_PORT` trong `backend/.env` sang cổng trống.
- **Đổi `POSTGRES_USER`/`POSTGRES_PASSWORD` sau khi đã chạy database**: PostgreSQL chỉ áp dụng giá trị này khi tạo volume lần đầu. Chạy `docker compose down -v` (xóa dữ liệu database local) rồi `docker compose up -d`.
- **Frontend báo lỗi CORS hoặc không kết nối được**: kiểm tra backend đang chạy, `VITE_API_BASE_URL` đúng, và origin của frontend nằm trong `CORS_ALLOWED_ORIGINS`.
- **Health check trả `Unhealthy`**: kiểm tra container `nckh-postgres` đang `healthy` và thông tin trong `backend/.env` khớp với database đã khởi tạo.

## Quy ước Git/GitHub

- Không làm việc trực tiếp trên `main` và `dev`; mọi thay đổi đi qua Pull Request.
- Khi làm feature: tạo nhánh từ `dev` (`feature/<scope>-<mô-tả>`), xong tạo PR vào `dev`.
- Commit theo Conventional Commits: `<type>(<scope>): <mô tả ngắn>`, ví dụ `feat(project): add create research project API`.
- Không commit `.env`, `bin/`, `obj/`, `node_modules/`, `dist/`.

