// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class GetSamlLogoutReturnTests(IdPFixture fixture)
{
    [Fact]
    public async Task Shows_the_error_page_when_the_state_is_not_from_here()
    {
        using var browser = fixture.CreateBrowser();

        await SamlApp.AssertErrorPageAsync(await browser.Get("/saml/logout/return"), "too long");
        await SamlApp.AssertErrorPageAsync(await browser.Get("/saml/logout/return?request=x"), "too long");
    }
}
