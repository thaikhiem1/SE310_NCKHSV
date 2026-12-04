# Dữ liệu mẫu: Khoa duyệt cho bảo vệ theo điểm đạt và ngưỡng lệch

Dữ liệu dưới đây là kết quả trả về thật của API (không viết tay), chạy trên bản sao database với ba đề tài demo (`[DEMO-01..03]`, script `scripts/seed_bao_cao_cuoi_ky.sql`). Cấu hình đợt lúc chạy: **điểm đạt `diemDat` = 5.00**, **ngưỡng lệch `nguongChenhLech` = 2.00**.

Tài khoản: Khoa `240000000101`, GVPB `240000001003`, GVHD `240000001001` (đề tài 1, 2) và `240000001002` (đề tài 3). Mật khẩu chung xem `scripts/seed_nguoidung.sql`. Đề tài đã được nộp báo cáo, GVHD duyệt và Khoa phân công GVPB trước khi chấm.

## Bốn kết luận

| Đề tài | Điểm GVHD | Điểm GVPB | Lệch | Kết luận (`ketLuan`) | `canLyDo` | `coTheDuyet` |
|---|---|---|---|---|---|---|
| DEMO-01 (1) | 7.0 | 6.5 | 0.5 | `DongThuan` | false | true |
| DEMO-02 (2) | 5.5 | 4.5 | 1.0 | `BatDongKetLuan` | true | true |
| DEMO-03 (3) | 9.0 | 5.5 | 3.5 | `LechLon` | true | true |
| DEMO-03 (3), sau chấm lại | 4.0 | 3.5 | 0.5 | `CungKhongDat` | false | **false** |

Đề tài 2 lệch chỉ 1.0 (trong ngưỡng) nhưng một người đạt, một người không đạt, nên vẫn bắt buộc lý do. Đây là trường hợp mà riêng ngưỡng lệch không bắt được.

## Các lần gọi theo thứ tự

| # | HTTP | Gọi | Ghi chú |
|---|---|---|---|
| 0 | 200 | `PUT /topics/1/grading` | Đề tài 1 (dong thuan): GVHD chốt điểm 7.0 |
| 1 | 200 | `PUT /topics/1/grading` | Đề tài 1 (dong thuan): GVPB chốt điểm 6.5 (người chốt sau, đủ hai điểm: choKhoaDuyet=true) |
| 2 | 200 | `PUT /topics/2/grading` | Đề tài 2 (bat dong ket luan): GVHD chốt điểm 5.5 |
| 3 | 200 | `PUT /topics/2/grading` | Đề tài 2 (bat dong ket luan): GVPB chốt điểm 4.5 (người chốt sau, đủ hai điểm: choKhoaDuyet=true) |
| 4 | 200 | `PUT /topics/3/grading` | Đề tài 3 (lech lon): GVHD chốt điểm 9.0 |
| 5 | 200 | `PUT /topics/3/grading` | Đề tài 3 (lech lon): GVPB chốt điểm 5.5 (người chốt sau, đủ hai điểm: choKhoaDuyet=true) |
| 6 | 200 | `GET /faculty/eligibility?roundId=1` | K08: danh sách sau khi cả ba đề tài đủ hai điểm (trường ketLuan, canLyDo, coTheDuyet) |
| 7 | 422 | `POST /faculty/topics/2/approve-defense` | Bất đồng kết luận, không có lý do: bị từ chối (422) |
| 8 | 422 | `POST /faculty/topics/3/approve-defense` | Lệch lớn, không có lý do: bị từ chối (422) |
| 9 | 200 | `POST /faculty/topics/1/approve-defense` | Đồng thuận, không cần lý do: duyệt thành công |
| 10 | 409 | `POST /faculty/topics/1/approve-defense` | Duyệt lần hai cùng đề tài: bị từ chối (409) |
| 11 | 200 | `POST /faculty/topics/2/approve-defense` | Bất đồng kết luận, có lý do: duyệt thành công |
| 12 | 422 | `POST /faculty/topics/3/reopen-score` | Mở khóa không có lý do: bị từ chối (422) |
| 13 | 200 | `POST /faculty/topics/3/reopen-score` | Mở khóa điểm GVHD của đề tài 3 |
| 14 | 200 | `PUT /topics/3/grading` | GVHD chấm lại 4.0 và chốt |
| 15 | 200 | `POST /faculty/topics/3/reopen-score` | Mở khóa điểm GVPB của đề tài 3 |
| 16 | 200 | `PUT /topics/3/grading` | GVPB chấm lại 3.5 và chốt (cùng không đạt) |
| 17 | 409 | `POST /faculty/topics/3/approve-defense` | Cùng không đạt: không duyệt được dù có lý do (409) |
| 18 | 200 | `GET /faculty/eligibility?roundId=1` | K08: sau khi đề tài 1, 2 đã duyệt và đề tài 3 cùng không đạt |

## Dữ liệu trả về chi tiết

### 0. Người chấm đầu chốt: chưa đủ hai điểm (`choKhoaDuyet` = false)

`PUT /api/final-reports/topics/1/grading` bởi `240000001001` → **HTTP 200**

Yêu cầu:
```json
{
  "diemSo": 7.0,
  "nhanXet": "Nhận xét quá trình thực hiện.",
  "chot": true
}
```

Trả về:
```json
{
  "view": {
    "maDeTai": 1,
    "tenDeTai": "[DEMO-01] Hệ thống gợi ý lộ tr...",
    "trangThaiDeTai": "ChoChamBaoCaoCuoiKy",
    "trangThaiBaoCao": "DaDuyet",
    "vai": "GVHD",
    "coTheCham": false,
    "lyDoKhongCham": "Điểm đã chốt, không sửa được nữa.",
    "hanCham": "2026-12-22T11:35:01.981708+00:00",
    "daGiaHanCham": false,
    "gvhdDaChot": true,
    "gvpbDaChot": false,
    "gvhd": "Nguyễn Văn An (240000001001)",
    "gvpb": "Phạm Quốc Dũng (240000001003)",
    "diemCuaToi": {
      "loai": "DiemGVHD",
      "diemSo": 7.0,
      "nhanXet": "Nhận xét quá trình thực hiện.",
      "daChot": true,
      "thoiGianNhap": "2026-12-02T11:35:16.11944+00:00",
      "thoiGianChot": "2026-12-02T11:35:16.11944+00:00",
      "nguoiCham": "Nguyễn Văn An"
    },
    "diemGVHD": null,
    "diemGVPB": null
  },
  "choKhoaDuyet": false
}
```

### 1. Người chấm sau chốt: đủ hai điểm, đề tài vẫn ở `ChoChamBaoCaoCuoiKy` (`choKhoaDuyet` = true)

`PUT /api/final-reports/topics/1/grading` bởi `240000001003` → **HTTP 200**

Yêu cầu:
```json
{
  "diemSo": 6.5,
  "nhanXet": "Nhận xét báo cáo cuối kỳ.",
  "chot": true
}
```

Trả về:
```json
{
  "view": {
    "maDeTai": 1,
    "tenDeTai": "[DEMO-01] Hệ thống gợi ý lộ tr...",
    "trangThaiDeTai": "ChoChamBaoCaoCuoiKy",
    "trangThaiBaoCao": "DaDuyet",
    "vai": "GVPB",
    "coTheCham": false,
    "lyDoKhongCham": "Điểm đã chốt, không sửa được nữa.",
    "hanCham": "2026-12-22T11:35:01.981708+00:00",
    "daGiaHanCham": false,
    "gvhdDaChot": true,
    "gvpbDaChot": true,
    "gvhd": "Nguyễn Văn An (240000001001)",
    "gvpb": "Phạm Quốc Dũng (240000001003)",
    "diemCuaToi": {
      "loai": "DiemGVPB",
      "diemSo": 6.5,
      "nhanXet": "Nhận xét báo cáo cuối kỳ.",
      "daChot": true,
      "thoiGianNhap": "2026-12-02T11:35:16.332835+00:00",
      "thoiGianChot": "2026-12-02T11:35:16.332835+00:00",
      "nguoiCham": "Phạm Quốc Dũng"
    },
    "diemGVHD": null,
    "diemGVPB": null
  },
  "choKhoaDuyet": true
}
```

### 6. K08: danh sách chờ Khoa duyệt (chỉ hiện đề tài 1 đến 3; các đề tài khác của đợt đã lược bớt)

`GET /api/final-reports/faculty/eligibility?roundId=1` bởi `240000000101` → **HTTP 200**

Trả về:
```json
{
  "maDot": 1,
  "nguongChenhLech": 2.0,
  "diemDat": 5.0,
  "tongHop": {
    "tong": 6,
    "chuaNop": 0,
    "choDuyet": 0,
    "choCham": 0,
    "choKhoaDuyet": 3,
    "duDieuKien": 3,
    "khongDuDieuKien": 0,
    "quaHan": 0
  },
  "items": [
    {
      "maDeTai": 1,
      "tenDeTai": "[DEMO-01] Hệ thống gợi ý lộ trình học tập cá nhân hóa bằng mô hình ngôn ngữ lớn",
      "truongNhom": "Lê Thịnh (24520001)",
      "gvhd": "Nguyễn Văn An (240000001001)",
      "gvpb": "Phạm Quốc Dũng (240000001003)",
      "trangThaiDeTai": "ChoChamBaoCaoCuoiKy",
      "trangThaiBaoCao": "DaDuyet",
      "soLanNop": 1,
      "soLanToiDa": 3,
      "nopMuon": false,
      "hanNop": "2026-12-22T11:35:01.981708+00:00",
      "giaHanNop": false,
      "hanChamGVHD": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVHD": false,
      "hanChamGVPB": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVPB": false,
      "trangThaiDiemGVHD": "DaChot",
      "trangThaiDiemGVPB": "DaChot",
      "diemGVHD": 7.0,
      "diemGVPB": 6.5,
      "quaHanNop": false,
      "quaHanCham": false,
      "coTheGiaHan": true,
      "coTheKhongDuDieuKien": true,
      "duDieuKien": false,
      "choKhoaDuyet": true,
      "doLech": 0.5,
      "vuotNguong": false,
      "ketLuan": "DongThuan",
      "canLyDo": false,
      "coTheDuyet": true,
      "coTheMoKhoa": true
    },
    {
      "maDeTai": 2,
      "tenDeTai": "[DEMO-02] Nền tảng phát hiện bất thường giao dịch tài chính thời gian thực",
      "truongNhom": "Trần Quốc Huy (24520003)",
      "gvhd": "Nguyễn Văn An (240000001001)",
      "gvpb": "Phạm Quốc Dũng (240000001003)",
      "trangThaiDeTai": "ChoChamBaoCaoCuoiKy",
      "trangThaiBaoCao": "DaDuyet",
      "soLanNop": 1,
      "soLanToiDa": 3,
      "nopMuon": false,
      "hanNop": "2026-12-22T11:35:01.981708+00:00",
      "giaHanNop": false,
      "hanChamGVHD": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVHD": false,
      "hanChamGVPB": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVPB": false,
      "trangThaiDiemGVHD": "DaChot",
      "trangThaiDiemGVPB": "DaChot",
      "diemGVHD": 5.5,
      "diemGVPB": 4.5,
      "quaHanNop": false,
      "quaHanCham": false,
      "coTheGiaHan": true,
      "coTheKhongDuDieuKien": true,
      "duDieuKien": false,
      "choKhoaDuyet": true,
      "doLech": 1.0,
      "vuotNguong": false,
      "ketLuan": "BatDongKetLuan",
      "canLyDo": true,
      "coTheDuyet": true,
      "coTheMoKhoa": true
    },
    {
      "maDeTai": 3,
      "tenDeTai": "[DEMO-03] Ứng dụng thị giác máy tính kiểm định chất lượng linh kiện bán dẫn",
      "truongNhom": "Phạm Gia Bảo (24520005)",
      "gvhd": "Lê Thị Cẩm (240000001002)",
      "gvpb": "Phạm Quốc Dũng (240000001003)",
      "trangThaiDeTai": "ChoChamBaoCaoCuoiKy",
      "trangThaiBaoCao": "DaDuyet",
      "soLanNop": 1,
      "soLanToiDa": 3,
      "nopMuon": false,
      "hanNop": "2026-12-22T11:35:01.981708+00:00",
      "giaHanNop": false,
      "hanChamGVHD": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVHD": false,
      "hanChamGVPB": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVPB": false,
      "trangThaiDiemGVHD": "DaChot",
      "trangThaiDiemGVPB": "DaChot",
      "diemGVHD": 9.0,
      "diemGVPB": 5.5,
      "quaHanNop": false,
      "quaHanCham": false,
      "coTheGiaHan": true,
      "coTheKhongDuDieuKien": true,
      "duDieuKien": false,
      "choKhoaDuyet": true,
      "doLech": 3.5,
      "vuotNguong": true,
      "ketLuan": "LechLon",
      "canLyDo": true,
      "coTheDuyet": true,
      "coTheMoKhoa": true
    }
  ]
}
```

### 7. Bất đồng kết luận, thiếu lý do

`POST /api/final-reports/faculty/topics/2/approve-defense` bởi `240000000101` → **HTTP 422**

Yêu cầu:
```json
{
  "lyDo": ""
}
```

Trả về:
```json
{
  "message": "Một người chấm đạt, một người không đạt. Cần nhập lý do khi duyệt."
}
```

### 8. Lệch lớn, thiếu lý do

`POST /api/final-reports/faculty/topics/3/approve-defense` bởi `240000000101` → **HTTP 422**

Yêu cầu:
```json
{
  "lyDo": ""
}
```

Trả về:
```json
{
  "message": "Hai điểm lệch nhau vượt ngưỡng của đợt. Cần nhập lý do khi duyệt."
}
```

### 9. Đồng thuận, duyệt không cần lý do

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

### 10. Duyệt lần hai

`POST /api/final-reports/faculty/topics/1/approve-defense` bởi `240000000101` → **HTTP 409**

Yêu cầu:
```json
{
  "lyDo": ""
}
```

Trả về:
```json
{
  "message": "Chỉ duyệt cho bảo vệ khi đề tài đang chờ chấm báo cáo cuối kỳ."
}
```

### 11. Bất đồng kết luận, duyệt kèm lý do

`POST /api/final-reports/faculty/topics/2/approve-defense` bởi `240000000101` → **HTTP 200**

Yêu cầu:
```json
{
  "lyDo": "Đã xem lại nhận xét của cả hai, đề tài hoàn thiện sản phẩm tốt."
}
```

Trả về:
```json
{
  "message": "Đã duyệt đề tài đủ điều kiện bảo vệ."
}
```

### 12. Mở khóa không có lý do

`POST /api/final-reports/faculty/topics/3/reopen-score` bởi `240000000101` → **HTTP 422**

Yêu cầu:
```json
{
  "loai": "DiemGVHD",
  "lyDo": ""
}
```

Trả về:
```json
{
  "message": "Cần nhập lý do mở khóa điểm."
}
```

### 13. Mở khóa điểm GVHD

`POST /api/final-reports/faculty/topics/3/reopen-score` bởi `240000000101` → **HTTP 200**

Yêu cầu:
```json
{
  "loai": "DiemGVHD",
  "lyDo": "Lệch điểm lớn, đề nghị GVHD xem lại."
}
```

Trả về:
```json
{
  "canGradeNow": true,
  "message": "Đã mở khóa điểm."
}
```

### 17. Cùng không đạt: không duyệt được

`POST /api/final-reports/faculty/topics/3/approve-defense` bởi `240000000101` → **HTTP 409**

Yêu cầu:
```json
{
  "lyDo": "Cho bảo vệ"
}
```

Trả về:
```json
{
  "message": "Cả hai điểm đều dưới điểm đạt của đợt nên không duyệt cho bảo vệ được. Hãy mở khóa điểm để chấm lại hoặc xác định không đủ điều kiện."
}
```

### 18. K08 sau cùng: đề tài 1, 2 đã duyệt, đề tài 3 cùng không đạt

`GET /api/final-reports/faculty/eligibility?roundId=1` bởi `240000000101` → **HTTP 200**

Trả về:
```json
{
  "maDot": 1,
  "nguongChenhLech": 2.0,
  "diemDat": 5.0,
  "tongHop": {
    "tong": 6,
    "chuaNop": 0,
    "choDuyet": 0,
    "choCham": 0,
    "choKhoaDuyet": 1,
    "duDieuKien": 5,
    "khongDuDieuKien": 0,
    "quaHan": 0
  },
  "items": [
    {
      "maDeTai": 3,
      "tenDeTai": "[DEMO-03] Ứng dụng thị giác máy tính kiểm định chất lượng linh kiện bán dẫn",
      "truongNhom": "Phạm Gia Bảo (24520005)",
      "gvhd": "Lê Thị Cẩm (240000001002)",
      "gvpb": "Phạm Quốc Dũng (240000001003)",
      "trangThaiDeTai": "ChoChamBaoCaoCuoiKy",
      "trangThaiBaoCao": "DaDuyet",
      "soLanNop": 1,
      "soLanToiDa": 3,
      "nopMuon": false,
      "hanNop": "2026-12-22T11:35:01.981708+00:00",
      "giaHanNop": false,
      "hanChamGVHD": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVHD": false,
      "hanChamGVPB": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVPB": false,
      "trangThaiDiemGVHD": "DaChot",
      "trangThaiDiemGVPB": "DaChot",
      "diemGVHD": 4.0,
      "diemGVPB": 3.5,
      "quaHanNop": false,
      "quaHanCham": false,
      "coTheGiaHan": true,
      "coTheKhongDuDieuKien": true,
      "duDieuKien": false,
      "choKhoaDuyet": true,
      "doLech": 0.5,
      "vuotNguong": false,
      "ketLuan": "CungKhongDat",
      "canLyDo": false,
      "coTheDuyet": false,
      "coTheMoKhoa": true
    },
    {
      "maDeTai": 1,
      "tenDeTai": "[DEMO-01] Hệ thống gợi ý lộ trình học tập cá nhân hóa bằng mô hình ngôn ngữ lớn",
      "truongNhom": "Lê Thịnh (24520001)",
      "gvhd": "Nguyễn Văn An (240000001001)",
      "gvpb": "Phạm Quốc Dũng (240000001003)",
      "trangThaiDeTai": "DuDieuKienBaoVe",
      "trangThaiBaoCao": "DaDuyet",
      "soLanNop": 1,
      "soLanToiDa": 3,
      "nopMuon": false,
      "hanNop": "2026-12-22T11:35:01.981708+00:00",
      "giaHanNop": false,
      "hanChamGVHD": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVHD": false,
      "hanChamGVPB": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVPB": false,
      "trangThaiDiemGVHD": "DaChot",
      "trangThaiDiemGVPB": "DaChot",
      "diemGVHD": 7.0,
      "diemGVPB": 6.5,
      "quaHanNop": false,
      "quaHanCham": false,
      "coTheGiaHan": false,
      "coTheKhongDuDieuKien": false,
      "duDieuKien": true,
      "choKhoaDuyet": false,
      "doLech": null,
      "vuotNguong": false,
      "ketLuan": null,
      "canLyDo": false,
      "coTheDuyet": false,
      "coTheMoKhoa": false
    },
    {
      "maDeTai": 2,
      "tenDeTai": "[DEMO-02] Nền tảng phát hiện bất thường giao dịch tài chính thời gian thực",
      "truongNhom": "Trần Quốc Huy (24520003)",
      "gvhd": "Nguyễn Văn An (240000001001)",
      "gvpb": "Phạm Quốc Dũng (240000001003)",
      "trangThaiDeTai": "DuDieuKienBaoVe",
      "trangThaiBaoCao": "DaDuyet",
      "soLanNop": 1,
      "soLanToiDa": 3,
      "nopMuon": false,
      "hanNop": "2026-12-22T11:35:01.981708+00:00",
      "giaHanNop": false,
      "hanChamGVHD": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVHD": false,
      "hanChamGVPB": "2026-12-22T11:35:01.981708+00:00",
      "giaHanChamGVPB": false,
      "trangThaiDiemGVHD": "DaChot",
      "trangThaiDiemGVPB": "DaChot",
      "diemGVHD": 5.5,
      "diemGVPB": 4.5,
      "quaHanNop": false,
      "quaHanCham": false,
      "coTheGiaHan": false,
      "coTheKhongDuDieuKien": false,
      "duDieuKien": true,
      "choKhoaDuyet": false,
      "doLech": null,
      "vuotNguong": false,
      "ketLuan": null,
      "canLyDo": false,
      "coTheDuyet": false,
      "coTheMoKhoa": false
    }
  ]
}
```

## Thông báo và nhật ký sinh ra

- **Khi người chấm sau chốt**, mỗi tài khoản Khoa nhận thông báo "Đề tài chờ duyệt cho bảo vệ". Đồng thuận thì không có câu cảnh báo; các trường hợp khác nối thêm câu kết luận:
  - Bất đồng: "Một người chấm đạt, một người không đạt. Cần xem lại trước khi duyệt."
  - Lệch lớn: "Hai điểm lệch nhau vượt ngưỡng của đợt. Cần xem lại trước khi duyệt."
  - Cùng không đạt: "Cả hai điểm đều dưới điểm đạt của đợt. Khoa cần mở khóa điểm để chấm lại hoặc xác định không đủ điều kiện."
- **Khi Khoa duyệt**, nhóm, GVHD và GVPB nhận "Đề tài đủ điều kiện bảo vệ" (không kèm điểm).
- **Khi Khoa mở khóa**, người chấm nhận "Khoa mở khóa điểm để chấm lại" kèm lý do.
- **Nhật ký hệ thống** (`nhatkyhethong`): `DuHaiDiemChoKhoaDuyet` (độ lệch, ngưỡng, điểm đạt, kết luận), `KhoaDuyetDuDieuKienBaoVe` (hai điểm, kết luận, lý do), `MoKhoaDiemGVHD` hoặc `MoKhoaDiemGVPB` (giá trị cũ đã chốt ở cột giá trị cũ, lý do).
