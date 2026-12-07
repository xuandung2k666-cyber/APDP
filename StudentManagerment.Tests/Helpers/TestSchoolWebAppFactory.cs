using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace StudentManagerment.Tests.Helpers;

public sealed class TestSchoolWebAppFactory : WebApplicationFactory<Program>
{
    public const string DefaultSigningKey = "TestSigningKey_AtLeast32BytesLong_1234567890!";
    public const string DefaultAdminEmail = "admin-test@example.com";
    public const string DefaultAdminPassword = "AdminPassword123!";

    private readonly TempDirectoryScope _dataDirectory = new();

    public string DataDirectory => _dataDirectory.Path;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Data:Directory", _dataDirectory.Path);
        builder.UseSetting("Jwt:SigningKey", DefaultSigningKey);
        builder.UseSetting("Jwt:Issuer", "StudentManagerment.Tests");
        builder.UseSetting("Jwt:Audience", "StudentManagerment.Tests.Client");
        builder.UseSetting("AdminSeed:Email", DefaultAdminEmail);
        builder.UseSetting("AdminSeed:Password", DefaultAdminPassword);
        builder.UseSetting("AdminSeed:DisplayName", "Test Admin");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _dataDirectory.Dispose();
        }
    }
}
