// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>
/// Who can call what, over every endpoint the application maps. A new endpoint must ask for an administrator or a
/// user, or be added to <see cref="Anonymous"/> on purpose: nothing is public by accident.
/// </summary>
public sealed partial class PermissionMatrixTests(IdPFixture fixture)
{
    /// <summary>The endpoints that answer somebody without a session. Each one checks what it needs by itself.</summary>
    private static readonly string[] Anonymous =
    [
        // The pages and forms of the sign-in, and the consoles, which send an anonymous browser to the login page.
        "GetLoginPage", "PostLoginForm", "GetMfaPage", "PostMfaForm", "PostPasskeyRequestOptions", "PostPasskeyLoginForm",
        "GetExternalChallenge", "GetExternalCallback", "GetLogoutPage", "PostLogoutForm",
        "GetRegisterPage", "PostRegisterForm", "GetVerifyEmailPage",
        "GetForgotPasswordPage", "PostForgotPasswordForm", "GetResetPasswordPage", "PostResetPasswordForm",
        "GetSetupPage", "PostSetupForm", "GetConsentPage", "PostConsentForm", "GetDevicePage", "PostDeviceCodeForm", "PostDeviceConsentForm",
        "GetHomePage", "GetErrorPage", "GetAccountConsole", "GetAdminConsole",

        // SAML: the messages of the applications, which say who sends them, and the way of the browser between them.
        "GetSamlMetadata", "GetSamlSignIn", "PostSamlSignIn", "GetSamlSignInCallback", "GetSamlStart",
        "GetSamlLogout", "PostSamlLogout", "GetSamlLogoutSession", "GetSamlLogoutNext", "GetSamlLogoutReturn"
    ];

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();

    private sealed record Mapped(string Method, string Route, string? Name, RouteEndpoint Endpoint)
    {
        public string Path => RouteParameter().Replace(Route, "x");

        public bool IsAdministration => Route.StartsWith("/api/admin", StringComparison.Ordinal);

        public bool IsAccount => Route.StartsWith("/api/account", StringComparison.Ordinal);

        public override string ToString() => $"{Method} {Route} ({Name})";
    }

    private List<Mapped> Endpoints()
        => fixture.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(method => new Mapped(method, "/" + e.RoutePattern.RawText!.TrimStart('/'), e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName, e)))
            .ToList();

    private async Task AssertEveryAnswerAsync(HttpClient client, IEnumerable<Mapped> endpoints, HttpStatusCode expected)
    {
        var wrong = new List<string>();
        foreach (var endpoint in endpoints)
        {
            var response = await SecurityTestData.SendAsync(client, endpoint.Method, endpoint.Path);
            if (response.StatusCode != expected)
            {
                wrong.Add($"{endpoint} answered {(int)response.StatusCode}");
            }
        }

        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Every_endpoint_outside_the_apis_is_public_on_purpose()
    {
        var unexpected = Endpoints()
            .Where(e => !e.IsAdministration && !e.IsAccount)
            .Where(e => !e.Route.StartsWith("/connect/", StringComparison.Ordinal) && !e.Route.StartsWith("/.well-known/", StringComparison.Ordinal)
                && !e.Route.StartsWith("/scim/v2", StringComparison.Ordinal) && e.Route != "/health")
            .Where(e => !Anonymous.Contains(e.Name, StringComparer.Ordinal))
            .ToList();

        Assert.True(unexpected.Count == 0, "Not protected, and not in the list of public endpoints: " + string.Join(", ", unexpected));
    }

    [Fact]
    public async Task Every_scim_endpoint_needs_a_token()
    {
        using var anonymous = fixture.CreateBrowser();
        var scim = Endpoints().Where(e => e.Route.StartsWith("/scim/v2", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(scim);
        await AssertEveryAnswerAsync(anonymous, scim, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_session_of_a_user_does_not_open_scim()
    {
        using var admin = await Browser.AdminAsync(fixture);

        await AssertEveryAnswerAsync(admin, Endpoints().Where(e => e.Route.StartsWith("/scim/v2", StringComparison.Ordinal)), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_administration_refuses_the_access_token_of_a_user_without_the_role()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, _, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = browser;
        var tokens = await SecurityTestData.TokensAsync(fixture, admin, browser);
        using var client = SecurityTestData.Bearer(fixture, tokens.AccessToken);

        Assert.Equal(HttpStatusCode.OK, (await client.Get("/api/account/me")).StatusCode);
        await AssertEveryAnswerAsync(client, Endpoints().Where(e => e.IsAdministration), HttpStatusCode.Forbidden);
        await AssertEveryAnswerAsync(client, Endpoints().Where(e => e.Route.StartsWith("/scim/v2", StringComparison.Ordinal)), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_apis_refuse_the_token_of_an_administrator_without_their_scope()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var tokens = await SecurityTestData.TokensAsync(fixture, admin, admin, "openid profile roles");
        using var client = SecurityTestData.Bearer(fixture, tokens.AccessToken);

        await AssertEveryAnswerAsync(client, Endpoints().Where(e => e.IsAdministration || e.IsAccount), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_apis_refuse_the_token_of_a_client_without_a_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = Features.TestData.NewName("machine");
        var created = await admin.PostJson("/api/admin/clients", new
        {
            clientId,
            allowedGrantTypes = new[] { "client_credentials" },
            allowedScopes = new[] { SecurityTestData.AdminScope },
            claims = new[] { new { type = "role", value = "admin" } },
            clientClaimsPrefix = string.Empty,
            alwaysSendClientClaims = true
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var anonymous = fixture.Factory.CreateClient();
        var response = await anonymous.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = clientId,
            ["client_secret"] = (await created.Json()).GetProperty("clientSecret").GetString()!,
            ["scope"] = SecurityTestData.AdminScope
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = (await response.Json()).GetProperty("access_token").GetString()!;
        Assert.Equal("admin", SecurityTestData.Claims(token).GetProperty("role").GetString());
        using var client = SecurityTestData.Bearer(fixture, token);

        await AssertEveryAnswerAsync(client, Endpoints().Where(e => e.IsAdministration || e.IsAccount), HttpStatusCode.Unauthorized);
        await AssertEveryAnswerAsync(client, Endpoints().Where(e => e.Route.StartsWith("/scim/v2", StringComparison.Ordinal)), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Every_change_needs_the_antiforgery_token_of_the_session()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (victim, _, _) = await SecurityTestData.AdministratorAsync(fixture, admin);
        using var _ = victim;
        victim.DefaultRequestHeaders.Clear();
        var changes = Endpoints().Where(e => (e.IsAdministration || e.IsAccount) && e.Method != "GET").ToList();

        Assert.True(changes.Count > 40, $"Only {changes.Count} endpoints change something.");
        await AssertEveryAnswerAsync(victim, changes, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public void No_get_of_the_apis_changes_anything_without_antiforgery()
    {
        // A GET needs no antiforgery token, so a name that says it changes something is a mistake.
        string[] verbs = ["Create", "Update", "Delete", "Remove", "Revoke", "Set", "Reset", "Send", "Rotate", "Enable", "Disable", "Unlink", "Register", "Post", "SignOut", "Sync", "Test", "Add"];
        var wrong = Endpoints().Where(e => e.Method is "GET" or "HEAD" && verbs.Any(v => e.Name?.StartsWith(v, StringComparison.Ordinal) == true)).ToList();

        Assert.True(wrong.Count == 0, string.Join(", ", wrong));
    }
}
