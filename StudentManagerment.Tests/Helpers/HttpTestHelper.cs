using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using StudentManagerment.Models.Api;

namespace StudentManagerment.Tests.Helpers;

public static partial class HttpTestHelper
{
    [GeneratedRegex(@"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex AntiForgeryTokenRegex();

    public static HttpClient CreateMvcClient(
        TestSchoolWebAppFactory factory,
        bool allowAutoRedirect = false,
        bool handleCookies = true) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = allowAutoRedirect,
            HandleCookies = handleCookies
        });

    public static HttpClient CreateApiClient(TestSchoolWebAppFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

    public static async Task<string> LoginAsApiUserAsync(
        HttpClient client,
        string email,
        string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.NotNull(token);
        Assert.False(string.IsNullOrWhiteSpace(token.AccessToken));
        return token.AccessToken;
    }

    public static async Task AuthenticateBearerAsync(
        HttpClient client,
        string email,
        string password)
    {
        var token = await LoginAsApiUserAsync(client, email, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var match = AntiForgeryTokenRegex().Match(html);
        Assert.True(match.Success, $"Could not find __RequestVerificationToken on page '{url}'.");
        return match.Groups[1].Value;
    }

    public static async Task<HttpResponseMessage> LoginMvcAsync(
        HttpClient client,
        string email,
        string password)
    {
        var token = await GetAntiForgeryTokenAsync(client, "/Account/Login");
        using var form = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Email", email),
            new KeyValuePair<string, string>("Password", password),
            new KeyValuePair<string, string>("RememberMe", "false")
        ]);
        return await client.PostAsync("/Account/Login", form);
    }
}
