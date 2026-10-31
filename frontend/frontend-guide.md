# Frontend Development Guide – NCKH Management

> Công nghệ: ReactJS, Vite, TypeScript  
> Mục tiêu: thống nhất cấu trúc, cách viết component, gọi API, biến môi trường và commit cho toàn bộ nhóm.

## 1. Cấu trúc thư mục

```text
frontend/
├── public/                       # File tĩnh không cần import
├── src/
│   ├── assets/                   # Hình ảnh, icon, font
│   ├── components/               # Component dùng lại
│   ├── pages/                    # Các trang theo chức năng
│   ├── layouts/                  # Bố cục chung (Auth, Main...)
│   ├── routes/                   # Khai báo và bảo vệ route
│   ├── services/                 # Gọi API backend
│   ├── hooks/                    # Custom hooks
│   ├── types/                    # TypeScript types/interfaces
│   ├── utils/                    # Hàm tiện ích
│   ├── styles/                   # CSS/global styles
│   ├── App.tsx
│   └── main.tsx
├── .env                          # Cấu hình local, không commit
├── .env.example                  # Mẫu biến môi trường, được commit
├── .gitignore
├── index.html
├── package.json
├── tsconfig.json
└── vite.config.ts
```

### Cách tổ chức theo chức năng

Khi một chức năng có nhiều component riêng, có thể gom chúng vào thư mục con:

```text
src/
├── components/
│   ├── common/
│   │   ├── Loading.tsx
│   │   └── ConfirmDialog.tsx
│   └── projects/
│       ├── ProjectForm.tsx
│       └── ProjectTable.tsx
├── pages/
│   ├── LoginPage.tsx
│   └── projects/
│       └── ProjectListPage.tsx
├── services/
│   ├── api.ts
│   └── projectService.ts
└── types/
    └── project.ts
```

Không cần tạo sẵn quá nhiều thư mục con khi chưa có code sử dụng.

## 2. Code convention

### 2.1. Quy tắc đặt tên

| Thành phần | Quy tắc | Ví dụ |
|---|---|---|
| React component | PascalCase | `ProjectTable.tsx` |
| Page | PascalCase + `Page` | `ProjectListPage.tsx` |
| Hook | camelCase, bắt đầu `use` | `useProjects.ts` |
| Function, variable | camelCase | `getProjects` |
| Type/interface | PascalCase | `ResearchProject` |
| Constant | camelCase hoặc UPPER_SNAKE_CASE theo quy ước nhóm | `apiBaseUrl` |
| CSS class | kebab-case | `project-table` |
| File component | Trùng tên component | `ProjectForm.tsx` |

### 2.2. Quy tắc viết React

- Dùng function component và TypeScript.
- Một component nên tập trung vào một nhiệm vụ.
- Component dùng lại đặt trong `components/`; màn hình theo route đặt trong `pages/`.
- Không gọi API trực tiếp rải rác trong JSX; gom lời gọi API vào `services/`.
- Định nghĩa kiểu dữ liệu trong `types/`, tránh lạm dụng `any`.
- Dùng `useState` cho state cục bộ; chỉ tạo Context hoặc state management library khi thật sự cần.
- Đặt tên event handler theo dạng `handle...`, ví dụ `handleSubmit`.
- Không viết component quá lớn; tách phần giao diện lặp lại thành component nhỏ.
- Không lưu access token hoặc secret vào biến môi trường có tiền tố `VITE_`.

### 2.3. Ví dụ component

```tsx
type Project = {
  id: string;
  projectName: string;
  status: string;
};

type ProjectTableProps = {
  projects: Project[];
};

export default function ProjectTable({
  projects,
}: ProjectTableProps) {
  if (projects.length === 0) {
    return <p>Chưa có đề tài nghiên cứu.</p>;
  }

  return (
    <table>
      <thead>
        <tr>
          <th>Tên đề tài</th>
          <th>Trạng thái</th>
        </tr>
      </thead>
      <tbody>
        {projects.map((project) => (
          <tr key={project.id}>
            <td>{project.projectName}</td>
            <td>{project.status}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}
```

## 3. Tổ chức gọi API

Tập trung cấu hình URL backend và các thiết lập HTTP trong `services/`.

Ví dụ với Axios:

`src/services/api.ts`

```ts
import axios from "axios";

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
  },
});
```

`src/services/projectService.ts`

```ts
import { api } from "./api";
import type { ResearchProject } from "../types/project";

export async function getProjects(): Promise<ResearchProject[]> {
  const response = await api.get<ResearchProject[]>("/research-projects");
  return response.data;
}
```

`src/types/project.ts`

```ts
export type ResearchProject = {
  id: string;
  projectName: string;
  status: string;
};
```

Component/page gọi `getProjects()` thay vì tự ghép URL và cấu hình request ở nhiều nơi.

## 4. Tổ chức biến môi trường (.env)

### 4.1. Quy tắc của Vite

- Biến môi trường dùng trong code frontend phải có tiền tố `VITE_`.
- Truy cập bằng `import.meta.env`.
- Mọi biến `VITE_` đều có thể được đưa vào bundle phía trình duyệt; không lưu mật khẩu, private key, database connection string hoặc secret tại đây.
- `.env` chứa cấu hình local thật, không commit.
- `.env.example` chứa giá trị mẫu, được commit.
- Sau khi thay đổi `.env`, khởi động lại Vite dev server.

### 4.2. Ví dụ `.env.example`

```env
VITE_API_BASE_URL=http://localhost:5000/api
```

File `.env` local:

```env
VITE_API_BASE_URL=http://localhost:5000/api
```

Thay URL theo địa chỉ backend thực tế của nhóm.

### 4.3. Sử dụng trong code

```ts
const apiBaseUrl = import.meta.env.VITE_API_BASE_URL;
```

Hoặc dùng trực tiếp trong cấu hình Axios:

```ts
export const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL,
});
```

### 4.4. `.gitignore` tối thiểu

```gitignore
node_modules/
dist/
.env
.env.*
!.env.example
*.local
```

Không commit `node_modules/` hoặc thư mục build `dist/`.

## 5. Quy ước commit

Dùng chung Conventional Commits với backend.

Cấu trúc:

```text
<type>(<scope>): <mô tả ngắn>
```

Ví dụ:

```text
feat(projects): add project list page
feat(auth): add login form
fix(projects): handle empty project response
refactor(api): centralize axios configuration
style(projects): adjust table spacing
docs(frontend): update setup guide
test(projects): add project form tests
chore(deps): update React dependencies
build(frontend): update Vite configuration
ci: add frontend build workflow
```

### Các loại commit

| Type | Khi sử dụng | Ví dụ |
|---|---|---|
| `feat` | Thêm chức năng | `feat(auth): add login page` |
| `fix` | Sửa lỗi | `fix(auth): validate empty password` |
| `refactor` | Tái cấu trúc, không đổi hành vi | `refactor(api): reuse axios instance` |
| `docs` | Tài liệu | `docs(frontend): add setup guide` |
| `test` | Kiểm thử | `test(projects): test project table` |
| `style` | Format hoặc giao diện, không đổi logic | `style(layout): improve header spacing` |
| `chore` | Bảo trì/phụ thuộc | `chore(deps): update packages` |
| `perf` | Tối ưu hiệu năng | `perf(projects): reduce unnecessary renders` |
| `build` | Cấu hình build | `build(frontend): configure Vite aliases` |
| `ci` | CI/CD | `ci: add frontend build workflow` |

### Quy tắc commit trong nhóm

- Mỗi commit tập trung vào một mục đích.
- Mô tả ngắn, rõ ràng, ưu tiên tiếng Anh và bắt đầu bằng động từ.
- Không commit `node_modules/`, `dist/`, `.env` hoặc secret.
- Không gộp thay đổi backend và frontend không liên quan vào cùng một commit nếu có thể tách riêng.
- Kiểm tra `git status` trước khi commit.

## 6. Lệnh thường dùng

```bash
# Cài dependencies
npm install

# Chạy môi trường development
npm run dev

# Build kiểm tra
npm run build

# Xem trước bản build
npm run preview

# Chạy lint (nếu project đã cấu hình)
npm run lint
```

## 7. Checklist trước khi tạo Pull Request

- [ ] `npm install` chạy thành công.
- [ ] `npm run build` không lỗi.
- [ ] Trang/chức năng đã được kiểm tra trên trình duyệt.
- [ ] Component và function đặt tên đúng convention.
- [ ] TypeScript types được khai báo; không lạm dụng `any`.
- [ ] API được gọi thông qua `services/`.
- [ ] Không commit `.env`, secret, `node_modules/` hoặc `dist/`.
- [ ] Commit message đúng định dạng.
- [ ] Có cập nhật tài liệu nếu thay đổi cách cài đặt hoặc chạy dự án.
