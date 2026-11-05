using NckhManagement.Api.Models.DTOs.Registrations.Configuration;
using NckhManagement.Api.Services.ConfigChangeRequests;
using NckhManagement.Api.Services.Registrations;
using Xunit;

namespace NckhManagement.Api.Tests;

public sealed class ConfigChangeDiffTests
{
    private static readonly DateTimeOffset Starts = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);

    private static RegistrationWizardRequest Wizard(bool midTerm = false)
    {
        var moc = RegistrationWizardValidator.Milestones.Keys
            .Where(x => midTerm || x != "BaoCaoGiuaKy")
            .Select(code => new RegistrationMilestone(code,
                code == "DangKyDeTai" ? Starts.AddDays(1) : null, Starts.AddMonths(6), true)).ToList();
        return new RegistrationWizardRequest(moc,
            new RegistrationRules(2, 4, 20, 5, 30, 70, 1, 2, 3, 2, 1, 1, 1),
            new RegistrationScoring(30, 30, 40, 5,
                [new(1, 30, null), new(2, 30, null), new(3, 40, null)],
                [new("Không đạt", 0, 5), new("Đạt", 5, 10)]),
            new RegistrationModules(midTerm, ["BaoCaoCuoiKy", "SourceCode"]));
    }

    [Fact]
    public void IdenticalWizards_HaveNoChanges() =>
        Assert.Empty(ConfigChangeDiff.Compare(Wizard(), Wizard()));

    [Fact]
    public void RuleChange_IsReportedWithGroupPrefixedKey()
    {
        var after = Wizard() with { QuyTac = Wizard().QuyTac! with { SoTVToiDa = 6 } };

        var change = Assert.Single(ConfigChangeDiff.Compare(Wizard(), after));
        Assert.Equal("quyTac.soTVToiDa", change.Key);
        Assert.Equal(4, change.Old);
        Assert.Equal(6, change.New);
    }

    [Fact]
    public void DeadlineDifferenceWithinTheSameMinute_IsIgnored()
    {
        var after = Wizard();
        after.MocThoiGian![5] = after.MocThoiGian[5] with { HanChot = after.MocThoiGian[5].HanChot!.Value.AddSeconds(30) };

        Assert.Empty(ConfigChangeDiff.Compare(Wizard(), after));
    }

    [Fact]
    public void DeadlineChange_IsReportedByMilestoneCode()
    {
        var after = Wizard();
        var index = after.MocThoiGian!.FindIndex(m => m.LoaiMoc == "BaoVe");
        after.MocThoiGian[index] = after.MocThoiGian[index] with { HanChot = after.MocThoiGian[index].HanChot!.Value.AddDays(7) };

        var change = Assert.Single(ConfigChangeDiff.Compare(Wizard(), after));
        Assert.Equal("mocThoiGian.BaoVe.hanChot", change.Key);
    }

    [Fact]
    public void EnablingMidTerm_CountsMilestoneAndModuleChanges()
    {
        var changes = ConfigChangeDiff.Compare(Wizard(), Wizard(midTerm: true));

        Assert.Equal(4, changes.Count);
        Assert.Contains(changes, c => c.Key == "module.batBaoCaoGiuaKy");
        Assert.Equal(3, changes.Count(c => c.Key.StartsWith("mocThoiGian.BaoCaoGiuaKy.")));
    }

    [Fact]
    public void GradeScaleChange_IsASingleChange()
    {
        var after = Wizard() with
        {
            ChamDiem = Wizard().ChamDiem! with { ThangXepLoai = [new("Không đạt", 0, 4), new("Đạt", 4, 10)] }
        };

        var change = Assert.Single(ConfigChangeDiff.Compare(Wizard(), after));
        Assert.Equal("chamDiem.thangXepLoai", change.Key);
    }

    [Fact]
    public void ToMap_SeparatesOldAndNewValues()
    {
        var after = Wizard() with { QuyTac = Wizard().QuyTac! with { SoTVToiDa = 6 } };
        var changes = ConfigChangeDiff.Compare(Wizard(), after);

        Assert.Equal(4, ConfigChangeDiff.ToMap(changes, useNew: false)["quyTac.soTVToiDa"]);
        Assert.Equal(6, ConfigChangeDiff.ToMap(changes, useNew: true)["quyTac.soTVToiDa"]);
    }
}
