// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Registration;

/// <summary>The server again, on the same database, with other registration settings.</summary>
internal static class RegistrationTestData
{
    public static WebApplicationFactory<Program> WithSettings(IdPFixture fixture, params (string Key, string Value)[] settings)
        => fixture.Factory.WithWebHostBuilder(builder =>
        {
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });

    public static HttpClient Browser(WebApplicationFactory<Program> factory)
        => factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    /// <summary>Posts the register form with the antiforgery token of the register page.</summary>
    public static Task<HttpResponseMessage> RegisterAsync(HttpClient browser, string? userName, string? email, string? password, string? returnUrl = null)
    {
        var form = new Dictionary<string, string> { ["firstName"] = "Carol", ["lastName"] = "Jones" };
        Add(form, "username", userName);
        Add(form, "email", email);
        Add(form, "password", password);
        Add(form, "returnUrl", returnUrl);
        return AccountTestData.PostPageFormAsync(browser, "/register", "/register", form);
    }

    private static void Add(Dictionary<string, string> form, string key, string? value)
    {
        if (value != null)
        {
            form[key] = value;
        }
    }
}
