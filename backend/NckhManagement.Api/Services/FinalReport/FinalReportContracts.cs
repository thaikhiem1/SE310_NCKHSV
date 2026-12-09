namespace NckhManagement.Api.Services.FinalReport;

// ===== Báo cáo cuối kỳ và tài liệu dự án =====

public sealed record FinalFileInfo(string TenFile, long KichThuoc);
public sealed record FinalLink(string Url, string? Nhan);
public sealed record FinalReviewView(string KetQua, string? NhanXet, string NguoiDuyet, DateTimeOffset ThoiGian);

/// <param name="MaBaoCao">Mã tài liệu của báo cáo (dùng để tải file và bình luận).</param>
/// <param name="MaSourceCode">Mã tài liệu của source code cùng lần nộp.</param>
/// <param name="SourceZip">Có khi source code là file .zip; ngược lại là <paramref name="LienKet"/>.</param>
public sealed record FinalVersionView(
    int PhienBan, int MaBaoCao, int? MaSourceCode, FinalFileInfo BaoCao, bool CoBanGoc, FinalFileInfo? SourceZip,
    FinalLink[] LienKet, string? MoTaLienKet, DateTimeOffset NgayNop, string NguoiNop, bool NopMuon, FinalReviewView? DuyetGVHD);

/// <param name="TinhHuong">NoGroup, NoTopic hoặc Ready.</param>
/// <param name="TrangThai">ChuaNop, ChoGVHDDuyet, CanSua hoặc DaDuyet.</param>
/// <param name="LyDoKhongNop">Lý do nhóm trưởng chưa nộp được lúc này (null nếu nộp được).</param>
/// <param name="CoTheDuyet">Người xem là GVHD và báo cáo đang chờ duyệt.</param>
/// <param name="CoTheYeuCauNopLai">GVHD còn được yêu cầu nộp lại (nhóm còn lượt).</param>
public sealed record FinalReportView(
    string TinhHuong, int? MaDeTai, string? TenDeTai, string TrangThaiDeTai, string TrangThai, bool LaNhomTruong,
    bool CoTheNop, string? LyDoKhongNop, DateTimeOffset? MoNop, DateTimeOffset? HanNop, bool DaGiaHanNop,
    int SoLanDaNop, int SoLanToiDa, bool CoTheDuyet, bool CoTheYeuCauNopLai, FinalVersionView[] PhienBans);

public sealed record FinalReviewRequest(string? KetQua, string? NhanXet);
public sealed record FinalReviewResult(int MaDeTai, string TrangThaiBaoCao, string TrangThaiDeTai);

public sealed record ProjectDocumentView(
    int MaTaiLieu, int PhienBan, string TieuDe, string? MoTa, bool LaTep, FinalFileInfo? Tep, FinalLink[] LienKet,
    string? MoTaLienKet, DateTimeOffset NgayNop, string NguoiNop, int SoBinhLuan);

/// <param name="CoTheNop">Người xem là thành viên nhóm và đề tài đang thực hiện.</param>
public sealed record ProjectDocumentsView(
    int MaDeTai, string TenDeTai, string TrangThaiDeTai, bool CoTheNop, string? LyDoKhongNop, ProjectDocumentView[] TaiLieus);

public sealed record FinalUpload(string? FileName, Stream Content);

// ===== Bình luận trên file =====

public sealed record DocumentCommentView(
    int MaBinhLuan, int? MaBinhLuanCha, int MaNguoiViet, string NguoiViet, string NoiDung, DateTimeOffset NgayTao,
    bool DaAn, string? LyDoAn);

/// <param name="CoTheBinhLuan">Người xem được viết bình luận trên tài liệu này lúc này.</param>
/// <param name="CoTheAn">Người xem là GVHD (ẩn bình luận kèm lý do).</param>
public sealed record DocumentCommentsView(
    int MaTaiLieu, string LoaiTaiLieu, int PhienBan, bool CoTheBinhLuan, bool CoTheAn, DocumentCommentView[] BinhLuans);

public sealed record DocumentCommentRequest(string? NoiDung, int? MaBinhLuanCha);
public sealed record HideDocumentCommentRequest(string? LyDo);

// ===== Chấm điểm (GVHD quá trình, GVPB báo cáo) =====

public sealed record ScoreView(
    string Loai, decimal? DiemSo, string? NhanXet, bool DaChot, DateTimeOffset? ThoiGianNhap, DateTimeOffset? ThoiGianChot, string? NguoiCham);

/// <param name="Vai">GVHD, GVPB, Khoa hoặc Admin.</param>
/// <param name="DiemCuaToi">Điểm của chính người chấm (GVHD hoặc GVPB).</param>
/// <param name="DiemGVHD">Chỉ Khoa thấy giá trị điểm; người khác chỉ thấy trạng thái đã chốt.</param>
public sealed record GradingView(
    int MaDeTai, string TenDeTai, string TrangThaiDeTai, string TrangThaiBaoCao, string Vai, bool CoTheCham, string? LyDoKhongCham,
    DateTimeOffset? HanCham, bool DaGiaHanCham, bool GVHDDaChot, bool GVPBDaChot, string? GVHD, string? GVPB,
    ScoreView? DiemCuaToi, ScoreView? DiemGVHD, ScoreView? DiemGVPB);

/// <param name="TrangThaiDiem">ChuaCham, LuuNhap hoặc DaChot (điểm của chính người xem).</param>
public sealed record GradingListItem(
    int MaDeTai, string TenDeTai, string TruongNhom, string TrangThaiDeTai, string TrangThaiBaoCao, DateTimeOffset? HanCham,
    bool DaGiaHan, string TrangThaiDiem, decimal? DiemCuaToi, bool GVHDDaChot, bool GVPBDaChot, bool CoTheCham);

public sealed record SaveScoreRequest(decimal? DiemSo, string? NhanXet, bool Chot);

/// <param name="ChoKhoaDuyet">Lần chốt này làm đủ cả hai điểm: đề tài chờ Khoa duyệt cho bảo vệ (không tự chuyển).</param>
public sealed record SaveScoreResult(GradingView View, bool ChoKhoaDuyet);

// ===== Khoa: phân công GVPB, xét điều kiện, gia hạn =====

/// <param name="GiaiDoanGVPB">PhanBienDeCuong (GVPB đề cương, chưa xác nhận) hoặc ChamBaoCao.</param>
public sealed record FinalReviewerItem(
    int MaDeTai, string TenDeTai, string TrangThaiDeTai, string TruongNhom, string GVHD, int MaGVHD, int? MaGVPB, string? GVPB,
    string? GiaiDoanGVPB, bool DiemGVPBDaChot, bool CoTheDoi);

public sealed record FinalAssignRequest(int MaGiangVien, string? LyDo);

/// <param name="ChoKhoaDuyet">Đã đủ hai điểm chốt, đề tài đang chờ Khoa duyệt cho bảo vệ.</param>
/// <param name="DoLech">Độ lệch |điểm GVHD − điểm GVPB| khi đủ hai điểm; chỉ Khoa thấy.</param>
/// <param name="VuotNguong">Độ lệch lớn hơn ngưỡng của đợt.</param>
/// <param name="KetLuan">DongThuan, LechLon, BatDongKetLuan hoặc CungKhongDat (chỉ Khoa thấy, chỉ khi đủ hai điểm).</param>
/// <param name="CanLyDo">Khoa phải ghi lý do khi duyệt.</param>
/// <param name="CoTheDuyet">Khoa duyệt được cho bảo vệ (false khi cùng không đạt).</param>
/// <param name="CoTheMoKhoa">Khoa mở khóa điểm đã chốt để người chấm chấm lại.</param>
public sealed record EligibilityItem(
    int MaDeTai, string TenDeTai, string TruongNhom, string GVHD, string? GVPB, string TrangThaiDeTai, string TrangThaiBaoCao,
    int SoLanNop, int SoLanToiDa, bool NopMuon, DateTimeOffset? HanNop, bool GiaHanNop, DateTimeOffset? HanChamGVHD, bool GiaHanChamGVHD,
    DateTimeOffset? HanChamGVPB, bool GiaHanChamGVPB, string TrangThaiDiemGVHD, string TrangThaiDiemGVPB, decimal? DiemGVHD,
    decimal? DiemGVPB, bool QuaHanNop, bool QuaHanCham, bool CoTheGiaHan, bool CoTheKhongDuDieuKien, bool DuDieuKien,
    bool ChoKhoaDuyet, decimal? DoLech, bool VuotNguong, string? KetLuan, bool CanLyDo, bool CoTheDuyet, bool CoTheMoKhoa);

/// <param name="ChoCham">Còn thiếu điểm của ít nhất một người chấm.</param>
/// <param name="ChoKhoaDuyet">Đủ hai điểm, chờ Khoa duyệt.</param>
public sealed record EligibilitySummary(
    int Tong, int ChuaNop, int ChoDuyet, int ChoCham, int ChoKhoaDuyet, int DuDieuKien, int KhongDuDieuKien, int QuaHan);

/// <param name="NguongChenhLech">Ngưỡng chênh lệch điểm GVHD, GVPB của đợt (cấu hình đợt).</param>
/// <param name="DiemDat">Điểm đạt của đợt: mốc để xét từng điểm đạt hay không đạt.</param>
public sealed record EligibilityPage(int MaDot, decimal NguongChenhLech, decimal DiemDat, EligibilitySummary TongHop, EligibilityItem[] Items);

public sealed record ExtendRequest(string? Moc, DateTimeOffset? HanMoi, string? LyDo);
public sealed record DeclareIneligibleRequest(string? LyDo);
public sealed record ApproveDefenseRequest(string? LyDo);

/// <param name="Loai">DiemGVHD hoặc DiemGVPB.</param>
public sealed record ReopenScoreRequest(string? Loai, string? LyDo);
