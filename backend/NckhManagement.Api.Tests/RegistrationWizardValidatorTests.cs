using NckhManagement.Api.Models.DTOs.Registrations.Configuration;
using NckhManagement.Api.Services.Registrations;
using Xunit;

namespace NckhManagement.Api.Tests;

public sealed class RegistrationWizardValidatorTests
{
    private static readonly DateTimeOffset Starts = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Ends = new(2027, 11, 1, 0, 0, 0, TimeSpan.Zero);

    private static RegistrationWizardRequest Valid()
    {
        var moc = RegistrationWizardValidator.Milestones.Keys
            .Where(x => x != "BaoCaoGiuaKy")
            .Select(code => new RegistrationMilestone(code,
                code == "DangKyDeTai" ? Starts.AddDays(1) : null,
                code switch
                {
                    "PhucKhao" => Starts.AddMonths(7),
                    "HoSoLuuTru" => Starts.AddMonths(8),
                    "NghiemThu" => Starts.AddMonths(9),
                    _ => Starts.AddMonths(6)
                }, true)).ToList();
        return new RegistrationWizardRequest(moc,
            new RegistrationRules(2, 4, 20, 5, 30, 70, 1, 2, 3, 2, 1, 1, 1),
            new RegistrationScoring(30, 30, 40, 5,
                [new(1, 30, null), new(2, 30, null), new(3, 40, null)],
                [new("Không đạt", 0, 5), new("Đạt", 5, 6.5m), new("Khá", 6.5m, 8),
                    new("Giỏi", 8, 9), new("Xuất sắc", 9, 10)]),
            new RegistrationModules(false, ["BaoCaoCuoiKy", "SourceCode"]));
    }

    [Fact]
    public void CompleteWizard_IsValid() =>
        Assert.True(RegistrationWizardValidator.Validate(Valid(), Starts, Ends).HopLe);

    [Fact]
    public void IncompleteDraft_IsNotValid() =>
        Assert.False(RegistrationWizardValidator.Validate(new RegistrationWizardRequest(null, null, null, null), Starts, Ends).HopLe);

    [Fact]
    public void RejectsTwoIndependentWeightSums()
    {
        var good = Valid();
        var invalidSource = good with { ChamDiem = good.ChamDiem! with { TrongSoGVHD = 20 } };
        Assert.Contains("chamDiem", RegistrationWizardValidator.Validate(invalidSource, Starts, Ends).Loi.Keys);
        var scoring = good.ChamDiem!;
        var invalidRubric = good with { ChamDiem = scoring with { Rubric = [new(1, 20, null), new(2, 30, null), new(3, 40, null)] } };
        Assert.Contains("chamDiem.rubric", RegistrationWizardValidator.Validate(invalidRubric, Starts, Ends).Loi.Keys);
    }

    [Fact]
    public void RegistrationNeedsAnOpeningTime()
    {
        var good = Valid();
        var invalid = good with { MocThoiGian = good.MocThoiGian!.Select(x =>
            x.LoaiMoc == "DangKyDeTai" ? x with { ThoiGianBatDau = null } : x).ToList() };
        Assert.Contains("mocThoiGian.DangKyDeTai.thoiGianBatDau",
            RegistrationWizardValidator.Validate(invalid, Starts, Ends).Loi.Keys);
    }

    [Fact]
    public void MiddleTermEnabled_RequiresMilestone()
    {
        var good = Valid();
        var invalid = good with { Module = good.Module! with { BatBaoCaoGiuaKy = true } };
        Assert.False(RegistrationWizardValidator.Validate(invalid, Starts, Ends).HopLe);
    }

    [Fact]
    public void NonContiguousGradeScale_IsRejected()
    {
        var good = Valid();
        var band = good.ChamDiem!.ThangXepLoai!.ToList();
        band[1] = band[1] with { Tu = 5.5m };
        var invalid = good with { ChamDiem = good.ChamDiem with { ThangXepLoai = band } };
        Assert.Contains("chamDiem.thangXepLoai", RegistrationWizardValidator.Validate(invalid, Starts, Ends).Loi.Keys);
    }


    [Fact]
    public void RejectsPrecisionThatPostgresWouldRound()
    {
        var good = Valid();
        var invalid = good with { ChamDiem = good.ChamDiem! with { TrongSoGVHD = 30.005m, TrongSoGVPB = 29.995m } };
        Assert.False(RegistrationWizardValidator.Validate(invalid, Starts, Ends).HopLe);
    }
    [Fact]
    public void DuplicateMilestone_IsRejected()
    {
        var good = Valid();
        var invalid = good with { MocThoiGian = [.. good.MocThoiGian!, good.MocThoiGian![0]] };
        Assert.False(RegistrationWizardValidator.Validate(invalid, Starts, Ends).HopLe);
    }
    [Fact]
    public void MilestoneWithoutDeadline_IsRejectedEvenWhenFlagIsOff()
    {
        var draft = Valid();
        var moc = draft.MocThoiGian!.Select(x => x.LoaiMoc == "ChamGVPB"
            ? x with { BatBuoc = false, HanChot = null } : x).ToList();
        Assert.False(RegistrationWizardValidator.Validate(draft with { MocThoiGian = moc }, Starts, Ends).HopLe);
    }

    [Fact]
    public void MandatoryMilestoneWithoutDeadline_IsRejected()
    {
        var draft = Valid();
        var moc = draft.MocThoiGian!.Select(x => x.LoaiMoc == "ChamGVPB"
            ? x with { BatBuoc = true, HanChot = null } : x).ToList();
        Assert.Contains("mocThoiGian.ChamGVPB.hanChot",
            RegistrationWizardValidator.Validate(draft with { MocThoiGian = moc }, Starts, Ends).Loi.Keys);
    }

    [Fact]
    public void EmptyRequiredDocuments_IsAllowed()
    {
        var draft = Valid();
        Assert.True(RegistrationWizardValidator.Validate(draft with {
            Module = draft.Module! with { DanhMucHoSoBatBuoc = [] }
        }, Starts, Ends).HopLe);
    }

}
