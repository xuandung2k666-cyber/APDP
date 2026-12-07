using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Services;

public sealed class AccountServiceTests
{
    [Fact]
    public void RegisterStudent_CreatesUserAndLinkedStudentProfileWithGeneratedCode()
    {
        using var fixture = new SchoolServiceFixture();

        var user = fixture.AccountService.RegisterStudent(
            "  Pham Van An  ",
            "An.Pham@Example.com",
            "SecurePass123",
            new DateTime(2004, 11, 2));

        Assert.Equal("an.pham@example.com", user.Email);
        Assert.Equal("Pham Van An", user.DisplayName);
        Assert.Equal(AccountRole.Student, user.Role);
        Assert.NotNull(user.StudentId);

        var student = fixture.StudentRepo.GetById(user.StudentId!.Value);
        Assert.NotNull(student);
        Assert.Equal("SV004", student.StudentCode);
        Assert.Equal("an.pham@example.com", student.Email);
    }

    [Fact]
    public void RegisterStudent_ThrowsAccountRuleException_WhenEmailAlreadyRegisteredOrLinkedToStudent()
    {
        using var fixture = new SchoolServiceFixture();

        Assert.Throws<AccountRuleException>(() => fixture.AccountService.RegisterStudent(
            "Existing Student Email",
            "minhanh@example.com",
            "SecurePass123",
            new DateTime(2004, 3, 12)));

        fixture.AccountService.RegisterStudent(
            "New User",
            "newuser@example.com",
            "SecurePass123",
            new DateTime(2004, 1, 1));

        Assert.Throws<AccountRuleException>(() => fixture.AccountService.RegisterStudent(
            "New User 2",
            "NEWUSER@example.com",
            "SecurePass123",
            new DateTime(2004, 1, 1)));
    }

    [Fact]
    public void RegisterLecturer_CreatesInstructorProfileAndNormalizesRole()
    {
        using var fixture = new SchoolServiceFixture();

        var user = fixture.AccountService.RegisterLecturer(
            "Tran Van Giang",
            "giang.tran@example.com",
            "SecurePass123");

        Assert.Equal(AccountRole.Lecturer, user.Role);
        Assert.NotNull(user.InstructorId);
        var instructor = fixture.InstructorRepo.GetById(user.InstructorId!.Value);
        Assert.NotNull(instructor);
        Assert.Equal("giang.tran@example.com", instructor.Email);
    }

    [Fact]
    public void Login_ValidatesCredentialsAndReturnsJwtToken()
    {
        using var fixture = new SchoolServiceFixture();
        fixture.AccountService.RegisterStudent(
            "Login Student",
            "login@example.com",
            "SecurePass123",
            new DateTime(2004, 5, 5));

        var tokenResult = fixture.AccountService.Login("LOGIN@example.com", "SecurePass123");
        Assert.False(string.IsNullOrWhiteSpace(tokenResult.AccessToken));
        Assert.Equal("login@example.com", tokenResult.User.Email);

        Assert.Throws<AccountRuleException>(() => fixture.AccountService.Login("login@example.com", "WrongPass"));
        Assert.Throws<AccountRuleException>(() => fixture.AccountService.Login("missing@example.com", "SecurePass123"));
        Assert.Throws<AccountRuleException>(() => fixture.AccountService.Login("", "SecurePass123"));
    }

    [Fact]
    public void CreateUser_ValidatesRolesLinkedProfilesAndPasswordLength()
    {
        using var fixture = new SchoolServiceFixture();

        // Teacher alias normalizes to Lecturer and auto-creates Instructor profile
        var teacher = fixture.AccountService.CreateUser(
            "Teacher One",
            "teacher1@example.com",
            "Password123",
            "Teacher",
            null,
            null);
        Assert.Equal(AccountRole.Lecturer, teacher.Role);
        Assert.NotNull(teacher.InstructorId);

        // Student cannot link to instructor
        Assert.Throws<AccountRuleException>(() => fixture.AccountService.CreateUser(
            "Bad Student",
            "badstudent@example.com",
            "Password123",
            AccountRole.Student,
            null,
            1));

        // Lecturer cannot link to student
        Assert.Throws<AccountRuleException>(() => fixture.AccountService.CreateUser(
            "Bad Lecturer",
            "badlecturer@example.com",
            "Password123",
            AccountRole.Lecturer,
            1,
            null));

        // Short password rejected
        Assert.Throws<AccountRuleException>(() => fixture.AccountService.CreateUser(
            "Short Pass",
            "short@example.com",
            "1234567",
            AccountRole.Student,
            null,
            null));
    }

    [Fact]
    public void ChangePasswordAndResetPassword_UpdateHashedPassword()
    {
        using var fixture = new SchoolServiceFixture();
        var user = fixture.AccountService.RegisterStudent(
            "Pass User",
            "pass@example.com",
            "OldPass123",
            new DateTime(2004, 1, 1));

        Assert.Throws<AccountRuleException>(() =>
            fixture.AccountService.ChangePassword(user.Id, "WrongOld", "NewPass123"));

        fixture.AccountService.ChangePassword(user.Id, "OldPass123", "NewPass123");
        Assert.Throws<AccountRuleException>(() => fixture.AccountService.Login("pass@example.com", "OldPass123"));
        Assert.NotNull(fixture.AccountService.Login("pass@example.com", "NewPass123"));

        fixture.AccountService.ResetPassword(user.Id, "AdminReset123");
        Assert.NotNull(fixture.AccountService.Login("pass@example.com", "AdminReset123"));
    }

    [Fact]
    public void DeleteUser_DeletesNonAdminAndRejectsAdminDeletion()
    {
        using var fixture = new SchoolServiceFixture();
        fixture.AccountService.EnsureBootstrapAdmin("admin@example.com", "Admin123", "Admin");
        var admin = fixture.UserRepo.GetByEmail("admin@example.com")!;
        var student = fixture.AccountService.RegisterStudent(
            "Deletable",
            "delete@example.com",
            "Password123",
            new DateTime(2004, 1, 1));

        Assert.Throws<AccountRuleException>(() => fixture.AccountService.DeleteUser(admin.Id));

        fixture.AccountService.DeleteUser(student.Id);
        Assert.Null(fixture.AccountService.GetUser(student.Id));
    }

    [Fact]
    public void EnsureBootstrapAdmin_IsIdempotentAndThrowsIfNonAdminUsesEmail()
    {
        using var fixture = new SchoolServiceFixture();
        fixture.AccountService.EnsureBootstrapAdmin("admin@example.com", "123456", "Admin");
        fixture.AccountService.EnsureBootstrapAdmin("admin@example.com", "123456", "Admin");

        Assert.Single(fixture.AccountService.GetUsers(), u => u.Email == "admin@example.com");

        fixture.AccountService.RegisterStudent(
            "Normal Student",
            "student@example.com",
            "Password123",
            new DateTime(2004, 1, 1));

        Assert.Throws<InvalidOperationException>(() =>
            fixture.AccountService.EnsureBootstrapAdmin("student@example.com", "123456", "Admin"));
    }
}
