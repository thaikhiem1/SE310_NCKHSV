# Bộ demo hoàn chỉnh: từ đăng ký đề tài đến xếp lịch bảo vệ

Chỉ dùng trên database local/test. Một lệnh (từ thư mục gốc repo) sao lưu, xóa và dựng lại toàn bộ database, rồi chạy kịch bản qua API thật:

```powershell
python scripts/demo/reset_demo.py --yes
```

Cần Docker container `nckh-postgres` đang chạy, dotnet SDK + `dotnet-ef`, Python 3. Bản sao lưu nằm ở `~/nckh-db-backups/`. Mật khẩu mọi tài khoản demo: `Pass@123`.

Các bước: sao lưu → xóa/tạo DB → migration → `seed_2452_demo.sql`, `seed_2452_demo_data.sql`, `seed_demo_hoan_chinh.sql` (phòng, khung giờ, lịch rảnh, Hội đồng, mở các mốc) → khởi động API tạm → `demo_driver.py` → tắt API.

## Kịch bản chính (đề tài mới, đi hết luồng bằng API)

| Bước | Ai làm | Kết quả |
|---|---|---|
| Lập nhóm, mời, chấp nhận | SV 24520043 (nhóm trưởng), 24520044, 24520045 | Nhóm 3 người |
| Đề xuất đề tài, chọn GVHD, GVHD nhận, Khoa duyệt | + GVHD 240000001007, Khoa 240000000101 | `ChoNopDeCuong` |
| Đề cương: nộp, GVHD đạt, Khoa gán GVPB 240000001008, GVPB đạt, Khoa xác nhận, hai bên xác nhận | | `DangThucHien` |
| Kanban: milestone, sprint, 3 task đủ vòng, kết thúc sprint | | Tiến độ 100% |
| Báo cáo giữa kỳ, báo cáo cuối kỳ, GVHD duyệt, chấm điểm 8.0 / 7.5, Khoa duyệt cho bảo vệ | | `DuDieuKienBaoVe` |
| Xếp lịch tự động, chỉnh tay, Khoa duyệt cả đợt | Hội đồng 240000001004 (Chủ tịch), 005 (Thư ký), 006 (Ủy viên) | `DaXepLichBaoVe` |

## Các đề tài còn lại (mỗi cái một tình huống)

| Đề tài | Tình huống | Trạng thái cuối |
|---|---|---|
| DEMO-01 | Đã xếp lịch, Khoa chấp nhận một yêu cầu đổi lịch (lịch lên phiên bản 3) | `DaXepLichBaoVe` |
| DEMO-17 | Đã xếp lịch, có yêu cầu đổi lịch đang chờ Khoa | `DaXepLichBaoVe` |
| DEMO-19 | Đủ điều kiện nhưng cố ý chưa xếp lịch | `DuDieuKienBaoVe` |
| DEMO-18 | Điểm GVHD 9.5, GVPB 5.0: lệch lớn, chờ Khoa quyết định | `ChoChamBaoCaoCuoiKy` |
| DEMO-03 | GVHD đã chấm, chờ GVPB chấm | `ChoChamBaoCaoCuoiKy` |
| DEMO-02 | GVHD yêu cầu sửa báo cáo cuối kỳ, nhóm nộp lại | `DangThucHien` |
| DEMO-04..16, 20..24 | Dữ liệu nền của `seed_2452_demo*.sql` (nhiều trạng thái khác) | giữ nguyên |

Sinh viên 24520046..48 chưa vào nhóm nào, dùng để demo bước đăng ký từ đầu.

## Lưu ý

- File trong MinIO của lần chạy trước không bị xóa; kịch bản dùng bucket `nckh-files-demo`.
- Database được dựng bằng migration của nhánh `feature/hoidong-xeplich`; đổi code về nhánh không có các migration này thì DB không khớp.
- `scripts/seed_xep_lich.sql` và `scripts/seed_bao_cao_cuoi_ky.sql` là bộ seed rời cũ, không cần khi dùng bộ này.
