using Xunit;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Completion;

namespace NckhManagement.Api.Tests.Completion;

public sealed class CompletionPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);
    private static TongHopDiem Score() => new() { DiemGVHD = 8, DiemGVPB = 8, DiemHoiDong = 8, DiemTong = 8, KetQuaCuoi = "Dat", TrangThai = "DaCongBo", NgayCongBo = Now.AddDays(-5) };
    private static LichBaoVe Defense() => new() { NgayChotDiem = Now.AddDays(-6), KetLuan = KetLuanBaoVe.Dat };

    [Fact] public void OpensOnlyAfterAppealDeadline() {
        Assert.True(CompletionPolicy.CanOpen(Score(), Defense(), false, Now.AddDays(-1), Now));
        Assert.False(CompletionPolicy.CanOpen(Score(), Defense(), false, Now, Now));
        Assert.False(CompletionPolicy.CanOpen(Score(), Defense(), false, null, Now));
        Assert.False(CompletionPolicy.CanOpen(Score(), Defense(), true, Now.AddDays(-1), Now));
    }
    [Fact] public void RejectsIncompleteOrWrongDefenseScore() {
        var s = Score(); s.DiemGVPB = null; Assert.False(CompletionPolicy.ScoreLocked(s, Defense()));
        s = Score(); s.LanBaoVe = 2; Assert.False(CompletionPolicy.ScoreLocked(s, Defense()));
        s = Score(); s.TrangThai = "Nhap"; Assert.False(CompletionPolicy.ScoreLocked(s, Defense()));
    }
    [Fact] public void CorrectionMustBeConfirmed() {
        var d = Defense(); d.KetLuan = KetLuanBaoVe.DatCoChinhSua;
        Assert.False(CompletionPolicy.CanOpen(Score(), d, false, Now.AddDays(-1), Now));
        d.NgayXacNhanChinhSua = Now.AddDays(-2); Assert.True(CompletionPolicy.CanOpen(Score(), d, false, Now.AddDays(-1), Now));
    }
    [Fact] public void FailureCannotOpenArchive() { var s = Score(); s.KetQuaCuoi = "KhongDat"; Assert.False(CompletionPolicy.CanOpen(s, Defense(), false, Now.AddDays(-1), Now)); }
    [Fact] public void MissingChecklistIsCaseInsensitive() => Assert.Equal(new[] { "SourceCode" }, CompletionPolicy.Missing(new[] { "BaoCaoCuoiKy", "SourceCode" }, new[] { "baocaocuoiky" }));
    [Fact] public void ExtensionLimitAndNewDeadline() {
        var h = new HoSoLuuTru { HanNop = Now.AddDays(-1), TrangThai = "QuaHan" };
        Assert.False(CompletionPolicy.CanSubmit(h, Now)); Assert.True(CompletionPolicy.CanExtend(h, 1, Now, Now.AddDays(2)));
        h.SoLanGiaHan = 1; h.HanNopMoi = Now.AddDays(2); h.TrangThai = "ChoNop";
        Assert.True(CompletionPolicy.CanSubmit(h, Now)); Assert.False(CompletionPolicy.CanExtend(h, 1, Now, Now.AddDays(3)));
    }
    [Theory] [InlineData("https://github.com/example/repo", true)] [InlineData("javascript:alert(1)", false)] [InlineData("file:///etc/passwd", false)] [InlineData("https://user:password@example.com", false)]
    public void OnlySafeHttpLinks(string link, bool expected) => Assert.Equal(expected, CompletionPolicy.IsSafeLink(link));
    [Fact] public void LegacyAliasesDoNotCreateDuplicateRequirements() => Assert.Empty(CompletionPolicy.Missing(new[] { "BaoCaoCuoiKy", "SourceCode" }, new[] { "BAO_CAO_CUOI_KY", "SOURCE_CODE" }));
    [Fact] public void FileSignatureRejectsRenamedExecutable() {
        Assert.True(CompletionPolicy.MatchesFileSignature(".pdf", "%PDF-"u8));
        Assert.False(CompletionPolicy.MatchesFileSignature(".pdf", "MZ"u8));
        Assert.True(CompletionPolicy.MatchesFileSignature(".zip", new byte[] { 0x50, 0x4b, 0x03, 0x04 }));
        Assert.False(CompletionPolicy.MatchesFileSignature(".txt", new byte[] { 0, 1, 2 }));
    }
    [Fact] public void ArchiveIncludesEarlyTerminalButRequiresLockedPassForCompleted() {
        var rows = new[] {
            new DeTai { MaDeTai = 1, DaLuuTru = true, TrangThai = TrangThaiDeTai.BiTuChoi },
            new DeTai { MaDeTai = 2, DaLuuTru = true, TrangThai = TrangThaiDeTai.Rut },
            new DeTai { MaDeTai = 3, DaLuuTru = true, TrangThai = TrangThaiDeTai.DeCuongKhongDat },
            new DeTai { MaDeTai = 4, DaLuuTru = true, TrangThai = TrangThaiDeTai.LuuTru },
            new DeTai { MaDeTai = 5, DaLuuTru = true, TrangThai = TrangThaiDeTai.HoanTat, NghiemThus = new List<NghiemThu> { new() { KetQua = KetQuaNghiemThu.Dat } } }
        };
        Assert.Equal(new[] { 1, 2, 3 }, CompletionPolicy.ArchiveTopics(rows.AsQueryable()).Select(x => x.MaDeTai).ToArray());
    }
    [Fact] public void ArchiveExcludesFailedAcceptanceEvenIfFlagIncorrectlySet() {
        var rows = new[] { new DeTai { MaDeTai = 1, DaLuuTru = true, TrangThai = TrangThaiDeTai.LuuTru, NghiemThus = new List<NghiemThu> { new() { KetQua = KetQuaNghiemThu.Dat, NgayChot = Now } } }, new DeTai { MaDeTai = 2, DaLuuTru = true, TrangThai = TrangThaiDeTai.KhongDatNghiemThu }, new DeTai { MaDeTai = 3, DaLuuTru = true, DaHuy = true, TrangThai = TrangThaiDeTai.LuuTru }, new DeTai { MaDeTai = 4, DaLuuTru = false, TrangThai = TrangThaiDeTai.NghiemThuDat } };
        Assert.Equal(new[] { 1 }, CompletionPolicy.ArchiveTopics(rows.AsQueryable()).Select(x => x.MaDeTai).ToArray());
    }
}
