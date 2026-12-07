using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using StudentManagerment.Models;
using StudentManagerment.Models.Api;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Integration;

public sealed class AuthAndAdminApiTests
{
    [Fact]
    public async Task RegisterLoginMeAndChangePassword_EndToEndFlowWorks()
    {
        using var factory = new TestSchoolWebAppFactory();
        using var client = HttpTestHelper.CreateApiClient(factory);

        // 1. Register a student
        var registerRes = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            DisplayName = "Api Student",
            Email = "apistudent@example.com",
            Password = "Password123!",
            DateOfBirth = new DateTime(2004, 4, 15)
        });
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);

        // Duplicate registration returns 409 Conflict
        var dupRes = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            DisplayName = "Api Student",
            Email = "apistudent@example.com",
            Password = "Password123!",
            DateOfBirth = new DateTime(2004, 4, 15)
        });
        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);

        // 2. Unauthenticated /api/auth/me returns 401
        var unauthMe = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthMe.StatusCode);

        // 3. Wrong password returns 401
        var badLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "apistudent@example.com",
            Password = "WrongPassword1!"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

        // 4. Valid login returns JWT and allows /api/auth/me
        await HttpTestHelper.AuthenticateBearerAsync(client, "apistudent@example.com", "Password123!");
        var meRes = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        var me = await meRes.Content.ReadFromJsonAsync<CurrentUserResponse>();
        Assert.NotNull(me);
        Assert.Equal("apistudent@example.com", me.Email);
        Assert.Equal("Api Student", me.DisplayName);
        Assert.Equal(AccountRole.Student, me.Role);

        // 5. Change password and login with the new password
        var changeRes = await client.PostAsJsonAsync("/api/auth/change-password", new ChangePasswordRequest
        {
            CurrentPassword = "Password123!",
            NewPassword = "NewPassword456!"
        });
        Assert.Equal(HttpStatusCode.OK, changeRes.StatusCode);

        client.DefaultRequestHeaders.Authorization = null;
        var newToken = await HttpTestHelper.LoginAsApiUserAsync(client, "apistudent@example.com", "NewPassword456!");
        Assert.False(string.IsNullOrWhiteSpace(newToken));
    }

    [Fact]
    public async Task AdminUsersApi_EnforcesRoleAuthorizationAndCreatesTeacherAccount()
    {
        using var factory = new TestSchoolWebAppFactory();
        using var client = HttpTestHelper.CreateApiClient(factory);

        // Unauthenticated -> 401
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/users")).StatusCode);

        // Student token -> 403 Forbidden
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            DisplayName = "Student User",
            Email = "student.role@example.com",
            Password = "Password123!",
            DateOfBirth = new DateTime(2004, 1, 1)
        });
        await HttpTestHelper.AuthenticateBearerAsync(client, "student.role@example.com", "Password123!");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/users")).StatusCode);

        // Admin token -> 200 OK and 201 Created for new Teacher
        await HttpTestHelper.AuthenticateBearerAsync(
            client,
            TestSchoolWebAppFactory.DefaultAdminEmail,
            TestSchoolWebAppFactory.DefaultAdminPassword);

        var listRes = await client.GetAsync("/api/admin/users");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);

        var createRes = await client.PostAsJsonAsync("/api/admin/users", new CreateUserRequest
        {
            DisplayName = "Teacher One",
            Email = "teacher.one@example.com",
            Password = "Password123!",
            Role = AccountRole.Teacher
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        using var createdJson = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync());
        Assert.Equal(AccountRole.Lecturer, createdJson.RootElement.GetProperty("role").GetString());
        Assert.True(createdJson.RootElement.GetProperty("instructorId").GetInt32() > 0);
    }

    [Fact]
    public async Task AdminEnrollmentsApi_EnrollsUnenrollsAndRejectsUnknownStudent()
    {
        using var factory = new TestSchoolWebAppFactory();
        using var client = HttpTestHelper.CreateApiClient(factory);

        await HttpTestHelper.AuthenticateBearerAsync(
            client,
            TestSchoolWebAppFactory.DefaultAdminEmail,
            TestSchoolWebAppFactory.DefaultAdminPassword);

        var getRes = await client.GetAsync("/api/admin/enrollments");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        // Move student 1 to course 2
        var enrollRes = await client.PostAsJsonAsync("/api/admin/enrollments", new EnrollmentRequest
        {
            StudentId = 1,
            CourseId = 2
        });
        Assert.Equal(HttpStatusCode.OK, enrollRes.StatusCode);
        using (var doc = JsonDocument.Parse(await enrollRes.Content.ReadAsStringAsync()))
        {
            Assert.Equal(2, doc.RootElement.GetProperty("courseId").GetInt32());
        }

        // Unenroll student 1 (CourseId = null)
        var unenrollRes = await client.PostAsJsonAsync("/api/admin/enrollments", new EnrollmentRequest
        {
            StudentId = 1,
            CourseId = null
        });
        Assert.Equal(HttpStatusCode.OK, unenrollRes.StatusCode);

        // Unknown student -> 404 NotFound
        var missingRes = await client.PostAsJsonAsync("/api/admin/enrollments", new EnrollmentRequest
        {
            StudentId = 9999,
            CourseId = 1
        });
        Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);

        // Non-existent course -> 400 BadRequest
        var badCourseRes = await client.PostAsJsonAsync("/api/admin/enrollments", new EnrollmentRequest
        {
            StudentId = 1,
            CourseId = 9999
        });
        Assert.Equal(HttpStatusCode.BadRequest, badCourseRes.StatusCode);
    }
}
