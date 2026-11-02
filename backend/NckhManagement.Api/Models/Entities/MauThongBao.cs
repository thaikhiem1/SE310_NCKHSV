using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class MauThongBao
{
    public int MaMau { get; set; }
    public string LoaiThongBao { get; set; } = string.Empty;
    public KenhGuiThongBao KenhGui { get; set; }
    public string TieuDeMau { get; set; } = string.Empty;
    public string NoiDungMau { get; set; } = string.Empty;
    public bool Bat { get; set; }
    public int? MaNguoiCapNhat { get; set; }
    public DateTimeOffset NgayCapNhat { get; set; }

    public NguoiDung? NguoiCapNhat { get; set; }
}
