namespace NckhManagement.Api.Models.Enums;

/// <summary>
/// Bộ trạng thái chuẩn của đề tài từ lúc đề xuất đến khi khóa nhóm và GVHD. Mọi nơi ghi hoặc so sánh
/// <c>detai.trangthai</c> phải dùng các hằng số này, không dùng chuỗi cứng.
/// <list type="bullet">
/// <item>NhapDeXuat: SV soạn nháp, chưa chọn GVHD, chưa giữ chỗ hạn mức.</item>
/// <item>GVDang: GV đăng, chưa có nhóm, chưa có dòng GVHD (người đăng là <c>manguoitao</c>).</item>
/// <item>ChoGVHD: đã có nhóm và đã giữ chỗ GVHD (có dòng GVHD), chờ GVHD xác nhận.</item>
/// <item>ChoKhoa: GVHD đã chấp nhận, chờ Khoa duyệt.</item>
/// <item>CanSuaDeXuat: Khoa yêu cầu sửa.</item>
/// <item>ChoNopDeCuong: Khoa đã duyệt, khóa nhóm và GVHD, chờ nộp đề cương.</item>
/// <item>BiTuChoi: bị từ chối (kết thúc). Rut: rút sau khóa, qua ngoại lệ (kết thúc).</item>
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
    public const string BiTuChoi = "BiTuChoi";
    public const string Rut = "Rut";

    /// <summary>Trạng thái đã khóa nhóm và GVHD (sau Khoa duyệt). Bổ sung ở đây khi có thêm trạng thái đề cương, thực hiện.</summary>
    public static bool IsLocked(string? status) => status is ChoNopDeCuong;

    /// <summary>Trạng thái mà GVHD đã được tính vào hạn mức đã nhận (đã qua bước GVHD chấp nhận).</summary>
    public static bool CountsAsAccepted(string? status) =>
        status is not (null or NhapDeXuat or GVDang or ChoGVHD or BiTuChoi or Rut);
}
