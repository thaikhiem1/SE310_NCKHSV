using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Services.GroupResearch;
using Xunit;

namespace NckhManagement.Api.Tests;

public class AcademicEligibilityAdapterTests
{
    private sealed class Environment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "NckhManagement.Api.Tests";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
    private static readonly NguoiDung Student = new() { MaSo = "TEST123" };

    [Fact]
    public async Task DevelopmentUsesClearlyLabeledMock()
    {
        var config = new ConfigurationBuilder().Build();
        var result = await new AcademicEligibilityAdapter(new Environment("Development"), config)
            .GetCreditsAsync(Student, CancellationToken.None);
        Assert.Equal(120, result.Credits);
        Assert.Contains("Mock", result.Source);
    }

    [Fact]
    public async Task ProductionNeverAssumesEligibility()
    {
        var config = new ConfigurationBuilder().Build();
        var result = await new AcademicEligibilityAdapter(new Environment("Production"), config)
            .GetCreditsAsync(Student, CancellationToken.None);
        Assert.Null(result.Credits);
    }

    [Fact]
    public async Task SpecificStudentMockOverridesDefault()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ACADEMIC_MOCK_DEFAULT_CREDITS"] = "100",
            ["ACADEMIC_MOCK_CREDITS_TEST123"] = "150"
        }).Build();
        var result = await new AcademicEligibilityAdapter(new Environment("Development"), config)
            .GetCreditsAsync(Student, CancellationToken.None);
        Assert.Equal(150, result.Credits);
    }
}
