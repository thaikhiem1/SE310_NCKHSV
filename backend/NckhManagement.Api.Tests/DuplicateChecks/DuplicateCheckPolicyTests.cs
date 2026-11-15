using NckhManagement.Api.Models.DTOs.DuplicateChecks;
using NckhManagement.Api.Services.DuplicateChecks;
using NckhManagement.Api.Services.Registrations;
using Xunit;

namespace NckhManagement.Api.Tests.DuplicateChecks;

public sealed class DuplicateCheckPolicyTests
{
    private const double Warn = 50;
    private const double Block = 80;
    private static readonly DuplicateCheckOptions Options = new();

    private static DuplicateMatch Match(int id, double rate, string name = "Hệ thống quản lý thư viện số") =>
        new(id, name, MaDot: 2, DaLuuTru: false, TyLe: rate, TyLeTen: rate, TyLeNoiDung: rate);

    private static DuplicateCheckResult Build(double top, string? source = "SV_DeXuat", params DuplicateMatch[] extra)
    {
        var ranked = new List<DuplicateMatch>();
        if (top > 0) ranked.Add(Match(1, top));
        ranked.AddRange(extra);
        return DuplicateCheckPolicy.BuildResult(ranked, Warn, Block, source, Options);
    }

    [Fact]
    public void BuildResult_EmptyWarehouseIsNotDuplicate()
    {
        var result = Build(0);

        Assert.Equal(MucTrungLap.KhongTrung, result.MucTrung);
        Assert.Equal(0, result.TyLeCaoNhat);
        Assert.True(result.ChoPhepDiTiep);
        Assert.False(result.CanGiaiTrinh);
        Assert.Empty(result.DeTaiTrung);
    }

    [Theory]
    [InlineData(49.99, MucTrungLap.KhongTrung)]
    [InlineData(50.0, MucTrungLap.CanhBao)]
    [InlineData(79.99, MucTrungLap.CanhBao)]
    [InlineData(80.0, MucTrungLap.Chan)]
    [InlineData(100.0, MucTrungLap.Chan)]
    public void BuildResult_ClassifiesByInclusiveThresholds(double top, string expected)
    {
        Assert.Equal(expected, Build(top).MucTrung);
    }

    [Fact]
    public void BuildResult_BelowWarningListsNoMatchesButKeepsTopRate()
    {
        var result = DuplicateCheckPolicy.BuildResult([Match(1, 26.08)], Warn, Block, "SV_DeXuat", Options);

        Assert.Equal(26.08, result.TyLeCaoNhat);
        Assert.Empty(result.DeTaiTrung);
    }

    [Fact]
    public void BuildResult_ListsOnlyMatchesAtOrAboveWarningAndCapsTheCount()
    {
        var options = new DuplicateCheckOptions { MaxMatches = 2 };
        var ranked = new[] { Match(1, 70), Match(2, 60), Match(3, 55), Match(4, 30) };

        var result = DuplicateCheckPolicy.BuildResult(ranked, Warn, Block, "SV_DeXuat", options);

        Assert.Equal([1, 2], result.DeTaiTrung.Select(m => m.MaDeTai));
    }

    [Fact]
    public void BuildResult_WarningRequiresExplanationButAllowsContinuing()
    {
        var result = Build(60);

        Assert.True(result.ChoPhepDiTiep);
        Assert.True(result.CanGiaiTrinh);
    }

    [Fact]
    public void BuildResult_BlockedSourceCannotContinue()
    {
        var result = Build(90, "SV_DeXuat");

        Assert.False(result.ChoPhepDiTiep);
        Assert.False(result.CanGiaiTrinh);
    }

    [Fact]
    public void BuildResult_SourceConfiguredAsWarnOnlyContinuesWithExplanation()
    {
        var options = new DuplicateCheckOptions { BlockOnChanFor = ["SV_DeXuat"] };

        var result = DuplicateCheckPolicy.BuildResult([Match(1, 90)], Warn, Block, "GV_DeXuat", options);

        Assert.Equal(MucTrungLap.Chan, result.MucTrung);
        Assert.True(result.ChoPhepDiTiep);
        Assert.True(result.CanGiaiTrinh);
    }

    [Fact]
    public void BuildResult_UnknownSourceIsTreatedAsBlocked()
    {
        Assert.False(Build(90, source: null).ChoPhepDiTiep);
    }

    [Fact]
    public void Enforce_PassesWhenNotDuplicate()
    {
        DuplicateCheckPolicy.Enforce(Build(10), giaiTrinh: null);
    }

    [Fact]
    public void Enforce_BlockThrows422WithTitleErrorNamingTheMatch()
    {
        var ex = Assert.Throws<RegistrationProblem>(() => DuplicateCheckPolicy.Enforce(Build(100), "bất kỳ"));

        Assert.Equal(422, ex.Status);
        var message = Assert.Single(ex.Errors!["tenDeTai"]);
        Assert.Contains("Hệ thống quản lý thư viện số", message);
        Assert.Contains("100%", message);
        Assert.Contains("80%", message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Enforce_WarningWithoutExplanationThrows422OnGiaiTrinh(string? explanation)
    {
        var ex = Assert.Throws<RegistrationProblem>(() => DuplicateCheckPolicy.Enforce(Build(60), explanation));

        Assert.Equal(422, ex.Status);
        Assert.True(ex.Errors!.ContainsKey("giaiTrinh"));
    }

    [Fact]
    public void Enforce_WarningWithExplanationPasses()
    {
        DuplicateCheckPolicy.Enforce(Build(60), "Đề tài này tập trung vào thư viện di động.");
    }

    [Fact]
    public void ToVersionColumns_StoresRateEnvelopeAndExplanationForWarning()
    {
        var result = Build(59.03);

        var columns = DuplicateCheckPolicy.ToVersionColumns(result, "  Khác phạm vi.  ", Options.AlgorithmVersion);

        Assert.Equal(59.03m, columns.TyLeTrungLapCaoNhat);
        Assert.Equal("Khác phạm vi.", columns.GiaiTrinhTrungLap);
        var envelope = DuplicateCheckPolicy.ReadEnvelope(columns.ChiTietTrungLap)!;
        Assert.Equal(MucTrungLap.CanhBao, envelope.Muc);
        Assert.Equal(Warn, envelope.NguongCanhBao);
        Assert.Equal(Block, envelope.NguongChan);
        Assert.Equal(1, envelope.PhienBanThuatToan);
        Assert.Equal(1, Assert.Single(envelope.DeTaiTrung).MaDeTai);
    }

    [Fact]
    public void ToVersionColumns_UsesCamelCaseKeysInJson()
    {
        var columns = DuplicateCheckPolicy.ToVersionColumns(Build(60), "x", 1);

        Assert.Contains("\"muc\":\"CanhBao\"", columns.ChiTietTrungLap);
        Assert.Contains("\"nguongCanhBao\":50", columns.ChiTietTrungLap);
        Assert.Contains("\"deTaiTrung\":[", columns.ChiTietTrungLap);
    }

    [Fact]
    public void ToVersionColumns_DropsExplanationWhenNotNeeded()
    {
        var columns = DuplicateCheckPolicy.ToVersionColumns(Build(10), "giải trình thừa", 1);

        Assert.Null(columns.GiaiTrinhTrungLap);
    }

    [Fact]
    public void ToVersionColumns_EmptyWarehouseStoresZeroAndEmptyList()
    {
        var columns = DuplicateCheckPolicy.ToVersionColumns(Build(0), null, 1);

        Assert.Equal(0m, columns.TyLeTrungLapCaoNhat);
        var envelope = DuplicateCheckPolicy.ReadEnvelope(columns.ChiTietTrungLap)!;
        Assert.Equal(MucTrungLap.KhongTrung, envelope.Muc);
        Assert.Empty(envelope.DeTaiTrung);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("không phải json")]
    public void ReadEnvelope_ReturnsNullForMissingOrInvalidJson(string? json)
    {
        Assert.Null(DuplicateCheckPolicy.ReadEnvelope(json));
    }
}
