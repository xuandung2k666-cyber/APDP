using System.Net;
using System.Net.Http.Json;
using StudentManagerment.Models;
using StudentManagerment.Models.Api;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Integration;

public sealed class MvcAuthAndWorkflowTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/Students")]
    [InlineData("/Courses")]
    [InlineData("/Admin/Users")]
    [InlineData("/Enrollments")]
    [InlineData("/Lecturer/Dashboard")]
    [InlineData("/StudentPortal/Dashboard")]
    public async Task ProtectedMvcRoutes_RedirectUnauthenticatedUsersToLogin(string path)
    {
        using var factory = new TestSchoolWebAppFactory();
        using var client = HttpTestHelper.CreateMvcClient(factory, allowAutoRedirect: false);

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.StartsWith("/Account/Login", response.Headers.Location!.PathAndQuery, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("/Account/Login")]
    [InlineData("/Account/Register")]
    public async Task PublicAuthPages_ReturnOkWithoutAuthentication(string path)
    {
        using var factory = new TestSchoolWebAppFactory();
        using var client = HttpTestHelper.CreateMvcClient(factory);

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AdminCookieLogin_GrantsAccessToAdminPagesAndCreatesStudent()
    {
        using var factory = new TestSchoolWebAppFactory();
        using var client = HttpTestHelper.CreateMvcClient(factory, allowAutoRedirect: false);

        var loginRes = await HttpTestHelper.LoginMvcAsync(
            client,
            TestSchoolWebAppFactory.DefaultAdminEmail,
            TestSchoolWebAppFactory.DefaultAdminPassword);

        Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);

        var homeRes = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, homeRes.StatusCode);

        var usersRes = await client.GetAsync("/Admin/Users");
        Assert.Equal(HttpStatusCode.OK, usersRes.StatusCode);

        // Create a student through MVC POST with AntiForgeryToken
        var token = await HttpTestHelper.GetAntiForgeryTokenAsync(client, "/Students/Create");
        using var createForm = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("StudentCode", "SV777"),
            new KeyValuePair<string, string>("FullName", "MVC Test Student"),
            new KeyValuePair<string, string>("Email", "mvctest@example.com"),
            new KeyValuePair<string, string>("DateOfBirth", "2004-07-07"),
            new KeyValuePair<string, string>("CourseId", "1")
        ]);
        var createRes = await client.PostAsync("/Students/Create", createForm);
        Assert.Equal(HttpStatusCode.Redirect, createRes.StatusCode);

        var studentsRes = await client.GetAsync("/Students");
        var html = await studentsRes.Content.ReadAsStringAsync();
        Assert.Contains("SV777", html);
        Assert.Contains("MVC Test Student", html);
    }

    [Fact]
    public async Task StudentCookieLogin_RedirectsHomeToStudentPortalAndBlocksAdminRoutes()
    {
        using var factory = new TestSchoolWebAppFactory();

        // Register student via API first
        using (var apiClient = HttpTestHelper.CreateApiClient(factory))
        {
            var reg = await apiClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest
            {
                DisplayName = "Portal Student",
                Email = "portal.student@example.com",
                Password = "Password123!",
                DateOfBirth = new DateTime(2004, 2, 20)
            });
            reg.EnsureSuccessStatusCode();
        }

        using var mvcClient = HttpTestHelper.CreateMvcClient(factory, allowAutoRedirect: false);
        var loginRes = await HttpTestHelper.LoginMvcAsync(mvcClient, "portal.student@example.com", "Password123!");
        Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);

        // Home redirects Student to /StudentPortal/Dashboard
        var homeRes = await mvcClient.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, homeRes.StatusCode);
        Assert.Equal("/StudentPortal/Dashboard", homeRes.Headers.Location?.OriginalString);

        Assert.Equal(HttpStatusCode.OK, (await mvcClient.GetAsync("/StudentPortal/Dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await mvcClient.GetAsync("/Courses")).StatusCode);

        // Admin-only routes are forbidden for Student
        var adminUsersRes = await mvcClient.GetAsync("/Admin/Users");
        Assert.Equal(HttpStatusCode.Redirect, adminUsersRes.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", adminUsersRes.Headers.Location?.PathAndQuery, StringComparison.OrdinalIgnoreCase);

        var createStudentRes = await mvcClient.GetAsync("/Students/Create");
        Assert.Equal(HttpStatusCode.Redirect, createStudentRes.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", createStudentRes.Headers.Location?.PathAndQuery, StringComparison.OrdinalIgnoreCase);

        // Student can join and leave a course via MVC POST
        var joinToken = await HttpTestHelper.GetAntiForgeryTokenAsync(mvcClient, "/Courses");
        using var joinForm = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", joinToken)
        ]);
        var joinRes = await mvcClient.PostAsync("/Courses/Join/1", joinForm);
        Assert.Equal(HttpStatusCode.Redirect, joinRes.StatusCode);

        var myCoursesHtml = await (await mvcClient.GetAsync("/Courses/MyCourses")).Content.ReadAsStringAsync();
        Assert.Contains("CS101", myCoursesHtml);

        var leaveToken = await HttpTestHelper.GetAntiForgeryTokenAsync(mvcClient, "/Courses");
        using var leaveForm = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", leaveToken)
        ]);
        var leaveRes = await mvcClient.PostAsync("/Courses/Leave/1", leaveForm);
        Assert.Equal(HttpStatusCode.Redirect, leaveRes.StatusCode);
    }

    [Fact]
    public async Task LecturerCookieLogin_RedirectsHomeToLecturerDashboardAndBlocksAdminRoutes()
    {
        using var factory = new TestSchoolWebAppFactory();

        // Create Lecturer account as Admin via API
        using (var apiClient = HttpTestHelper.CreateApiClient(factory))
        {
            await HttpTestHelper.AuthenticateBearerAsync(
                apiClient,
                TestSchoolWebAppFactory.DefaultAdminEmail,
                TestSchoolWebAppFactory.DefaultAdminPassword);

            var createRes = await apiClient.PostAsJsonAsync("/api/admin/users", new CreateUserRequest
            {
                DisplayName = "Giang Vien A",
                Email = "quocbao@example.com",
                Password = "Password123!",
                Role = AccountRole.Lecturer,
                InstructorId = 1
            });
            createRes.EnsureSuccessStatusCode();
        }

        using var mvcClient = HttpTestHelper.CreateMvcClient(factory, allowAutoRedirect: false);
        var loginRes = await HttpTestHelper.LoginMvcAsync(mvcClient, "quocbao@example.com", "Password123!");
        Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);

        var homeRes = await mvcClient.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, homeRes.StatusCode);
        Assert.Equal("/Lecturer/Dashboard", homeRes.Headers.Location?.OriginalString);

        Assert.Equal(HttpStatusCode.OK, (await mvcClient.GetAsync("/Lecturer/Dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await mvcClient.GetAsync("/Courses")).StatusCode);

        var adminRes = await mvcClient.GetAsync("/Admin/Users");
        Assert.Equal(HttpStatusCode.Redirect, adminRes.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", adminRes.Headers.Location?.PathAndQuery, StringComparison.OrdinalIgnoreCase);
    }
}
