using System.Text.Json;

using CampusCanteen.Api.Features.Sessions.GetMySessions;
using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Mvc.Testing;

namespace CampusCanteen.Api.IntegrationTests.Features.Sessions;

/// <summary>
/// Routes 64 to 66 over HTTP (R44, D78), and the session check behind every route: a sign-in stores a session, the list
/// shows it, ending it or <i>Sign out everywhere</i> signs its device out at its next request.
/// </summary>
[Trait("Rule", "R44")]
public sealed class SessionsEndpointTests : IAsyncLifetime, IDisposable
{
    private const string EdgeOnWindows =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 Edg/140.0.0.0";

    private const string SafariOnIPhone =
        "Mozilla/5.0 (iPhone; CPU iPhone OS 19_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/19.1 Mobile/15E148 Safari/604.1";

    private readonly CanteenApiFactory _factory = new();
    private Account _ana = null!;
    private HttpClient _laptop = null!;
    private HttpClient _phone = null!;

    public async Task InitializeAsync()
    {
        _ana = await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student);
        _laptop = await SignInFromAsync(EdgeOnWindows);
        _phone = await SignInFromAsync(SafariOnIPhone);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_TwoSignIns_When_Listing_Then_ReturnsBothWithTheirDevicesThisOneFirst()
    {
        _factory.Clock.Advance(TimeSpan.FromMinutes(5));

        var response = await _laptop.GetAsync(ApiClientExtensions.MySessions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var sessions = (await response.Content.ReadFromJsonAsync<GetMySessionsResponse>())!.Sessions;
        sessions.Select(session => (session.Device, session.Current)).Should().Equal(("Edge · Windows", true), ("Safari · iPhone", false));
        sessions[0].SignedInAtUtc.Should().Be(sessions[0].LastSeenAtUtc);
        (await StoredSessionsAsync()).Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_ASession_When_Listing_Then_TheJsonHasTheseNamesAndANullDeviceStaysNull()
    {
        using var tool = _factory.CreateClient();
        (await tool.SignInAsync(_ana.Email, CanteenApiFactoryBase.TestPassword)).EnsureSuccessStatusCode();

        var json = JsonElement.Parse(await tool.GetStringAsync(ApiClientExtensions.MySessions));

        json.EnumerateObject().Select(property => property.Name).Should().Equal("sessions");
        var first = json.GetProperty("sessions")[0];
        first.EnumerateObject().Select(property => property.Name).Should().Equal("id", "device", "signedInAtUtc", "lastSeenAtUtc", "current");
        first.GetProperty("device").ValueKind.Should().Be(JsonValueKind.Null);
        first.GetProperty("current").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Given_TheOtherSession_When_EndingIt_Then_Returns204AndThatDeviceIsSignedOut()
    {
        var phone = await PhoneSessionIdAsync();

        var response = await _laptop.DeleteAsync($"{ApiClientExtensions.MySessions}/{phone}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _phone.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _laptop.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await StoredSessionsAsync()).Should().ContainSingle().Which.Device.Should().Be("Edge · Windows");
    }

    [Fact]
    public async Task Given_AnotherAccountsSession_When_EndingIt_Then_Returns404AndItStays()
    {
        var phone = await PhoneSessionIdAsync();
        var dan = await _factory.CreateStudentAsync();

        var response = await dan.DeleteAsync($"{ApiClientExtensions.MySessions}/{phone}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Session.NotFound");
        (await _phone.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await StoredSessionsAsync()).Select(session => session.Id).Should().Contain(phone).And.HaveCount(2);
    }

    [Fact]
    public async Task Given_TwoSessions_When_SigningOutEverywhere_Then_Returns204AndBothAreSignedOut()
    {
        var response = await _laptop.DeleteAsync(ApiClientExtensions.MySessions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _laptop.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _phone.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await StoredSessionsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ACopyOfTheCookie_When_SignedOut_Then_TheCopyIsRefusedToo()
    {
        using var browser = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var signIn = await browser.SignInAsync(_ana.Email, CanteenApiFactoryBase.TestPassword);
        var cookie = signIn.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        var signOut = new HttpRequestMessage(HttpMethod.Post, ApiClientExtensions.SignOut);
        signOut.Headers.Add("Cookie", cookie);
        (await browser.SendAsync(signOut)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var again = new HttpRequestMessage(HttpMethod.Get, ApiClientExtensions.Me);
        again.Headers.Add("Cookie", cookie);

        var response = await browser.SendAsync(again);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await StoredSessionsAsync()).Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_ARequestOnTheEighthDay_When_ARequestComesOnTheTwentyFirst_Then_TheSessionWasSeenAndOutlivesTheFirstFortnight()
    {
        // Day 8: past half of the cookie's 14 days, so the cookie slides (D42), and over an hour since the session was seen.
        _factory.Clock.Advance(TimeSpan.FromDays(8));
        (await _laptop.GetAsync(ApiClientExtensions.Me)).EnsureSuccessStatusCode();
        var seen = _factory.Clock.GetUtcNow().UtcDateTime;
        _factory.Clock.Advance(TimeSpan.FromDays(13));

        var response = await _laptop.GetAsync(ApiClientExtensions.Me);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await StoredSessionsAsync()).Single(session => session.Device == "Edge · Windows").LastSeenAtUtc.Should().BeOnOrAfter(seen);
    }

    [Fact]
    public async Task Given_TwoSessions_When_ChangingThePassword_Then_OnlyThisSessionStays()
    {
        var response = await _laptop.PutAsJsonAsync(
            ApiClientExtensions.MyPassword, new { currentPassword = CanteenApiFactoryBase.TestPassword, newPassword = "a-new-password" });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _laptop.GetAsync(ApiClientExtensions.MySessions)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await StoredSessionsAsync()).Should().ContainSingle().Which.Device.Should().Be("Edge · Windows");
    }

    [Fact]
    public async Task Given_ADeactivatedStudent_When_Reactivated_Then_TheOldSessionsStayEnded()
    {
        var admin = await _factory.CreateClientAsAsync(AccountRole.Administrator);
        await admin.PutAsJsonAsync($"/api/v1/accounts/students/{_ana.Id}", new { isActive = false });

        await admin.PutAsJsonAsync($"/api/v1/accounts/students/{_ana.Id}", new { isActive = true });

        (await _laptop.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await StoredSessionsAsync()).Should().BeEmpty();
    }

    public void Dispose()
    {
        _laptop.Dispose();
        _phone.Dispose();
        _factory.Dispose();
    }

    private async Task<HttpClient> SignInFromAsync(string userAgent)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", userAgent);
        (await client.SignInAsync(_ana.Email, CanteenApiFactoryBase.TestPassword)).EnsureSuccessStatusCode();
        return client;
    }

    private async Task<Guid> PhoneSessionIdAsync() =>
        (await StoredSessionsAsync()).Single(session => session.Device == "Safari · iPhone").Id;

    private Task<List<AccountSession>> StoredSessionsAsync() =>
        _factory.InDatabaseAsync(db => db.AccountSessions.AsNoTracking().Where(session => session.AccountId == _ana.Id).ToListAsync());
}
