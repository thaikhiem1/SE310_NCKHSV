"""Kịch bản demo hoàn chỉnh: từ đăng ký đề tài đến xếp lịch bảo vệ, gọi API thật.
Điều kiện: API chạy ở http://localhost:5190, DB đã nạp seed_2452_demo*.sql và seed_demo_hoan_chinh.sql."""
from lib import *

KHOA = "240000000101"
FR, RO = "/final-reports", "/research-operations"
rnd = int(sql("select madot from dotdangky where trangthai='DaKichHoat' and not daxoa order by madot desc limit 1")[0])


def board(who, tid):
    return call(who, "GET", f"/kanban/topics/{tid}/board", expect=200)[1]


def final_flow(tid, leader, gvhd, gvpb, s_gvhd=None, s_gvpb=None, stop="approve", note=""):
    """stop: 'submit' (nộp, chờ GVHD) | 'revise' (GVHD yêu cầu sửa) | 'grading' (chờ GVPB) | 'khoa' (chờ Khoa duyệt) | 'approve'."""
    call(leader, "POST", f"{FR}/topics/{tid}/submit", files={"file": ("bao-cao.pdf", PDF, "application/pdf"), "sourceCode": ("source.zip", ZIP, "application/zip")}, expect=200, note=f"{note} nộp báo cáo cuối kỳ")
    if stop == "submit":
        return
    if stop == "revise":
        call(gvhd, "POST", f"{FR}/topics/{tid}/review", {"ketQua": "YeuCauSua", "nhanXet": "Bổ sung phần đánh giá thực nghiệm."}, expect=200, note=f"{note} GVHD yêu cầu sửa")
        return
    call(gvhd, "POST", f"{FR}/topics/{tid}/review", {"ketQua": "Duyet", "nhanXet": "Đạt yêu cầu."}, expect=200, note=f"{note} GVHD duyệt")
    call(KHOA, "POST", f"{FR}/faculty/topics/{tid}/assign-reviewer", {"maGiangVien": uid(gvpb), "lyDo": "Phân công chấm báo cáo"}, expect=200, note=f"{note} gán GVPB")
    call(gvhd, "PUT", f"{FR}/topics/{tid}/grading", {"diemSo": s_gvhd, "nhanXet": "Quá trình thực hiện tốt.", "chot": True}, expect=200, note=f"{note} điểm GVHD")
    if stop == "grading":
        return
    call(gvpb, "PUT", f"{FR}/topics/{tid}/grading", {"diemSo": s_gvpb, "nhanXet": "Báo cáo đáp ứng yêu cầu.", "chot": True}, expect=200, note=f"{note} điểm GVPB")
    if stop == "approve":
        call(KHOA, "POST", f"{FR}/faculty/topics/{tid}/approve-defense", {"lyDo": ""}, expect=200, note=f"{note} K08 Khoa duyệt")


# ===== 1. Đề tài chính (hero): đăng ký → đề cương → thực hiện → Kanban → giữa kỳ → cuối kỳ → K08 =====
LEADER, M2, M3, GVHD, GVPB = "24520043", "24520044", "24520045", "240000001007", "240000001008"
step("1a. Lập nhóm 3 sinh viên và mời thành viên")
gid = call(LEADER, "POST", "/groups", {"maDot": rnd}, expect=201)[1]["maNhom"]
for m in (M2, M3):
    call(LEADER, "POST", f"/groups/{gid}/invitations/by-student-code", {"maSo": m}, expect=201)
for m in (M2, M3):
    inv = call(m, "GET", "/group-invitations", expect=200)[1]
    call(m, "POST", f"/group-invitations/{next(i['maThanhVien'] for i in inv if i['maNhom'] == gid)}/accept", expect=200)
step("1b. Đề xuất đề tài, GVHD nhận hướng dẫn, Khoa duyệt")
tid = call(LEADER, "POST", "/topic-proposals", {"maNhom": gid, "tenDeTai": "Hệ thống nhận diện biển báo giao thông bằng học sâu",
           "moTa": "Xây dựng mô hình nhận diện biển báo từ ảnh camera hành trình.", "mucTieu": "Độ chính xác trên 90% trên bộ dữ liệu thử."}, expect=201)[1]["maDeTai"]
call(LEADER, "POST", f"/topic-proposals/{tid}/submit", {"maGVHD": uid(GVHD), "giaiTrinhTrungLap": None}, expect=200)
call(GVHD, "POST", f"/topic-proposals/{tid}/supervisor-decision", {"chapNhan": True, "lyDo": "Đồng ý hướng dẫn."}, expect=200)
call(KHOA, "POST", f"/topic-proposals/{tid}/faculty-decision", {"ketQua": "Duyet", "lyDo": None}, expect=200)
step("1c. Đề cương: nộp, GVHD kiểm tra, Khoa gán GVPB, GVPB phản biện, Khoa xác nhận, hai bên xác nhận thực hiện")
call(LEADER, "POST", f"/outlines/topics/{tid}/submit", files={"file": ("de-cuong.pdf", PDF, "application/pdf")}, expect=200)
call(GVHD, "POST", f"/outlines/topics/{tid}/supervisor-review", {"dat": True, "nhanXet": "Đề cương đạt."}, expect=200)
call(KHOA, "POST", f"/outlines/topics/{tid}/assign-reviewer", {"maGiangVien": uid(GVPB), "lyDo": "Phân công phản biện"}, expect=[200, 204])
call(GVPB, "POST", f"/outlines/topics/{tid}/reviewer-review", form={"ketQua": "Dat", "nhanXet": "Đề cương khả thi."}, files={"file": ("phan-bien.pdf", PDF, "application/pdf")}, expect=200)
call(KHOA, "POST", f"/outlines/topics/{tid}/faculty-confirm", {"ketQua": "Dat", "nhanXet": "Đồng ý thực hiện."}, expect=200)
call(LEADER, "POST", f"/outlines/topics/{tid}/confirm-execution", expect=200)
call(GVHD, "POST", f"/outlines/topics/{tid}/confirm-execution", expect=200)
step("1d. Kanban: milestone, sprint, 3 task chạy đủ vòng, kết thúc sprint")
mid = call(GVHD, "POST", f"/kanban/topics/{tid}/milestones", {"ten": "Mốc 1: Dữ liệu và huấn luyện", "ngayBatDau": iso(-30), "ngayKetThuc": iso(30)}, expect=[200, 201])[1]["milestones"][-1]["maGiaiDoan"]
sid = call(LEADER, "POST", f"/kanban/topics/{tid}/sprints", {"ten": "Sprint 1", "ngayBatDau": iso(-3), "ngayKetThuc": iso(10), "maMilestone": mid}, expect=[200, 201])[1]["sprints"][-1]["maGiaiDoan"]
call(LEADER, "POST", f"/kanban/sprints/{sid}/start", expect=200)
for title, who in (("Thu thập bộ dữ liệu biển báo", LEADER), ("Huấn luyện mô hình CNN", M2), ("Viết báo cáo thực nghiệm", M3)):
    t = call(LEADER, "POST", f"/kanban/sprints/{sid}/tasks", {"tieuDe": title, "moTa": title, "maNguoiNhan": uid(who), "hanChot": iso(8)}, expect=[200, 201])[1]["tasks"][-1]["maCongViec"]
    call(LEADER, "POST", f"/kanban/tasks/{t}/move", {"trangThai": "DangLam", "lyDo": None}, expect=200)
    call(LEADER, "POST", f"/kanban/tasks/{t}/move", {"trangThai": "ChoDuyet", "lyDo": None}, expect=200)
    call(GVHD, "POST", f"/kanban/tasks/{t}/move", {"trangThai": "HoanThanh", "lyDo": None}, expect=200)
call(LEADER, "POST", f"/kanban/sprints/{sid}/end", {"maSprintTiepTheo": None}, expect=200)
call(GVHD, "POST", f"/kanban/milestones/{mid}/close", expect=[200, 204])
step("1e. Báo cáo giữa kỳ, báo cáo cuối kỳ, chấm điểm, Khoa duyệt cho bảo vệ")
call(LEADER, "POST", f"/midterm/topics/{tid}/submit", files={"file": ("giua-ky.pdf", PDF, "application/pdf")}, expect=200)
call(GVHD, "POST", f"/midterm/topics/{tid}/review", {"ketQua": "Duyet", "nhanXet": "Tiến độ tốt."}, expect=200)
final_flow(tid, LEADER, GVHD, GVPB, 8.0, 7.5, "approve", "[hero]")
HERO = tid

# ===== 2. Các đề tài demo ở những trạng thái khác nhau của khâu cuối kỳ =====
step("2. DEMO-01, 17, 19: đủ điều kiện (K08); DEMO-18: lệch điểm lớn chờ Khoa; DEMO-03: chờ GVPB chấm; DEMO-02: GVHD yêu cầu sửa (về lại Đang thực hiện)")
final_flow(1, "24520001", "240000001001", "240000001003", 7.0, 6.5, "approve", "[DEMO-01]")
final_flow(17, "24520033", "240000001001", "240000001008", 7.5, 7.0, "approve", "[DEMO-17]")
final_flow(19, "24520037", "240000001003", "240000001008", 8.0, 7.5, "approve", "[DEMO-19]")
final_flow(18, "24520035", "240000001002", "240000001008", 9.5, 5.0, "khoa", "[DEMO-18]")
final_flow(3, "24520005", "240000001002", "240000001003", 7.0, None, "grading", "[DEMO-03]")
final_flow(2, "24520003", "240000001001", "240000001003", stop="revise", note="[DEMO-02]")

# ===== 3. Xếp lịch bảo vệ (K09) =====
step("3. Khoa xếp lịch tự động, chỉnh tay, duyệt cả đợt")
cands = call(KHOA, "GET", f"{RO}/defense/candidates?roundId={rnd}", expect=200)[1]
councils = call(KHOA, "GET", f"{RO}/defense/committees?roundId={rnd}", expect=200)[1]
council = next(c for c in councils if c["tenHoiDong"] == "Hội đồng bảo vệ 1")
call(KHOA, "GET", f"{RO}/defense/committees/{council['maHoiDong']}/readiness", expect=200)
auto = call(KHOA, "POST", f"{RO}/defense/schedules/auto-drafts", {"maDot": rnd}, expect=[200, 201])[1]
created = {s["maDeTai"]: s for s in auto["created"]}
print("   nháp:", sorted(created), "| không xếp được:", auto.get("failed") or auto.get("skipped"))
# DEMO-19 cố ý để chưa xếp lịch: bỏ lịch nháp của nó để demo trường hợp "đủ điều kiện nhưng chưa có lịch".
if 19 in created:
    sql(f"delete from lichbaove where malich={created[19]['maLich']}")
room_b = next(int(r.split("|")[0]) for r in sql("select maphong, tenphong from phongbaove where tenphong='P.A102'"))
h = created[HERO]
call(KHOA, "PUT", f"{RO}/defense/schedules/{h['maLich']}", {"phienBan": h["phienBan"], "maPhong": room_b, "phongBaoVe": None,
     "thoiGianBatDau": iso(2, 9), "thoiGianKetThuc": iso(2, 10)}, expect=[200, 201], note="chỉnh tay lịch đề tài chính")
call(KHOA, "POST", f"{RO}/defense/schedules/approve", {"maDot": rnd}, expect=[200, 201], note="duyệt lịch cả đợt")

# ===== 4. Đổi lịch sau duyệt (UC-33) =====
step("4. Yêu cầu đổi lịch: DEMO-01 được Khoa chấp nhận, DEMO-17 đang chờ Khoa")
def sched(tid_):
    r = sql(f"select malich, maphong from lichbaove where madetai={tid_} and trangthai='ChinhThuc'")
    return int(r[0].split("|")[0]), int(r[0].split("|")[1])
rooms = {r.split("|")[1]: int(r.split("|")[0]) for r in sql("select maphong, tenphong from phongbaove")}
ml1, _ = sched(1)
call("240000001004", "POST", f"{RO}/lecturer/schedule-requests", {"maLich": ml1, "lyDo": "Chủ tịch Hội đồng bận họp đột xuất, xin dời sang giờ khác.",
     "maPhong": rooms["P.A101"], "phongBaoVe": None, "thoiGianBatDau": iso(2, 3), "thoiGianKetThuc": iso(2, 4)}, expect=[200, 201], note="UV gửi yêu cầu đổi lịch DEMO-01")
rid = int(sql("select max(mayeucau) from yeucau where loaiyeucau='DoiLichBaoVe'")[0])
call(KHOA, "POST", f"{RO}/defense/schedule-requests/{rid}/decide", {"chapNhan": True, "ghiChu": "Đồng ý đổi giờ."}, expect=[200, 201], note="Khoa chấp nhận")
ml17, _ = sched(17)
call("240000001005", "POST", f"{RO}/lecturer/schedule-requests", {"maLich": ml17, "lyDo": "Thư ký trùng lịch giảng dạy buổi đó, xin dời sang khung giờ khác.",
     "maPhong": rooms["P.B202"], "phongBaoVe": None, "thoiGianBatDau": iso(2, 7), "thoiGianKetThuc": iso(2, 8)}, expect=[200, 201], note="TK gửi yêu cầu đổi lịch DEMO-17 (để chờ)")

step("Hoàn tất")
for line in sql("select d.madetai, d.trangthai from detai d where d.madetai in (1,2,3,17,18,19) or d.madetai=%d order by 1" % HERO):
    print("  ", line)
bad = [e for e in log if e["status"] >= 400]
print("Số lời gọi API:", len(log), "| lỗi:", len(bad))
