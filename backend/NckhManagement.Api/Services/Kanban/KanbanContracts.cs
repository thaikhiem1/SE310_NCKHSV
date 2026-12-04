namespace NckhManagement.Api.Services.Kanban;

public sealed record KanbanMember(int MaNguoiDung, string MaSo, string HoTen, bool LaNhomTruong);

/// <param name="TongTask">Số task chưa xóa (milestone cộng dồn từ các sprint con).</param>
public sealed record KanbanMilestoneView(
    int MaGiaiDoan, string Ten, DateTimeOffset NgayBatDau, DateTimeOffset NgayKetThuc, string TrangThai,
    int SoSprint, int TongTask, int TaskXong, int TienDo);

public sealed record KanbanSprintView(
    int MaGiaiDoan, string Ten, DateTimeOffset NgayBatDau, DateTimeOffset NgayKetThuc, string TrangThai,
    int? MaMilestone, int TongTask, int TaskXong, int TienDo);

/// <param name="ChuyenDuoc">Các cột người xem được chuyển thẻ tới (đã xét quyền, trạng thái sprint và cấu hình đợt).</param>
public sealed record KanbanTaskView(
    int MaCongViec, int MaSprint, string TieuDe, string? MoTa, string TrangThai, int? MaNguoiNhan, string? NguoiNhan,
    DateTimeOffset? HanChot, int MaNguoiTao, string NguoiTao, DateTimeOffset NgayTao, int SoBinhLuan,
    string[] ChuyenDuoc, bool CoTheSua, bool CoTheXoa);

/// <param name="VaiTro">NhomTruong, ThanhVien, GVHD, Khoa (xem và bình luận) hoặc XemChiDoc (Admin).</param>
/// <param name="CoTheBinhLuan">Được viết bình luận trên task (nhóm, GVHD, Khoa khi bảng còn mở).</param>
/// <param name="CoTheDuyetTask">Được đưa task từ Chờ duyệt sang Hoàn thành (CNĐT, GVHD).</param>
public sealed record KanbanBoardView(
    int MaDeTai, string TenDeTai, string TrangThaiDeTai, bool BangMo, string? LyDoDong, string VaiTro,
    bool CoTheQuanLyMilestone, bool CoTheQuanLySprint, bool CoTheTaoTask, bool CoTheGiaoNguoiKhac,
    bool ChoPhepBoQuaBuoc, bool CoTheBinhLuan, bool CoTheDuyetTask, KanbanMember[] ThanhVien, KanbanMilestoneView[] Milestones, KanbanSprintView[] Sprints,
    KanbanTaskView[] Tasks);

/// <param name="BangMo">Đề tài đang thực hiện (sửa được); false là đã qua giai đoạn thực hiện, chỉ xem.</param>
public sealed record KanbanTopicItem(
    int MaDeTai, string TenDeTai, string TruongNhom, int TongTask, int TaskXong, int TienDo, int ChoDuyet,
    string TrangThaiDeTai, bool BangMo);

public sealed record KanbanSummarySprint(
    int MaGiaiDoan, string Ten, string TrangThai, DateTimeOffset NgayBatDau, DateTimeOffset NgayKetThuc,
    int TongTask, int TaskXong, int TienDo, int QuaHan);

/// <param name="DuocGiao">Task giao cho thành viên (task chưa giao tính cho người tạo).</param>
/// <param name="SoLanTraVe">Số lần GVHD trả về các task hiện do thành viên phụ trách.</param>
public sealed record KanbanSummaryMember(
    int MaNguoiDung, string MaSo, string HoTen, bool LaNhomTruong,
    int DuocGiao, int HoanThanh, int TienDo, int QuaHan, int SoLanTraVe);

/// <summary>Tóm tắt Kanban của đề tài, căn cứ chấm điểm quá trình của GVHD.</summary>
public sealed record KanbanSummaryView(
    int MaDeTai, string TenDeTai, string TrangThaiDeTai, bool BangMo,
    int TongTask, int TaskXong, int ChoDuyet, int QuaHan, int TienDo, int SoLanTraVe,
    int SoSprint, int SprintDaKetThuc, DateTimeOffset? CapNhatGanNhat,
    KanbanSummarySprint[] Sprints, KanbanSummaryMember[] ThanhVien);

public sealed record MilestoneRequest(string? Ten, DateTimeOffset NgayBatDau, DateTimeOffset NgayKetThuc);

/// <param name="MaMilestone">Milestone cha, null nếu là sprint lẻ.</param>
public sealed record SprintRequest(string? Ten, DateTimeOffset NgayBatDau, DateTimeOffset NgayKetThuc, int? MaMilestone);

public sealed record TaskRequest(string? TieuDe, string? MoTa, int? MaNguoiNhan, DateTimeOffset? HanChot);

public sealed record MoveTaskRequest(string? TrangThai, string? LyDo);

/// <param name="MaSprintTiepTheo">Sprint nhận các task chưa hoàn thành; null thì task ở lại sprint đã kết thúc.</param>
public sealed record EndSprintRequest(int? MaSprintTiepTheo);

public sealed record CommentRequest(string? NoiDung);

public sealed record HideCommentRequest(string? LyDo);

public sealed record KanbanCommentView(
    int MaBinhLuan, int MaNguoiViet, string NguoiViet, string NoiDung, DateTimeOffset NgayTao, bool DaAn, string? LyDoAn);
