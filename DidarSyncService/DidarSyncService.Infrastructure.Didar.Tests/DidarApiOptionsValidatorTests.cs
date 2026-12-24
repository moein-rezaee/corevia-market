using DidarSyncService.Application.Options;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DidarSyncService.Infrastructure.Didar.Tests;

public sealed class DidarApiOptionsValidatorTests
{
    [Fact]
    public void Validate_fails_in_production_when_approved_invoice_statuses_are_empty()
    {
        var validator = new DidarApiOptionsValidator(new TestHostEnvironment("Production"));

        var result = validator.Validate(null, new DidarApiOptions
        {
            ApprovedInvoiceStatuses = [],
            AllowAllOrderStatuses = false
        });

        Assert.True(result.Failed);
        Assert.Contains("ApprovedInvoiceStatuses", result.FailureMessage);
    }

    [Fact]
    public void Validate_fails_in_production_when_allow_all_statuses_is_enabled()
    {
        var validator = new DidarApiOptionsValidator(new TestHostEnvironment("Production"));

        var result = validator.Validate(null, new DidarApiOptions
        {
            ApprovedInvoiceStatuses = ["Approved"],
            AllowAllOrderStatuses = true
        });

        Assert.True(result.Failed);
        Assert.Contains("AllowAllOrderStatuses", result.FailureMessage);
    }

    [Fact]
    public void Validate_allows_non_production_without_approved_invoice_statuses()
    {
        var validator = new DidarApiOptionsValidator(new TestHostEnvironment("Development"));

        var result = validator.Validate(null, new DidarApiOptions
        {
            ApprovedInvoiceStatuses = [],
            AllowAllOrderStatuses = false
        });

        Assert.False(result.Failed);
    }

    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "DidarSyncService.Infrastructure.Didar.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
