// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>What somebody finds that reads the answers, the events, the logs or the database: nothing it can sign in with.</summary>
public sealed class SecretLeakTests(IdPFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task No_answer_or_event_carries_a_secret()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, userName) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = browser;
        var (sharedKey, recoveryCodes) = await Features.AccountTestData.EnableTotpAsync(browser);
        var tokens = await SecurityTestData.TokensAsync(fixture, admin, browser);
        var scim = (await (await admin.PostJson("/api/admin/scim/tokens", new { name = Features.TestData.NewName("leak") })).Json()).GetProperty("value").GetString()!;
        await using var providers = new Features.IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        const string ProviderSecret = "Provider-secret-123456";
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/identity-providers/{alias}", new { clientSecret = ProviderSecret })).StatusCode);
        var user = await Features.AccountTestData.FindUserAsync(fixture, id);

        string[] secrets =
        [
            Features.TestData.Password, IdPFixture.AdminPassword, user.PasswordHash!, user.SecurityStamp!, user.AuthenticatorKey!, sharedKey.Replace(" ", string.Empty, StringComparison.Ordinal),
            .. recoveryCodes, .. user.RecoveryCodes, tokens.ClientSecret, tokens.AccessToken, tokens.RefreshToken!, scim, ProviderSecret
        ];
        string[] answers =
        [
            "/api/admin/users", $"/api/admin/users/{id}", $"/api/admin/users/{id}/events", "/api/admin/events?pageSize=200", $"/api/admin/grants?subjectId={id}",
            $"/api/admin/clients/{tokens.ClientId}", "/api/admin/clients?pageSize=200", "/api/admin/identity-providers", $"/api/admin/identity-providers/{alias}", "/api/admin/scim", "/api/admin/keys"
        ];
        foreach (var path in answers)
        {
            var response = await admin.Get(path);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path} answered {(int)response.StatusCode}.");
            AssertWithout(path, await response.Text(), secrets);
        }

        foreach (var path in new[] { "/api/account/me", "/api/account/events", "/api/account/applications", "/api/account/external" })
        {
            AssertWithout(path, await (await browser.Get(path)).Text(), secrets);
        }

        Assert.NotEqual(userName, user.PasswordHash);
    }

    [Fact]
    public async Task The_database_has_no_credential_in_clear()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = browser;
        var (sharedKey, recoveryCodes) = await Features.AccountTestData.EnableTotpAsync(browser);
        var tokens = await SecurityTestData.TokensAsync(fixture, admin, browser);
        var scim = (await (await admin.PostJson("/api/admin/scim/tokens", new { name = Features.TestData.NewName("leak") })).Json()).GetProperty("value").GetString()!;
        var user = await Features.AccountTestData.FindUserAsync(fixture, id);
        var client = (await fixture.Db.Clients.FindAsync(tokens.ClientId, Ct))!;
        var grants = (await fixture.Db.Grants.SearchAsync(new GrantSearch(id, null), 0, 200, Ct)).Items;

        var stored = string.Join('\n',
            JsonSerializer.Serialize(user), JsonSerializer.Serialize(client.ClientSecrets), JsonSerializer.Serialize(grants),
            JsonSerializer.Serialize(await fixture.Db.ScimTokens.ListAsync(all => all, Ct)));

        AssertWithout("The database", stored, [Features.TestData.Password, sharedKey.Replace(" ", string.Empty, StringComparison.Ordinal), .. recoveryCodes, tokens.ClientSecret, tokens.RefreshToken!, scim]);
    }

    [Fact]
    public async Task The_log_has_no_password_token_or_link()
    {
        var log = new ConcurrentQueue<string>();
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("IdP:Storage:Provider", "InMemory")
            .UseSetting("Logging:LogLevel:Default", "Debug")
            .ConfigureServices(services => services.AddSingleton<ILoggerProvider>(new QueueLoggerProvider(log))));
        using var browser = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await Features.AccountTestData.PostPageFormAsync(browser, "/forgot-password", "/forgot-password", new() { ["email"] = "admin@example.com" });
        await Browser.SignInAsync(browser, IdPFixture.AdminUserName, "Wrong-123456");
        await Browser.SignInAsync(browser, IdPFixture.AdminUserName, IdPFixture.AdminPassword);

        // The link for the password is sent after the answer.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        while (!log.Any(line => line.Contains("SMTP", StringComparison.Ordinal)))
        {
            await Task.Delay(20, timeout.Token);
        }

        AssertWithout("The log", string.Join('\n', log), [IdPFixture.AdminPassword, "Wrong-123456", "/reset-password?"]);
    }

    private static void AssertWithout(string where, string text, IEnumerable<string> secrets)
    {
        var number = 0;
        foreach (var secret in secrets)
        {
            number++;
            Assert.True(!text.Contains(secret, StringComparison.OrdinalIgnoreCase), $"{where} has the secret number {number} of the list.");
        }
    }
}
