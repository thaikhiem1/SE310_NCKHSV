namespace NckhManagement.Api.Models.Entities;

// Metadata tra cứu kỹ thuật; không thay đổi nội dung hồ sơ nghiệp vụ.
public sealed class ChiMucLuuTru
{
    public int MaDeTai { get; set; }
    public string LinhVuc { get; set; } = string.Empty;
    public string TuKhoa { get; set; } = string.Empty;
    public DateTimeOffset NgayCapNhat { get; set; }
    public DeTai DeTai { get; set; } = null!;
}
