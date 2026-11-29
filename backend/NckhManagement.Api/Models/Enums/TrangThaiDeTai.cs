namespace NckhManagement.Api.Models.Enums;

/// <summary>
/// Bộ trạng thái chuẩn của đề tài. Mọi nơi ghi hoặc so sánh <c>detai.trangthai</c> phải dùng các hằng số này,
/// không dùng chuỗi cứng.
/// <list type="bullet">
/// <item>NhapDeXuat: SV soạn nháp, chưa chọn GVHD, chưa giữ chỗ hạn mức.</item>
/// <item>GVDang: GV đăng, chưa có nhóm, chưa có dòng GVHD (người đăng là <c>manguoitao</c>).</item>
/// <item>ChoGVHD: đã có nhóm và đã giữ chỗ GVHD (có dòng GVHD), chờ GVHD xác nhận.</item>
/// <item>ChoKhoa: GVHD đã chấp nhận, chờ Khoa duyệt.</item>
/// <item>CanSuaDeXuat: Khoa yêu cầu sửa đề xuất.</item>
/// <item>ChoNopDeCuong: Khoa đã duyệt, khóa nhóm và GVHD, chờ nộp đề cương.</item>
/// <item>ChoGVHDKiemTra: đã nộp đề cương, chờ GVHD kiểm tra.</item>
/// <item>DeCuongCanSua: đề cương bị trả về (GVHD hoặc GVPB), nhóm sửa và nộp lại.</item>
/// <item>ChoPhanCongGVPB: GVHD đã xác nhận đề cương, chờ Khoa phân công GVPB.</item>
/// <item>ChoPhanBien: đã có GVPB, chờ phản biện.</item>
/// <item>ChoKhoaXacNhanDeCuong: GVPB đã có kết quả Đạt hoặc Không đạt, chờ Khoa xác nhận.</item>
/// <item>ChoXacNhanThucHien: đề cương đạt, chờ chủ nhiệm và GVHD xác nhận thực hiện.</item>
/// <item>DangThucHien: đang thực hiện (đã khóa tên đề tài, mở Kanban).</item>
/// <item>BiTuChoi: Khoa từ chối đề xuất (kết thúc). DeCuongKhongDat: đề cương không đạt (kết thúc). Rut: rút sau khóa qua ngoại lệ (kết thúc).</item>
/// </list>
/// Hủy trước khi khóa là cờ <c>detai.dahuy</c> do GV hoặc nhóm thực hiện, không phải trạng thái.
/// </summary>
public static class TrangThaiDeTai
{
    public const string NhapDeXuat = "NhapDeXuat";
    public const string GVDang = "GVDang";
    public const string ChoGVHD = "ChoGVHD";
    public const string ChoKhoa = "ChoKhoa";
    public const string CanSuaDeXuat = "CanSuaDeXuat";
    public const string ChoNopDeCuong = "ChoNopDeCuong";
    public const string ChoGVHDKiemTra = "ChoGVHDKiemTra";
    public const string DeCuongCanSua = "DeCuongCanSua";
    public const string ChoPhanCongGVPB = "ChoPhanCongGVPB";
    public const string ChoPhanBien = "ChoPhanBien";
    public const string ChoKhoaXacNhanDeCuong = "ChoKhoaXacNhanDeCuong";
    public const string ChoXacNhanThucHien = "ChoXacNhanThucHien";
    public const string DangThucHien = "DangThucHien";
    public const string BiTuChoi = "BiTuChoi";
    public const string DeCuongKhongDat = "DeCuongKhongDat";
    public const string Rut = "Rut";
    public const string ChoNopHoSoLuuTru = "ChoNopHoSoLuuTru";
    public const string ChoNghiemThu = "ChoNghiemThu";
    public const string NghiemThuDat = "NghiemThuDat";
    public const string KhongDatNghiemThu = "KhongDatNghiemThu";
    public const string HoanTat = "HoanTat";
    public const string LuuTru = "LuuTru";

    /// <summary>Các trạng thái từ khi Khoa duyệt đến khi đang thực hiện: nhóm và GVHD đã khóa, ngoại lệ được phép.</summary>
    public static readonly IReadOnlyList<string> LockedStatuses =
    [
        ChoNopDeCuong, ChoGVHDKiemTra, DeCuongCanSua, ChoPhanCongGVPB, ChoPhanBien,
        ChoKhoaXacNhanDeCuong, ChoXacNhanThucHien, DangThucHien
    ];

    /// <summary>Trạng thái kết thúc: không còn bước tiếp theo.</summary>
    public static readonly IReadOnlyList<string> TerminalStatuses = [BiTuChoi, DeCuongKhongDat, Rut, KhongDatNghiemThu, HoanTat, LuuTru];

    /// <summary>Trạng thái đã khóa nhóm và GVHD (sau Khoa duyệt), chưa kết thúc.</summary>
    public static bool IsLocked(string? status) => status is not null && LockedStatuses.Contains(status);

    /// <summary>Trạng thái kết thúc (từ chối, đề cương không đạt, rút).</summary>
    public static bool IsTerminal(string? status) => status is not null && TerminalStatuses.Contains(status);

    /// <summary>Trạng thái mà GVHD đã được tính vào hạn mức đã nhận (đã qua bước GVHD chấp nhận, chưa kết thúc).</summary>
    public static bool CountsAsAccepted(string? status) =>
        status is not (null or NhapDeXuat or GVDang or ChoGVHD) && !IsTerminal(status);
}
