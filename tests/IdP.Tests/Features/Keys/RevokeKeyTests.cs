// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Keys;

public sealed class RevokeKeyTests(IdPFixture fixture)
{
    [Fact]
    public async Task The_key_is_not_published_and_another_one_signs()
    {
        await using var host = new KeysHost(fixture);
        using var admin = await host.AdminAsync();
        var stolen = await host.SignerAsync();

        var response = await admin.DeleteAsync(new Uri("/api/admin/keys/" + stolen, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var signer = await host.SignerAsync();
        Assert.NotEqual(stolen, signer);
        Assert.Equal([signer], await host.PublishedAsync());
        var events = await admin.GetJson("/api/admin/events");
        Assert.Contains(events.GetProperty("items").EnumerateArray(), e => e.GetProperty("name").GetString() == "Signing key revoked");
    }

    [Fact]
    public async Task The_tokens_it_signed_are_refused()
    {
        await using var host = new KeysHost(fixture);
        using var admin = await host.AdminAsync();
        using var user = await host.UserAsync();
        Assert.Equal(HttpStatusCode.OK, (await user.Get("/connect/userinfo")).StatusCode);

        await admin.DeleteAsync(new Uri("/api/admin/keys/" + await host.SignerAsync(), UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.Get("/connect/userinfo")).StatusCode);
    }

    [Fact]
    public async Task Returns_404_for_an_unknown_key()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.DeleteAsync(new Uri("/api/admin/keys/unknown", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
