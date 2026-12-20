// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.Tests;

/// <summary>
/// An OpenID Connect server with users of ASP.NET Core Identity in memory, and a few endpoints that sign a user in
/// and show the session.
/// </summary>
public sealed class IdentityTestHost : IAsyncDisposable
{
    public const string Password = "Passw0rd!";

    private readonly IHost _host;
    private readonly Dictionary<string, string> _cookies = new(StringComparer.Ordinal);

    private IdentityTestHost(IHost host)
    {
        _host = host;
        Client = host.GetTestClient();
        Client.BaseAddress = new Uri("https://server/");
    }

    public HttpClient Client { get; }

    public IServiceProvider Services => _host.Services;

    public static Task<IdentityTestHost> StartAsync(Action<IOidcServerBuilder>? identity = null, bool nameOnlyStore = false)
        => StartCoreAsync(identity ?? (oidc => oidc.AddAspNetIdentity<TestUser>()), nameOnlyStore, TestContext.Current.CancellationToken);

    private static async Task<IdentityTestHost> StartCoreAsync(Action<IOidcServerBuilder> identity, bool nameOnlyStore, CancellationToken cancellationToken)
    {
        var host = await new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddSingleton<TestUserDirectory>();
                    var users = services.AddIdentityCore<TestUser>(options => options.Lockout.MaxFailedAccessAttempts = 2);
                    if (nameOnlyStore)
                    {
                        users.AddUserStore<NameOnlyUserStore>();
                    }
                    else
                    {
                        users.AddUserStore<TestUserStore>();
                    }

                    var oidc = services.AddOidcServer()
                        .AddDeveloperSigningCredential(persistKey: false)
                        .AddInMemoryApiScopes([new ApiScope("api")])
                        .AddInMemoryIdentityResources([])
                        .AddInMemoryApiResources([])
                        .AddInMemoryClients(
                        [
                            new Client
                            {
                                ClientId = "legacy",
                                ClientSecrets = { new Secret("secret".Sha256()) },
                                AllowedGrantTypes = GrantTypes.ResourceOwnerPassword,
                                AllowResourceOwnerPasswordFlow = true,
                                AllowedScopes = { "api" }
                            }
                        ]);
                    identity(oidc);
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseOidcServer();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapOidcServer();
                        endpoints.MapPost("/test/login/{userName}", async (string userName, HttpContext http, UserManager<TestUser> users, IdentitySessionUserFactory<TestUser> sessions) =>
                        {
                            var user = await users.FindByNameAsync(userName);
                            await http.SignInAsync(await sessions.CreateAsync(user!, ["pwd", "otp"], "mfa"));
                            return Results.Ok();
                        });
                        endpoints.MapGet("/test/me", (HttpContext http) => http.User.Identity?.IsAuthenticated == true
                            ? Results.Ok(http.User.Claims.Select(c => new[] { c.Type, c.Value }))
                            : Results.Unauthorized());
                        // A request of the signed-in user that changes a credential, as a password change does.
                        endpoints.MapPost("/test/change-credential", async (bool? skipRefresh, HttpContext http, UserManager<TestUser> users) =>
                        {
                            var user = await users.FindByIdAsync(http.User.FindFirst("sub")!.Value);
                            await users.UpdateSecurityStampAsync(user!);
                            if (skipRefresh == true)
                            {
                                http.SkipIdentitySessionRefresh();
                            }

                            await http.RefreshIdentitySessionAsync<TestUser>();
                            return Results.Ok();
                        });
                    });
                }))
            .StartAsync(cancellationToken);

        return new IdentityTestHost(host);
    }

    /// <summary>
    /// Creates a user with the test password.
    /// </summary>
    public async Task<TestUser> CreateUserAsync(string userName, Action<TestUser>? configure = null)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var user = new TestUser { UserName = userName, Email = $"{userName}@example.com", EmailConfirmed = true };
        configure?.Invoke(user);
        var result = users.SupportsUserPassword ? await users.CreateAsync(user, Password) : await users.CreateAsync(user);
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(e => e.Description)));
        return user;
    }

    /// <summary>
    /// Runs <paramref name="action"/> with the services of a new scope.
    /// </summary>
    public async Task<T> WithScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    /// <summary>
    /// Sends a request with the cookies the server set so far, and keeps the ones it sets or deletes.
    /// </summary>
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path)
    {
        using var request = new HttpRequestMessage(method, path);
        if (_cookies.Count > 0)
        {
            request.Headers.Add("Cookie", string.Join("; ", _cookies.Select(c => $"{c.Key}={c.Value}")));
        }

        var response = await Client.SendAsync(request, TestContext.Current.CancellationToken);
        if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            foreach (var cookie in cookies)
            {
                var pair = cookie.Split(';', 2)[0].Split('=', 2);
                if (pair[1].Length == 0 || cookie.Contains("expires=Thu, 01 Jan 1970", StringComparison.OrdinalIgnoreCase))
                {
                    _cookies.Remove(pair[0]);
                }
                else
                {
                    _cookies[pair[0]] = pair[1];
                }
            }
        }

        return response;
    }

    /// <summary>
    /// The claims of the current session, or <see langword="null"/> when the server answers 401.
    /// </summary>
    public async Task<Dictionary<string, string>?> MeAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, "/test/me");
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return null;
        }

        var claims = JsonSerializer.Deserialize<string[][]>(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        return claims.GroupBy(c => c[0]).ToDictionary(g => g.Key, g => string.Join(' ', g.Select(c => c[1])));
    }

    /// <summary>
    /// Requests a token with the resource owner password grant.
    /// </summary>
    public async Task<(HttpStatusCode Status, JsonElement Body)> PasswordGrantAsync(string userName, string password)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "legacy",
            ["client_secret"] = "secret",
            ["scope"] = "api",
            ["username"] = userName,
            ["password"] = password
        });
        using var response = await Client.PostAsync("/connect/token", form, TestContext.Current.CancellationToken);
        return (response.StatusCode, JsonElement.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _host.StopAsync(TestContext.Current.CancellationToken);
        _host.Dispose();
    }
}
