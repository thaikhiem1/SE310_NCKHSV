# Backend Development Guide – NCKH Management

> Công nghệ: ASP.NET Core Web API, Entity Framework Core, PostgreSQL  
> Mục tiêu: thống nhất cấu trúc, cách viết code, migration, biến môi trường và commit cho toàn bộ nhóm.

## 1. Cấu trúc thư mục

Giữ backend trong một project ASP.NET Core Web API. Chưa cần tách nhiều project hoặc áp dụng Clean Architecture khi chưa có nhu cầu.

```text
backend/
├── NckhManagement.Api/
│   ├── Controllers/              # Nhận HTTP request, trả HTTP response
│   ├── Models/
│   │   ├── Entities/             # Các lớp ánh xạ dữ liệu chính
│   │   ├── DTOs/
│   │   │   ├── Requests/         # Dữ liệu client gửi lên
│   │   │   └── Responses/        # Dữ liệu API trả về
│   │   └── Enums/                # Các giá trị trạng thái cố định
│   ├── Data/
│   │   ├── AppDbContext.cs       # Kết nối và quản lý entity
│   │   └── Configurations/       # Mapping entity – database
│   ├── Services/                 # Xử lý nghiệp vụ
│   ├── Repositories/             # Chỉ thêm nếu cần truy vấn dữ liệu riêng
│   ├── Middleware/               # Xử lý request/response dùng chung
│   ├── Helpers/                  # Hàm hỗ trợ nhỏ, dùng chung
│   ├── Migrations/               # File migration do EF Core tạo
│   ├── Properties/
│   ├── Program.cs                # Đăng ký dịch vụ, middleware, cấu hình ứng dụng
│   └── appsettings.json          # Cấu hình không chứa secret
├── .env                          # Biến môi trường local/Docker, không commit
├── .env.example                  # Mẫu biến môi trường, được commit
├── .gitignore
└── README.md
```

### Vai trò các thư mục

| Thành phần | Nhiệm vụ |
|---|---|
| `Controllers` | Nhận request, kiểm tra đầu vào cơ bản, gọi service |
| `Services` | Xử lý quy tắc nghiệp vụ |
| `Entities` | Mô tả dữ liệu được lưu trong database |
| `DTOs` | Định nghĩa dữ liệu đầu vào/đầu ra của API |
| `AppDbContext` | Đại diện phiên làm việc với database của EF Core |
| `Configurations` | Cấu hình tên bảng, cột, khóa, quan hệ, độ dài, precision |
| `Migrations` | Lưu lịch sử thay đổi cấu trúc database |

Ví dụ luồng xử lý:

```text
HTTP Request
    ↓
ResearchProjectsController
    ↓
ResearchProjectService
    ↓
AppDbContext
    ↓
PostgreSQL
```

## 2. Code convention

### 2.1. Quy tắc đặt tên C#

| Thành phần | Quy tắc | Ví dụ |
|---|---|---|
| Class, record, enum | PascalCase | `ResearchProject` |
| Method | PascalCase | `GetProjectByIdAsync()` |
| Property | PascalCase | `ProjectName` |
| Interface | Bắt đầu bằng `I` | `IResearchProjectService` |
| Biến local, tham số | camelCase | `projectId` |
| Hằng số | PascalCase | `MaxProjectNameLength` |
| File | Trùng tên class chính | `ResearchProjectService.cs` |

### 2.2. Quy tắc tổ chức code

- Một file nên chứa một class chính; tên file trùng tên class.
- Dùng `async/await` cho thao tác truy cập database hoặc I/O.
- Tên phương thức bất đồng bộ kết thúc bằng `Async`.
- Dùng DTO cho request/response; không trả trực tiếp Entity ra API.
- Không viết nghiệp vụ dài trong Controller.
- Không đặt connection string, mật khẩu hoặc secret trực tiếp trong source code.
- Dùng kiểu dữ liệu phù hợp: `decimal` cho tiền, `DateTimeOffset` hoặc quy ước thời gian thống nhất cho thời điểm.
- Tránh tạo abstraction/interface chỉ để có thêm một lớp; chỉ thêm khi có ích.

### 2.3. Ví dụ minh họa

```csharp
[ApiController]
[Route("api/research-projects")]
public class ResearchProjectsController : ControllerBase
{
    private readonly IResearchProjectService _service;

    public ResearchProjectsController(IResearchProjectService service)
    {
        _service = service;
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);

        if (result is null)
            return NotFound();

        return Ok(result);
    }
}
```

Controller chỉ điều phối request. Phần kiểm tra nghiệp vụ và truy vấn dữ liệu đặt trong service.

## 3. Entity và Configuration

Entity mô tả dữ liệu trong ứng dụng:

```csharp
public class ResearchProject
{
    public Guid Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public decimal Budget { get; set; }
}
```

Configuration mô tả cách Entity được lưu trong PostgreSQL:

```csharp
public class ResearchProjectConfiguration
    : IEntityTypeConfiguration<ResearchProject>
{
    public void Configure(EntityTypeBuilder<ResearchProject> builder)
    {
        builder.ToTable("research_projects");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProjectName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Budget)
            .HasPrecision(18, 2);
    }
}
```

Trong `AppDbContext`:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(AppDbContext).Assembly);
}
```

## 4. Tạo và chạy Migration

Migration dùng để ghi nhận thay đổi cấu trúc database từ Entity/Configuration, ví dụ thêm bảng, thêm cột hoặc đổi quan hệ.

### 4.1. Cài công cụ

Cài EF Core CLI nếu máy chưa có:

```bash
dotnet tool install --global dotnet-ef
```

Nếu đã cài, cập nhật:

```bash
dotnet tool update --global dotnet-ef
```

Project cần các package EF Core tương thích với phiên bản .NET đang dùng, thường gồm provider PostgreSQL `Npgsql.EntityFrameworkCore.PostgreSQL` và `Microsoft.EntityFrameworkCore.Design`.

### 4.2. Tạo migration

Chạy tại thư mục chứa file `.csproj`:

```bash
dotnet ef migrations add CreateInitialSchema
```

Đặt tên theo nội dung thay đổi, ví dụ:

```bash
dotnet ef migrations add AddResearchProjectTable
dotnet ef migrations add AddProjectStatus
dotnet ef migrations add AddLecturerProjectRelationship
```

### 4.3. Áp dụng migration vào database

```bash
dotnet ef database update
```

Lệnh này cập nhật database đang được cấu hình trong connection string/environment của ứng dụng.

### 4.4. Xem và quay về migration trước

Liệt kê migration:

```bash
dotnet ef migrations list
```

Quay database về một migration cụ thể:

```bash
dotnet ef database update PreviousMigrationName
```

Chỉ xóa migration mới nhất khi migration đó chưa được áp dụng lên database dùng chung:

```bash
dotnet ef migrations remove
```

### 4.5. Quy trình làm việc nhóm

1. Pull code mới nhất từ nhánh chung.
2. Chỉnh Entity và/hoặc Configuration.
3. Tạo migration với tên mô tả rõ thay đổi.
4. Kiểm tra nội dung các file migration được tạo.
5. Chạy `dotnet ef database update`.
6. Chạy API và kiểm tra chức năng liên quan.
7. Commit cả Entity/Configuration và thư mục `Migrations`.
8. Thành viên khác pull code rồi chạy `dotnet ef database update`.

**Lưu ý:** Không tự ý xóa hoặc sửa migration đã được commit và áp dụng trên database dùng chung. Nếu cần thay đổi tiếp, tạo migration mới. Không chạy migration trên database production khi chưa có quy trình backup/review.

## 5. Tổ chức biến môi trường (.env)

### 5.1. Nguyên tắc

- `.env`: chứa giá trị local thật, không commit.
- `.env.example`: chỉ chứa tên biến và giá trị mẫu, được commit.
- Không đưa mật khẩu, token, connection string thật lên Git.
- `appsettings.json` chỉ để cấu hình không nhạy cảm.
- Thống nhất tên biến giữa các thành viên.

### 5.2. Ví dụ `.env.example`

Nếu dùng Docker Compose để chạy PostgreSQL:

```env
POSTGRES_DB=nckh_management
POSTGRES_USER=postgres_user
POSTGRES_PASSWORD=change_me
POSTGRES_PORT=5434
```

File `.env` trên máy cá nhân chứa mật khẩu local thực tế. Không commit file này.

### 5.3. Connection string cho ASP.NET Core

Có thể cấu hình connection string qua environment variable:

```text
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=nckh_management;Username=postgres;Password=your_local_password
```

Trong `Program.cs`:

```csharp
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));
```

Trong `appsettings.json` có thể để cấu hình mẫu không chứa mật khẩu thật:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": ""
  }
}
```

Khi phát triển local, có thể dùng .NET User Secrets:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=nckh_management;Username=postgres;Password=your_local_password"
```

User Secrets phù hợp để lưu secret local của ASP.NET Core; không commit secret vào Git.

### 5.4. `.gitignore` tối thiểu

```gitignore
.env
.env.*
!.env.example

**/bin/
**/obj/
.vs/
*.user
*.suo
```

Nếu dùng nhiều file môi trường như `.env.development`, chỉ commit các file mẫu đã loại bỏ secret.

## 6. Quy ước commit

Dùng Conventional Commits để nhìn tên commit là biết mục đích thay đổi.

Cấu trúc:

```text
<type>(<scope>): <mô tả ngắn>
```

Ví dụ:

```text
feat(project): add create research project API
fix(project): validate project start date
refactor(project): simplify project service
docs(backend): update migration guide
test(project): add project service unit tests
chore(deps): update EF Core packages
style(project): format project controller
```

### Các loại commit

| Type | Khi sử dụng | Ví dụ |
|---|---|---|
| `feat` | Thêm chức năng mới | `feat(auth): add login API` |
| `fix` | Sửa lỗi | `fix(user): handle duplicate email` |
| `refactor` | Tái cấu trúc, không đổi hành vi | `refactor(project): simplify query logic` |
| `docs` | Chỉ thay đổi tài liệu | `docs(backend): add setup guide` |
| `test` | Thêm/sửa kiểm thử | `test(project): add service tests` |
| `style` | Format, dấu cách, không đổi logic | `style(api): format controller files` |
| `chore` | Công việc bảo trì/cấu hình/phụ thuộc | `chore(deps): update packages` |
| `perf` | Cải thiện hiệu năng | `perf(project): optimize project query` |
| `build` | Thay đổi hệ thống build | `build(api): update build configuration` |
| `ci` | Thay đổi CI/CD | `ci: add backend test workflow` |

### Ví dụ commit migration

```text
feat(database): add research project migration
```

### Quy tắc commit trong nhóm

- Mỗi commit tập trung vào một mục đích.
- Viết mô tả bằng tiếng Anh, ngắn gọn, bắt đầu bằng động từ.
- Không commit `bin/`, `obj/`, `.env`, file log hoặc secret.
- Không gom nhiều chức năng không liên quan vào một commit.
- Trước khi push, kiểm tra `git status` và nội dung staged changes.

## 7. Lệnh thường dùng

```bash
# Khôi phục package
dotnet restore

# Build
dotnet build

# Chạy API
dotnet run

# Tạo migration
dotnet ef migrations add MigrationName

# Cập nhật database
dotnet ef database update

# Chạy test
dotnet test
```

## 8. Checklist trước khi tạo Pull Request

- [ ] Code build thành công.
- [ ] API liên quan đã được chạy thử.
- [ ] Entity/Configuration và migration đồng bộ.
- [ ] Không commit `.env`, mật khẩu hoặc token.
- [ ] DTO được dùng cho request/response.
- [ ] Tên class, method, property đúng convention.
- [ ] Commit message đúng định dạng.
- [ ] Có cập nhật tài liệu nếu thay đổi cách cài đặt hoặc chạy dự án.
