// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Setup;

/// <summary>A server without an administrator, on an empty database in memory.</summary>
public sealed class SetupHost : IAsyncDisposable
{
    public const string Password = "Setup-123456";

    private readonly WebApplicationFactory<Program> _factory;

    public SetupHost(IdPFixture fixture, params (string Key, string Value)[] settings)
        => _factory = fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("IdP:Storage:Provider", "InMemory").UseSetting("IdP:Admin:Password", string.Empty);
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }

            builder.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(Log).AddSingleton<TimeProvider>(Clock));
        });

    public SetupLog Log { get; } = new();

    public TestClock Clock { get; } = new();

    public IIdPDatabase Db => _factory.Services.GetRequiredService<IIdPDatabase>();

    /// <summary>A browser: it asks for HTML, as a navigation does.</summary>
    public HttpClient CreateBrowser()
    {
        var browser = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        browser.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,*/*;q=0.8");
        return browser;
    }

    public static Task<HttpResponseMessage> PostAsync(HttpClient browser, string? code, string password = Password, string? confirm = null, string userName = "root")
        => AccountTestData.PostPageFormAsync(browser, "/setup", "/setup", new Dictionary<string, string>
        {
            ["code"] = code ?? string.Empty,
            ["username"] = userName,
            ["email"] = "root@example.com",
            ["password"] = password,
            ["confirmPassword"] = confirm ?? password
        });

    public static async Task<string?> ErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("setup", appId);
        return model.GetProperty("error").GetString();
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}
