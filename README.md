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
│   ├── docker-compose.yml      # PostgreSQL
│   ├── .env.example            # Mẫu biến môi trường (commit)
│   └── .env                    # Biến môi trường thật (không commit)
└── frontend/
    ├── src/                    # components, pages, layouts, routes, services, hooks, types, ...
    ├── .env.example
    └── .env
```

## Yêu cầu cài đặt

- [.NET SDK 9.0](https://dotnet.microsoft.com/download) trở lên
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (đang chạy)
- [Node.js](https://nodejs.org/) và npm
- EF Core CLI (khi cần migration): `dotnet tool install --global dotnet-ef`

## Chạy dự án

Chạy theo thứ tự: database → backend → frontend.

### 1. Cấu hình biến môi trường

```bash
cp backend/.env.example backend/.env
cp frontend/.env.example frontend/.env
```

Mở `backend/.env` và đổi `POSTGRES_PASSWORD`. Nếu cổng `POSTGRES_PORT` đã bị chương trình khác dùng (ví dụ một container PostgreSQL khác), đổi sang cổng trống.

### 2. Khởi chạy PostgreSQL

```bash
cd backend
docker compose up -d
```

### 3. Chạy backend

```bash
cd backend/NckhManagement.Api
dotnet run
```

API chạy tại `http://localhost:5000`. Kiểm tra kết nối database:

```bash
curl http://localhost:5000/api/health/db
```

Kết quả đúng: `{"status":"Healthy"}`.

### 4. Chạy frontend

```bash
cd frontend
npm install
npm run dev
```

Mở `http://localhost:5173`. Trang chủ hiển thị "Backend & Database: Healthy" khi frontend gọi được backend.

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

