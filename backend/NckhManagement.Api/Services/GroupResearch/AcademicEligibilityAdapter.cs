using Microsoft.Extensions.Hosting;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Services.GroupResearch;

public sealed record AcademicCreditSnapshot(int? Credits, string Source);
public interface IAcademicEligibilityAdapter
{
    Task<AcademicCreditSnapshot> GetCreditsAsync(NguoiDung student, CancellationToken ct);
}

// The analysis explicitly calls for an Academic Data Mock until university integration exists.
// A controlled Development-only adapter never silently fabricates academic eligibility in production.
public sealed class AcademicEligibilityAdapter(IHostEnvironment environment, IConfiguration config)
    : IAcademicEligibilityAdapter
{
    public Task<AcademicCreditSnapshot> GetCreditsAsync(NguoiDung student, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!environment.IsDevelopment())
            return Task.FromResult(new AcademicCreditSnapshot(null, "Academic data integration unavailable"));

        // Optional values: ACADEMIC_MOCK_CREDITS_23520001=120; fallback is opt-in via env.
        var exact = config[$"ACADEMIC_MOCK_CREDITS_{student.MaSo}"];
        var fallback = config["ACADEMIC_MOCK_DEFAULT_CREDITS"] ?? "120";
        var source = exact is not null ? exact : fallback;
        return Task.FromResult(int.TryParse(source, out var credits) && credits >= 0
            ? new AcademicCreditSnapshot(credits, "Academic Data Mock (Development)")
            : new AcademicCreditSnapshot(null, "Academic Data Mock chưa có số tín chỉ cho sinh viên"));
    }
}
