using StudentManagerment.Models;

namespace StudentManagerment.Tests.Models;

public sealed class AccountRoleTests
{
    [Theory]
    [InlineData("Admin", true)]
    [InlineData("Lecturer", true)]
    [InlineData("Instructor", true)]
    [InlineData("Teacher", true)]
    [InlineData("Student", true)]
    [InlineData("admin", false)]
    [InlineData("Guest", false)]
    [InlineData(null, false)]
    public void IsValid_ReturnsExpectedResult(string? role, bool expected)
    {
        Assert.Equal(expected, AccountRole.IsValid(role));
    }

    [Theory]
    [InlineData("admin", AccountRole.Admin)]
    [InlineData(" ADMIN ", AccountRole.Admin)]
    [InlineData("student", AccountRole.Student)]
    [InlineData("lecturer", AccountRole.Lecturer)]
    [InlineData("teacher", AccountRole.Lecturer)]
    [InlineData("instructor", AccountRole.Lecturer)]
    [InlineData("  CustomRole  ", "CustomRole")]
    public void Normalize_NormalizesKnownRolesAndTrimsUnknown(string input, string expected)
    {
        Assert.Equal(expected, AccountRole.Normalize(input));
    }
}
