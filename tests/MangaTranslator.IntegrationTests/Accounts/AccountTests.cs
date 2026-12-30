using System.Net;
using System.Net.Http.Json;
using MangaTranslator.Api.Auth;
using MangaTranslator.Infrastructure.Persistence;
using MangaTranslator.Tests.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MangaTranslator.IntegrationTests.Accounts;

public sealed class AccountTests
{
    private const string Email = "reader@example.com";

    [Fact]
    [Trait("Requirement", "FR-001-01")]
    [Trait("Requirement", "FR-001-04")]
    public async Task Registering_logs_in_and_the_same_details_work_again()
    {
        await using var app = await TestApp.StartAsync();
        using var first = await app.LogInNewUserAsync(Email);
        using var second = await app.OpenBrowserAsync();

        var me = await first.GetFromJsonAsync<UserResponse>("/api/auth/me");
        var login = await LogInAsync(second, $"  {Email.ToUpperInvariant()} ", TestApp.Password);

        Assert.Equal(Email, me!.Email);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(me.Id, (await second.GetFromJsonAsync<UserResponse>("/api/auth/me"))!.Id);
    }

    [Fact]
    [Trait("Requirement", "FR-001-02")]
    public async Task An_email_is_taken_regardless_of_letter_case()
    {
        await using var app = await TestApp.StartAsync();
        using var first = await app.LogInNewUserAsync(Email);
        using var second = await app.OpenBrowserAsync();

        var response = await RegisterAsync(second, "Reader@Example.com", "another password");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(second, Email, TestApp.Password)).StatusCode);
    }

    [Theory]
    [InlineData("new@example.com", "123456789", "password", "10")]
    [InlineData("new@example.com", null, "password", "10")]
    [InlineData("not an email", TestApp.Password, "email", "valid")]
    [InlineData(null, TestApp.Password, "email", "valid")]
    [Trait("Requirement", "FR-001-03")]
    public async Task Invalid_details_are_refused_with_the_field_at_fault(
        string? email, string? password, string field, string expectedText)
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.OpenBrowserAsync();

        var response = await RegisterAsync(browser, email, password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(expectedText, Assert.Single(problem!.Errors[field]));
    }

    [Fact]
    [Trait("Requirement", "FR-001-05")]
    public async Task A_failed_login_does_not_reveal_whether_the_email_exists()
    {
        await using var app = await TestApp.StartAsync();
        using var owner = await app.LogInNewUserAsync(Email);
        using var stranger = await app.OpenBrowserAsync();

        var unknownEmail = await LogInAsync(stranger, "nobody@example.com", TestApp.Password);
        var wrongPassword = await LogInAsync(stranger, Email, "wrong password");

        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(await GetDetailAsync(unknownEmail), await GetDetailAsync(wrongPassword));
    }

    [Fact]
    [Trait("Requirement", "FR-001-06")]
    public async Task Five_failed_logins_lock_the_account_for_five_minutes()
    {
        await using var app = await TestApp.StartAsync();
        using var owner = await app.LogInNewUserAsync(Email);
        using var stranger = await app.OpenBrowserAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await LogInAsync(stranger, Email, "wrong password");
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await LogInAsync(stranger, Email, TestApp.Password)).StatusCode);

        // Identity measures the lock with the system clock, so the stored end is checked and then moved.
        await using var scope = app.Api.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MangaTranslatorDbContext>();
        var user = await database.Users.SingleAsync();
        var remaining = user.LockoutEnd!.Value - DateTimeOffset.UtcNow;
        Assert.InRange(remaining, TimeSpan.FromMinutes(4.5), TimeSpan.FromMinutes(5));
        user.LockoutEnd = DateTimeOffset.UtcNow.AddSeconds(-1);
        await database.SaveChangesAsync();

        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(stranger, Email, TestApp.Password)).StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-001-08")]
    [Trait("Requirement", "FR-001-11")]
    public async Task Logging_out_ends_access()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/projects")).StatusCode);

        var logout = await browser.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/projects")).StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-001-07")]
    public async Task A_login_is_extended_by_use_and_ends_after_two_idle_weeks()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        app.Clock.Advance(TimeSpan.FromDays(10));
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);
        app.Clock.Advance(TimeSpan.FromDays(10));
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);
        app.Clock.Advance(TimeSpan.FromDays(15));
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-001-09")]
    public async Task Changing_the_password_ends_other_logins_only()
    {
        await using var app = await TestApp.StartAsync();
        using var first = await app.LogInNewUserAsync(Email);
        using var second = await app.OpenBrowserAsync();
        await LogInAsync(second, Email, TestApp.Password);

        var wrong = await first.PostAsJsonAsync(
            "/api/auth/change-password", new ChangePasswordRequest("wrong password", "a new password"));
        var right = await first.PostAsJsonAsync(
            "/api/auth/change-password", new ChangePasswordRequest(TestApp.Password, "a new password"));
        app.Clock.Advance(TimeSpan.FromSeconds(61));

        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await first.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-001-10")]
    public async Task Deleting_the_account_removes_projects_and_files()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync(Email);
        using var other = await app.LogInNewUserAsync();
        await browser.CreateProjectAsync(("page.png", TestFiles.Png()));
        var otherProjectId = await other.CreateProjectAsync(("page.png", TestFiles.Png()));
        await app.RunWorkerAsync();

        var wrong = await browser.PostAsJsonAsync("/api/auth/delete-account", new DeleteAccountRequest("wrong"));
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);

        var right = await browser.PostAsJsonAsync(
            "/api/auth/delete-account", new DeleteAccountRequest(TestApp.Password));
        await app.RunWorkerAsync();

        Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LogInAsync(browser, Email, TestApp.Password)).StatusCode);
        Assert.Contains(otherProjectId.ToString("N"), Assert.Single(app.StoredFiles()));
        await using var scope = app.Api.Services.CreateAsyncScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<MangaTranslatorDbContext>().Projects.CountAsync());
    }

    [Fact]
    [Trait("Requirement", "FR-001-12")]
    public async Task A_change_without_an_antiforgery_token_is_refused()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();
        var projectId = await browser.CreateProjectAsync(("page.png", TestFiles.Png()));

        using var forged = new HttpRequestMessage(HttpMethod.Delete, $"/api/projects/{projectId}");
        forged.Headers.Add(AntiforgeryProtection.HeaderName, "forged");
        var response = await browser.SendAsync(forged);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync($"/api/projects/{projectId}")).StatusCode);

        using var withoutToken = app.Api.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await LogInAsync(withoutToken, Email, TestApp.Password)).StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-001-13")]
    public async Task The_eleventh_login_attempt_in_a_minute_is_refused()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.OpenBrowserAsync();
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var response = await LogInAsync(browser, "nobody@example.com", "wrong password");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var refused = await LogInAsync(browser, "nobody@example.com", "wrong password");

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Contains("later", await GetDetailAsync(refused));
    }

    [Fact]
    [Trait("Requirement", "FR-001-14")]
    public async Task The_password_is_hashed_and_never_shown()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.OpenBrowserAsync();

        var response = await RegisterAsync(browser, Email, TestApp.Password);

        await using var scope = app.Api.Services.CreateAsyncScope();
        var user = await scope.ServiceProvider.GetRequiredService<MangaTranslatorDbContext>().Users.SingleAsync();
        Assert.DoesNotContain(TestApp.Password, user.PasswordHash);
        Assert.DoesNotContain(TestApp.Password, await response.Content.ReadAsStringAsync());
        Assert.NotEmpty(app.Logs.Messages);
        Assert.DoesNotContain(app.Logs.Messages, message => message.Contains(TestApp.Password));
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient browser, string? email, string? password) =>
        browser.PostAsJsonAsync("/api/auth/register", new CredentialsRequest(email, password));

    private static Task<HttpResponseMessage> LogInAsync(HttpClient browser, string email, string password) =>
        browser.PostAsJsonAsync("/api/auth/login", new CredentialsRequest(email, password));

    private static async Task<string> GetDetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail!;
}
