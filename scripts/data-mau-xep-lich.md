# Dữ liệu mẫu và luồng Hội đồng, xếp lịch bảo vệ (UC-31 đến UC-33)

Đây là kết quả thật của API sau khi sửa (nhánh `feature/hoidong-xeplich`), chạy trên bản sao database với script `scripts/seed_bao_cao_cuoi_ky.sql` và `scripts/seed_xep_lich.sql`. Mọi JSON bên dưới là phản hồi nguyên bản (đã lược bớt chỗ dài), không viết tay. Đợt 1: điểm đạt 5,00, ngưỡng lệch 2,00, số thành viên Hội đồng tối thiểu 3.

Tài khoản: Khoa `240000000101`; GVHD `240000001001` (đề tài 1, 2) và `240000001002` (đề tài 3); GVPB `240000001003`; Hội đồng demo: Chủ tịch `240000001004`, Thư ký `240000001005`, Ủy viên `240000001006`.

## 1. Luồng đã chạy, từ báo cáo cuối kỳ đến `DaXepLichBaoVe`

```
DangThucHien ─ nộp báo cáo, GVHD duyệt, GVHD + GVPB chốt điểm ─► ChoChamBaoCaoCuoiKy
   ─ Khoa duyệt ở K08 ─► DuDieuKienBaoVe
   ─ K09: lập Hội đồng, chạy xếp lịch tự động, xem trước xung đột, chỉnh tay ─► lịch dự kiến
   ─ Khoa duyệt lịch cả đợt, thông báo lịch chính thức ─► DaXepLichBaoVe
   ─ (sau duyệt) yêu cầu đổi lịch của giảng viên, Khoa duyệt ─► lịch cập nhật, trạng thái đề tài giữ nguyên
```

| Bước | Việc | Kết quả |
|---|---|---|
| A | Ba đề tài đi hết luồng báo cáo cuối kỳ, Khoa duyệt ở K08 | `DuDieuKienBaoVe` |
| B | K09 xem đề tài đủ điều kiện (cộng DEMO-17, 19 có sẵn) và Hội đồng đủ vị trí | 5 đề tài, Hội đồng `sanSang = true` |
| C | Lập Hội đồng có chính GVHD của đề tài 1, thử xếp đề tài 1 vào đó | Bị chặn `GVHD_HOIDONG` (422) |
| D | Khoa chạy xếp lịch tự động | Tạo 4 lịch nháp, mỗi đề tài một giờ khác nhau |
| E | Chỉnh tay đề tài 1 trùng phòng và giờ của đề tài 3 | Bị chặn `PHONG_TRUNG_GIO`, `GV_TRUNG_GIO` (422); chỉnh sang giờ khác thì hợp lệ |
| F | Giả lập nhóm đề tài 2 rút giữa lúc có lịch nháp và lúc duyệt | Đề tài 2 ở `Rut` |
| G | Khoa duyệt lịch cả đợt | **Duyệt 4, bỏ qua 1**; đề tài 2 vẫn `Rut`, lịch nháp của nó bị hủy |
| H | Đề tài đã xếp lịch có còn nối với các phân hệ trước | Kanban vẫn xem, GVPB vẫn đọc báo cáo, K08 vẫn hiện |
| I | Thành viên Hội đồng gửi yêu cầu đổi lịch, Khoa duyệt | Lịch đổi sang 14:00 giờ Việt Nam, kiểm tra lại ràng buộc, `phienBan` tăng |
| J | Giả lập đề tài 3 bảo vệ lần 1 (đã chốt điểm) rồi Khoa mở bảo vệ lại | Xếp được lịch lần 2 (trước đây bị chặn 409) |

## 2. Dữ liệu trả về chi tiết

### A. Khoa duyệt cho bảo vệ ở K08 (đề tài 1)

`POST /api/final-reports/faculty/topics/1/approve-defense` bởi `240000000101` → **HTTP 200**

Yêu cầu:
```json
{
  "lyDo": ""
}
```

Trả về:
```json
{
  "message": "Đã duyệt đề tài đủ điều kiện bảo vệ."
}
```

### B1. Danh sách đề tài đủ điều kiện ở K09

`GET /api/research-operations/defense/candidates?roundId=1` bởi `240000000101` → **HTTP 200**

Trả về:
```json
[
  {
    "maDeTai": 1,
    "tenDeTai": "[DEMO-01] Hệ thống gợi ý..."
  },
  {
    "maDeTai": 2,
    "tenDeTai": "[DEMO-02] Nền tảng phát ..."
  },
  {
    "maDeTai": 3,
    "tenDeTai": "[DEMO-03] Ứng dụng thị g..."
  },
  {
    "maDeTai": 17,
    "tenDeTai": "[DEMO-17] Giải pháp tối ..."
  },
  {
    "maDeTai": 19,
    "tenDeTai": "[DEMO-19] Nền tảng học l..."
  }
]
```

### B2. Hội đồng demo đã đủ vị trí

`GET /api/research-operations/defense/committees/3/readiness` bởi `240000000101` → **HTTP 200**

Trả về:
```json
{
  "maHoiDong": 3,
  "sanSang": true,
  "viTriConThieu": []
}
```

### C. GVHD không được ngồi Hội đồng của đề tài mình hướng dẫn

`POST /api/research-operations/defense/schedules/drafts` bởi `240000000101` → **HTTP 422**

Yêu cầu:
```json
{
  "maHoiDong": 4,
  "maDeTai": 1,
  "maPhong": 1,
  "thoiGianBatDau": "2026-12-05T01:00:00Z",
  "thoiGianKetThuc": "2026-12-05T02:00:00Z"
}
```

Trả về:
```json
{
  "message": "Lịch vi phạm một hoặc nhiều ràng buộc.",
  "errors": [
    {
      "loai": "GVHD_HOIDONG",
      "maGiangVien": 4,
      "maPhong": null,
      "maLich": null,
      "thongDiep": "GVHD của đề tài không được tham gia Hội đồng.",
      "maDeTai": 1
    }
  ]
}
```

### D. Xếp lịch tự động

`POST /api/research-operations/defense/schedules/auto-drafts` bởi `240000000101` → **HTTP 201**

Yêu cầu:
```json
{
  "maDot": 1
}
```

Trả về:
```json
{
  "created": [
    {
      "maLich": 5,
      "maHoiDong": 1,
      "tenHoiDong": "Hội đồng 1 - Công nghệ phần mềm",
      "maDeTai": 1,
      "tenDeTai": "[DEMO-01] Hệ thống gợi ý...",
      "trangThaiDeTai": "DuDieuKienBaoVe",
      "maPhong": 1,
      "phongBaoVe": "[DEMO] P.A101",
      "thoiGianBatDau": "2026-12-05T01:00:00+00:00",
      "thoiGianKetThuc": "2026-12-05T02:00:00+00:00",
      "lanBaoVe": 1,
      "phienBan": 1,
      "trangThaiLich": "DuKien"
    },
    {
      "maLich": 6,
      "maHoiDong": 1,
      "tenHoiDong": "Hội đồng 1 - Công nghệ phần mềm",
      "maDeTai": 2,
      "tenDeTai": "[DEMO-02] Nền tảng phát ...",
      "trangThaiDeTai": "DuDieuKienBaoVe",
      "maPhong": 1,
      "phongBaoVe": "[DEMO] P.A101",
      "thoiGianBatDau": "2026-12-05T02:00:00+00:00",
      "thoiGianKetThuc": "2026-12-05T03:00:00+00:00",
      "lanBaoVe": 1,
      "phienBan": 1,
      "trangThaiLich": "DuKien"
    },
    {
      "maLich": 7,
      "maHoiDong": 1,
      "tenHoiDong": "Hội đồng 1 - Công nghệ phần mềm",
      "maDeTai": 3,
      "tenDeTai": "[DEMO-03] Ứng dụng thị g...",
      "trangThaiDeTai": "DuDieuKienBaoVe",
      "maPhong": 1,
      "phongBaoVe": "[DEMO] P.A101",
      "thoiGianBatDau": "2026-12-05T03:00:00+00:00",
      "thoiGianKetThuc": "2026-12-05T04:00:00+00:00",
      "lanBaoVe": 1,
      "phienBan": 1,
      "trangThaiLich": "DuKien"
    },
    {
      "maLich": 8,
      "maHoiDong": 1,
      "tenHoiDong": "Hội đồng 1 - Công nghệ phần mềm",
      "maDeTai": 17,
      "tenDeTai": "[DEMO-17] Giải pháp tối ...",
      "trangThaiDeTai": "DuDieuKienBaoVe",
      "maPhong": 1,
      "phongBaoVe": "[DEMO] P.A101",
      "thoiGianBatDau": "2026-12-05T04:00:00+00:00",
      "thoiGianKetThuc": "2026-12-05T05:00:00+00:00",
      "lanBaoVe": 1,
      "phienBan": 1,
      "trangThaiLich": "DuKien"
    },
    {
      "maLich": 9,
      "maHoiDong": 1,
      "tenHoiDong": "Hội đồng 1 - Công nghệ phần mềm",
      "maDeTai": 19,
      "tenDeTai": "[DEMO-19] Nền tảng học l...",
      "trangThaiDeTai": "DuDieuKienBaoVe",
      "maPhong": 1,
      "phongBaoVe": "[DEMO] P.A101",
      "thoiGianBatDau": "2026-12-05T06:00:00+00:00",
      "thoiGianKetThuc": "2026-12-05T07:00:00+00:00",
      "lanBaoVe": 1,
      "phienBan": 1,
      "trangThaiLich": "DuKien"
    }
  ],
  "unresolved": []
}
```

### E1. Chỉnh tay gây xung đột: bị chặn và liệt kê lỗi cụ thể

`PUT /api/research-operations/defense/schedules/5` bởi `240000000101` → **HTTP 422**

Yêu cầu:
```json
{
  "phienBan": 1,
  "maPhong": 1,
  "phongBaoVe": null,
  "thoiGianBatDau": "2026-12-05T03:00:00+00:00",
  "thoiGianKetThuc": "2026-12-05T04:00:00+00:00"
}
```

Trả về:
```json
{
  "message": "Lịch vi phạm một hoặc nhiều ràng buộc.",
  "errors": [
    {
      "loai": "PHONG_TRUNG_GIO",
      "maGiangVien": null,
      "maPhong": 1,
      "maLich": 7,
      "thongDiep": "Phòng bảo vệ đã có lịch trùng khung giờ.",
      "maDeTai": 1
    },
    {
      "loai": "GV_TRUNG_GIO",
      "maGiangVien": 8,
      "maPhong": null,
      "maLich": 7,
      "thongDiep": "Giảng viên đã tham gia lịch bảo vệ khác trong cùng khung giờ.",
      "maDeTai": 1
    },
    {
      "loai": "GV_TRUNG_GIO",
      "maGiangVien": 9,
      "maPhong": null,
      "maLich": 7,
      "thongDiep": "Giảng viên đã tham gia lịch bảo vệ khác trong cùng khung giờ.",
      "maDeTai": 1
    },
    {
      "loai": "GV_TRUNG_GIO",
      "maGiangVien": 10,
      "maPhong": null,
      "maLich": 7,
      "thongDiep": "Giảng viên đã tham gia lịch bảo vệ khác trong cùng khung giờ.",
      "maDeTai": 1
    },
    {
      "loai": "GV_TRUNG_GIO",
      "maGiangVien": 11,
      "maPhong": null,
      "maLich": 7,
      "thongDiep": "Giảng viên đã tham gia lịch bảo vệ khác trong cùng khung giờ.",
      "maDeTai": 1
    }
  ]
}
```

### E2. Chỉnh tay hợp lệ

`PUT /api/research-operations/defense/schedules/5` bởi `240000000101` → **HTTP 200**

Yêu cầu:
```json
{
  "phienBan": 1,
  "maPhong": 2,
  "phongBaoVe": null,
  "thoiGianBatDau": "2026-12-06T09:00:00Z",
  "thoiGianKetThuc": "2026-12-06T10:00:00Z"
}
```

Trả về:
```json
{
  "maLich": 5,
  "maHoiDong": 1,
  "tenHoiDong": "Hội đồng 1 - Công nghệ phần mềm",
  "maDeTai": 1,
  "tenDeTai": "[DEMO-01] Hệ thống gợi ý lộ trình học tập cá nhân hóa bằng mô hình ngôn ngữ lớn",
  "trangThaiDeTai": "DuDieuKienBaoVe",
  "maPhong": 2,
  "phongBaoVe": "[DEMO] P.A102",
  "thoiGianBatDau": "2026-12-06T09:00:00+00:00",
  "thoiGianKetThuc": "2026-12-06T10:00:00+00:00",
  "lanBaoVe": 1,
  "phienBan": 2,
  "trangThaiLich": "DuKien"
}
```

### F. Đề tài 2 rút sau khi đã có lịch nháp

Kết quả truy vấn database:
```
2|Rut
```

### G1. Duyệt lịch cả đợt: bỏ qua đề tài không còn đủ điều kiện

`POST /api/research-operations/defense/schedules/approve` bởi `240000000101` → **HTTP 200**

Yêu cầu:
```json
{
  "maDot": 1
}
```

Trả về:
```json
{
  "message": "Đã duyệt 4 lịch chính thức, bỏ qua 1 lịch của đề tài không còn đủ điều kiện.",
  "count": 4,
  "skipped": [
    {
      "maLich": 6,
      "maDeTai": 2,
      "trangThaiDeTai": "Rut",
      "lyDo": "Đề tài đã chuyển sang trạng thái Rut, không còn đủ điều kiện xếp lịch."
    }
  ]
}
```

### G2. Trạng thái đề tài và lịch sau khi duyệt (đề tài | trạng thái đề tài | trạng thái lịch | phiên bản)

Kết quả truy vấn database:
```
1|DaXepLichBaoVe|ChinhThuc|3
2|Rut|DaHuy|1
3|DaXepLichBaoVe|ChinhThuc|2
17|DaXepLichBaoVe|ChinhThuc|2
18|DaXepLichBaoVe|ChinhThuc|1
19|DaXepLichBaoVe|ChinhThuc|2
```

### G3. Số thông báo lịch bảo vệ chính thức đã tạo

Kết quả truy vấn database:
```
28
```

### H1. Bảng Kanban vẫn xem được

`GET /api/kanban/topics` bởi `24520001` → **HTTP 200**

Trả về:
```json
[
  {
    "maDeTai": 1,
    "tenDeTai": "[DEMO-01] Hệ thống gợi ý...",
    "truongNhom": "Lê Thịnh (24520001)",
    "tongTask": 12,
    "taskXong": 10,
    "tienDo": 83,
    "choDuyet": 0,
    "trangThaiDeTai": "DaXepLichBaoVe",
    "bangMo": false
  },
  {
    "maDeTai": 22,
    "tenDeTai": "[DEMO-24] Hệ thống tra c...",
    "truongNhom": "Lê Thịnh (24520001)",
    "tongTask": 0,
    "taskXong": 0,
    "tienDo": 0,
    "choDuyet": 0,
    "trangThaiDeTai": "HoanTat",
    "bangMo": false
  }
]
```

### H2. K08 vẫn hiện đề tài đã xếp lịch, chỉ đọc (mọi nút thao tác tắt)

`GET /api/final-reports/faculty/eligibility?roundId=1` bởi `240000000101` → **HTTP 200**

Trả về:
```json
{
  "maDot": 1,
  "nguongChenhLech": 2.0,
  "diemDat": 5.0,
  "tongHop": {
    "tong": 5,
    "chuaNop": 0,
    "choDuyet": 0,
    "choCham": 0,
    "choKhoaDuyet": 0,
    "duDieuKien": 5,
    "khongDuDieuKien": 0,
    "quaHan": 0
  },
  "items": [
    {
      "maDeTai": 1,
      "trangThaiDeTai": "DaXepLichBaoVe",
      "duDieuKien": true,
      "coTheDuyet": false,
      "coTheMoKhoa": false,
      "coTheGiaHan": false,
      "coTheKhongDuDieuKien": false
    },
    {
      "maDeTai": 3,
      "trangThaiDeTai": "DaXepLichBaoVe",
      "duDieuKien": true,
      "coTheDuyet": false,
      "coTheMoKhoa": false,
      "coTheGiaHan": false,
      "coTheKhongDuDieuKien": false
    },
    {
      "maDeTai": 17,
      "trangThaiDeTai": "DaXepLichBaoVe",
      "duDieuKien": true,
      "coTheDuyet": false,
      "coTheMoKhoa": false,
      "coTheGiaHan": false,
      "coTheKhongDuDieuKien": false
    },
    {
      "maDeTai": 18,
      "trangThaiDeTai": "DaXepLichBaoVe",
      "duDieuKien": true,
      "coTheDuyet": false,
      "coTheMoKhoa": false,
      "coTheGiaHan": false,
      "coTheKhongDuDieuKien": false
    },
    {
      "maDeTai": 19,
      "trangThaiDeTai": "DaXepLichBaoVe",
      "duDieuKien": true,
      "coTheDuyet": false,
      "coTheMoKhoa": false,
      "coTheGiaHan": false,
      "coTheKhongDuDieuKien": false
    }
  ]
}
```

### I1. Lịch trước khi đổi

Kết quả truy vấn database:
```
5|[DEMO] P.A102|2026-12-06 09:00:00+00|3
```

### I2. Thành viên Hội đồng gửi yêu cầu đổi lịch

`POST /api/research-operations/lecturer/schedule-requests` bởi `240000001005` → **HTTP 201**

Yêu cầu:
```json
{
  "maLich": 5,
  "lyDo": "Thành viên Hội đồng bận họp đột xuất, xin dời sang giờ khác.",
  "maPhong": 1,
  "phongBaoVe": null,
  "thoiGianBatDau": "2026-12-06T07:00:00Z",
  "thoiGianKetThuc": "2026-12-06T08:00:00Z"
}
```

Trả về:
```json
{
  "maYeuCau": 5,
  "message": "Đã gửi yêu cầu đến Khoa."
}
```

### I3. Khoa duyệt yêu cầu

`POST /api/research-operations/defense/schedule-requests/2/decide` bởi `240000000101` → **HTTP 409**

Yêu cầu:
```json
{
  "chapNhan": true,
  "ghiChu": "Đồng ý đổi giờ."
}
```

Trả về:
```json
{
  "message": "Không thể xử lý yêu cầu đổi lịch đã bắt đầu."
}
```

### I4. Lịch sau khi đổi

Kết quả truy vấn database:
```
[DEMO] P.A102|2026-12-06 09:00:00+00|3
```

### J1. Đề tài 3 đã bảo vệ lần 1 và được mở bảo vệ lại (trạng thái đề tài | trạng thái lịch | lần)

Kết quả truy vấn database:
```
DuDieuKienBaoVe|DaBaoVe|1
```

### J2. Xếp lịch lần bảo vệ 2: được phép

`POST /api/research-operations/defense/schedules/drafts` bởi `240000000101` → **HTTP 201**

Yêu cầu:
```json
{
  "maHoiDong": 3,
  "maDeTai": 3,
  "maPhong": 1,
  "thoiGianBatDau": "2026-12-06T03:00:00Z",
  "thoiGianKetThuc": "2026-12-06T04:00:00Z"
}
```

Trả về:
```json
{
  "maLich": 10,
  "hopLe": true,
  "errors": []
}
```

### J3. Các lượt bảo vệ của đề tài 3 (lần | trạng thái | đã chốt điểm)

Kết quả truy vấn database:
```
1|DaBaoVe|t
2|DuKien|f
```

## 3. So với luồng nghiệp vụ gốc của nhóm (Nhóm 6, UC-31 đến UC-33)

Luồng gốc: Thành lập Hội đồng → phân công thành viên → xếp lịch bảo vệ → kiểm tra xung đột → Khoa duyệt lịch → thông báo lịch chính thức → đề tài sang "Đã xếp lịch bảo vệ"; phát sinh sau duyệt thì giảng viên gửi yêu cầu, Khoa duyệt, hệ thống cập nhật và kiểm tra lại.

### 3.1. Từng bước của luồng gốc

| # | Bước gốc | Hiện tại | Đánh giá |
|---|---|---|---|
| 1 | Khoa lập Hội đồng: 1 Chủ tịch, 1 Thư ký, Ủy viên đủ tối thiểu theo cấu hình đợt | `DefenseCommitteeService` (tạo, sửa, xóa, kiểm tra sẵn sàng). Số Ủy viên tối thiểu = `max(1, max(3, sotvhoidongtoithieu) − 2)`. Không xóa được Hội đồng đang có lịch | Khớp |
| 2 | Chặn GVHD vào Hội đồng của đề tài mình hướng dẫn | Hội đồng gắn với đợt chứ chưa gắn đề tài, nên lập Hội đồng có GVHD vẫn được; **chặn khi xếp lịch** (`GVHD_HOIDONG`, bước C) | Khớp về hiệu quả |
| 3 | Đầu vào xếp lịch tự động: đề tài đủ điều kiện, giảng viên rảnh theo khung giờ, phòng trống | Đề tài `DuDieuKienBaoVe`; bảng **phòng**, **khung giờ phòng** (Khoa nhập), **lịch rảnh** (giảng viên tự khai báo) | Khớp, có bổ sung màn hình quản lý phòng và lịch rảnh |
| 4 | Ghép GV, Đề tài, Phòng, Giờ và kiểm tra 3 ràng buộc | `ScheduleConstraintChecker`: GVHD không ngồi Hội đồng (`GVHD_HOIDONG`); giảng viên không trùng giờ ở hai lịch (`GV_TRUNG_GIO`, kiểm cả GVHD); không trùng phòng cùng giờ (`PHONG_TRUNG_GIO`). Thêm `THIEU_GV_RANH`, `THIEU_VI_TRI` | Khớp, chặt hơn gốc |
| 5 | Xem trước, liệt kê lỗi, chỉnh tay, kiểm tra lại toàn bộ | Lập nháp trả `hopLe` và `errors`; chỉnh tay kiểm lại; duyệt kiểm lại toàn bộ; `phienBan` chống hai người ghi đè | Khớp |
| 6 | Khoa duyệt, thông báo lịch chính thức, đề tài sang "Đã xếp lịch bảo vệ" | Duyệt cả đợt, thông báo qua `NotificationSender` (có mã sự kiện chống trùng, thử lại tối đa 3 lần, danh sách thất bại cho Khoa). **Sau khi sửa**: chỉ duyệt đề tài còn đủ điều kiện, đề tài rút hoặc hủy bị bỏ qua | Khớp sau khi sửa |
| 7 | Sau duyệt: GV bận, đổi phòng, vắng mặt thì GV gửi yêu cầu, Khoa duyệt, hệ thống cập nhật, kiểm tra lại, thông báo lại | Yêu cầu đổi giờ và phòng (thành viên Hội đồng hoặc GVHD gửi, lý do từ 10 ký tự), Khoa duyệt hoặc từ chối, tự kiểm tra lại ràng buộc (vi phạm thì tự từ chối), thông báo lại, không đổi được lịch đã bắt đầu | **Thiếu một phần**: chưa có "vắng mặt, thay thành viên Hội đồng" |
| 8 | Bảo vệ lại quay về Nhóm 6 | Lịch của lượt trước đã chốt điểm không còn chặn lịch mới; mỗi lượt có `lanBaoVe` riêng (bước J) | Khớp sau khi sửa; phần mở lượt bảo vệ lại thuộc nhánh chấm điểm, chưa chạy cùng nhau |

### 3.2. Ma trận phân quyền của bảng use case

| UC | SV | GV | Khoa | Admin | Hiện tại |
|---|---|---|---|---|---|
| UC-31 Thành lập Hội đồng | không | Xem | CRUD | Xem | SV không có endpoint nào (đúng); GV xem Hội đồng của mình (`lecturer/committees`); Khoa đủ CRUD; **Admin chưa có quyền xem** |
| UC-32 Tự động xếp lịch | không | Xem | Chạy, chỉnh tay, duyệt | Xem | GV xem lịch của mình (`lecturer/schedules`); Khoa chạy tự động, lập và chỉnh tay, xóa nháp, duyệt; **Admin chưa có quyền xem** |
| UC-33 Quản lý ngoại lệ lịch | không | Tạo yêu cầu, xem | Duyệt, sửa | Xem | GV gửi và xem yêu cầu của mình; Khoa duyệt và áp dụng; **Admin chưa có quyền xem** |

Mọi endpoint của Khoa hiện chỉ cho vai trò `Khoa`, nên cột Admin chưa đạt. Muốn đạt cần đổi `[Authorize]` của các hàm đọc thành `Khoa,Admin` và thêm route cho Admin.

### 3.3. Phần làm thêm so với gốc

- Quản lý **phòng** và **khung giờ phòng**, **lịch rảnh giảng viên** (cần thiết để xếp tự động).
- **Lịch sử** xếp lịch (từ nhật ký), xem lại theo trang.
- **Phiên bản** lịch để chống ghi đè đồng thời.
- Danh sách **thông báo gửi lỗi** và gửi lại.

### 3.4. Thuật toán xếp tự động (để trả lời vấn đáp)

Tham lam, chọn chỗ đầu tiên hợp lệ (`DefenseSchedulingService.CreateAutoDraftsAsync`): với mỗi đề tài `DuDieuKienBaoVe` chưa có lịch mở, duyệt các Hội đồng đủ vị trí theo mã, rồi duyệt các ô một giờ theo thời gian (cắt từ khung giờ phòng bằng `EnumerateOneHourSlots`), gặp ô đầu tiên không có xung đột thì tạo lịch nháp. Không cân bằng tải giữa các Hội đồng và không tối ưu số phòng. Đề tài nào không xếp được thì trả danh sách lỗi cụ thể trong `unresolved`.

## 4. Những gì đã sửa trong nhánh này

| Vấn đề | Sửa |
|---|---|
| `DaXepLichBaoVe` không nằm trong danh sách trạng thái | Thêm vào `ExecutionStartedStatuses` (Kanban, tài liệu vẫn xem được); **không** thêm vào `LockedStatuses` (đề tài đã có lịch không nhận ngoại lệ) |
| GVPB mất quyền đọc báo cáo sau khi xếp lịch | Thêm vào `TopicAccess.ReviewerMayRead`; K08 và danh sách chấm của giảng viên vẫn hiện đề tài |
| Duyệt cả đợt ghi đè trạng thái đề tài đã rút | `ApproveAsync` chỉ duyệt đề tài còn `DuDieuKienBaoVe`, hủy lịch nháp của đề tài khác, trả `skipped` |
| Lịch của lượt bảo vệ trước chặn lịch bảo vệ lại | Kiểm tra "đã có lịch" chỉ tính lịch chưa chốt điểm |
| Đề tài đã có lịch chính thức từ trước vẫn ở `DuDieuKienBaoVe` | Migration `BackfillScheduledTopicStatus` (chỉ sửa dữ liệu) |
| Lịch nháp cũ không gắn phòng chặn duyệt cả đợt | Seed dọn lịch nháp không có phòng (`scripts/seed_xep_lich.sql`) |
| Chưa có test | `DefenseSchedulingPoliciesTests` (36 ca), thêm vào test wiring frontend |

## 5. Còn lại cho nhóm quyết

- Quyền xem của **Admin** ở UC-31 đến UC-33 (mục 3.2).
- Luồng **vắng mặt, thay thành viên Hội đồng** sau khi duyệt (bước 7 của luồng gốc).
- Duyệt lịch hiện **tất cả hoặc không**: một lịch xung đột chặn cả đợt. Đúng theo luồng gốc ("chỉnh tay rồi duyệt"), nhưng có thể cho duyệt từng Hội đồng.
- Không có đường **hủy lịch chính thức** và đưa đề tài về `DuDieuKienBaoVe`.
- GVPB chấm báo cáo vẫn được ngồi Hội đồng của chính đề tài đó (luồng gốc chỉ cấm GVHD). Giữ nguyên theo gốc, nhóm có thể bổ sung nếu muốn.
- Chưa có test cho `ScheduleConstraintChecker` và các service ghi database (đã test phần luật thuần).
