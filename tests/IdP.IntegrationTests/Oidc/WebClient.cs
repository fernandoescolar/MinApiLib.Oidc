// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>An application with a page that needs a user, and an API it calls with the access token of that user.</summary>
public sealed class WebClient : IAsyncDisposable
{
    private WebApplication? _app;
    private (IdPInstallation IdP, OidcClient Client, string Api) _settings;

    public Uri Address => new(_app!.Urls.Single());

    /// <summary>Starts it. The options of the handlers are read with the first request, after <see cref="Configure"/>.</summary>
    public Task StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddAuthorization();
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options => options.ForwardChallenge = OpenIdConnectDefaults.AuthenticationScheme)
            .AddOpenIdConnect(options =>
            {
                options.Authority = _settings.IdP.Address.ToString().TrimEnd('/');
                options.RequireHttpsMetadata = false;
                options.ClientId = _settings.Client.Id;
                options.ClientSecret = _settings.Client.Secret;
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.ResponseMode = OpenIdConnectResponseMode.Query;
                options.Scope.Add(_settings.Api);
                options.SaveTokens = true;
                options.MapInboundClaims = false;
                options.GetClaimsFromUserInfoEndpoint = true;
                options.TokenValidationParameters.NameClaimType = "name";
                // Without TLS the browser would not send back the cookies that need it.
                options.CorrelationCookie.SecurePolicy = options.NonceCookie.SecurePolicy = CookieSecurePolicy.None;
                options.CorrelationCookie.SameSite = options.NonceCookie.SameSite = SameSiteMode.Lax;
            })
            .AddJwtBearer(options =>
            {
                options.Authority = _settings.IdP.Address.ToString().TrimEnd('/');
                options.RequireHttpsMetadata = false;
                options.Audience = _settings.Api;
                options.MapInboundClaims = false;
                options.TokenValidationParameters.ValidTypes = ["at+jwt"];
            });
        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapGet("/", async (HttpContext http) =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Address + "api");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await http.GetTokenAsync("access_token"));
            using var client = new HttpClient();
            using var response = await client.SendAsync(request);
            return $"{http.User.Identity!.Name}, API: {await response.Content.ReadAsStringAsync()}";
        }).RequireAuthorization();
        _app.MapGet("/api", (ClaimsPrincipal user) => user.FindFirstValue("sub")).RequireAuthorization(policy => policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme).RequireAuthenticatedUser());
        return _app.StartAsync();
    }

    public void Configure(IdPInstallation idp, OidcClient client, string api) => _settings = (idp, client, api);

    public ValueTask DisposeAsync() => _app?.DisposeAsync() ?? ValueTask.CompletedTask;
}
