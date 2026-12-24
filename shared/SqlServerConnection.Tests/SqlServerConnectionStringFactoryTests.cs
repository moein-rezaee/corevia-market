using SqlServerConnection;
using Xunit;

namespace SqlServerConnection.Tests;

public sealed class SqlServerConnectionStringFactoryTests
{
    [Theory]
    [InlineData("server/Sepidar")]
    [InlineData(@"server\Sepidar")]
    public void Build_UsesIntegratedSecurityForNamedInstanceWithoutCredentials(string host)
    {
        var result = SqlServerConnectionStringFactory.Build(host, "1433", "Sepidar01", null, null);

        Assert.Equal(
            @"Server=server\Sepidar;Database=Sepidar01;Integrated Security=True;TrustServerCertificate=True;",
            result);
    }

    [Fact]
    public void Build_PreservesSqlLoginBehavior()
    {
        var result = SqlServerConnectionStringFactory.Build("192.0.2.5", "1433", "Sepidar01", "operator", "secret");

        Assert.Equal(
            "Server=192.0.2.5,1433;Database=Sepidar01;User Id=operator;Password=secret;TrustServerCertificate=True;",
            result);
    }

    [Fact]
    public void Build_PreservesLegacyDefaultSaUserWhenOnlyPasswordExists()
    {
        var result = SqlServerConnectionStringFactory.Build("sqlserver", "1433", "Sepidar01", null, "secret");

        Assert.Contains("User Id=sa;Password=secret;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_RejectsUserWithoutPassword()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            SqlServerConnectionStringFactory.Build("sqlserver", "1433", "Sepidar01", "sa", null));

        Assert.Contains("credentials are incomplete", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
