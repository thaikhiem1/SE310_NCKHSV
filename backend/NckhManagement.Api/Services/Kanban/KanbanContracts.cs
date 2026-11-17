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

/// <param name="VaiTro">NhomTruong, ThanhVien, GVHD hoặc XemChiDoc (Khoa, Admin).</param>
public sealed record KanbanBoardView(
    int MaDeTai, string TenDeTai, string TrangThaiDeTai, bool BangMo, string? LyDoDong, string VaiTro,
    bool CoTheQuanLyMilestone, bool CoTheQuanLySprint, bool CoTheTaoTask, bool CoTheGiaoNguoiKhac,
    bool ChoPhepBoQuaBuoc, KanbanMember[] ThanhVien, KanbanMilestoneView[] Milestones, KanbanSprintView[] Sprints,
    KanbanTaskView[] Tasks);

public sealed record KanbanTopicItem(
    int MaDeTai, string TenDeTai, string TruongNhom, int TongTask, int TaskXong, int TienDo, int ChoDuyet);

public sealed record MilestoneRequest(string? Ten, DateTimeOffset NgayBatDau, DateTimeOffset NgayKetThuc);

/// <param name="MaMilestone">Milestone cha, null nếu là sprint lẻ.</param>
public sealed record SprintRequest(string? Ten, DateTimeOffset NgayBatDau, DateTimeOffset NgayKetThuc, int? MaMilestone);

public sealed record TaskRequest(string? TieuDe, string? MoTa, int? MaNguoiNhan, DateTimeOffset? HanChot);

public sealed record MoveTaskRequest(string? TrangThai, string? LyDo);

public sealed record CommentRequest(string? NoiDung);

public sealed record HideCommentRequest(string? LyDo);

public sealed record KanbanCommentView(
    int MaBinhLuan, int MaNguoiViet, string NguoiViet, string NoiDung, DateTimeOffset NgayTao, bool DaAn, string? LyDoAn);
