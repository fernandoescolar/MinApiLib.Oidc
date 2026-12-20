// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Registration;

public sealed class GetRegisterPageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_form()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/register?returnUrl=%2Faccount");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("register", appId);
        Assert.Equal("/account", model.GetProperty("returnUrl").GetString());
        Assert.False(model.GetProperty("requireEmailVerification").GetBoolean());
        Assert.Equal(JsonValueKind.Null, model.GetProperty("values").ValueKind);
    }

    [Fact]
    public async Task Returns_404_when_registration_is_disabled()
    {
        await using var factory = RegistrationTestData.WithSettings(fixture, ("IdP:Registration:Enabled", "false"));
        using var browser = RegistrationTestData.Browser(factory);

        var response = await browser.Get("/register");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
