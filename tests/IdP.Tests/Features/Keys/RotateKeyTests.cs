// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Keys;

public sealed class RotateKeyTests(IdPFixture fixture)
{
    [Fact]
    public async Task Another_key_signs_in_a_minute_and_the_old_one_stays_published()
    {
        await using var host = new KeysHost(fixture);
        using var admin = await host.AdminAsync();
        var old = await host.SignerAsync();

        var response = await admin.PostJson("/api/admin/keys/rotate", new { algorithm = "RS256" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var next = Assert.Single(await host.PublishedAsync(), k => k != old);
        Assert.Equal(old, await host.SignerAsync());
        Assert.Equal("next", (await KeysHost.KeyAsync(admin, next)).GetProperty("state").GetString());

        host.Clock.Ahead = TimeSpan.FromMinutes(1);
        Assert.Equal(next, await host.SignerAsync());
        Assert.Equal(2, (await host.PublishedAsync()).Count);
        Assert.Equal("signing", (await KeysHost.KeyAsync(admin, next)).GetProperty("state").GetString());
        Assert.Equal("retired", (await KeysHost.KeyAsync(admin, old)).GetProperty("state").GetString());
        var events = await admin.GetJson("/api/admin/events");
        Assert.Contains(events.GetProperty("items").EnumerateArray(), e => e.GetProperty("name").GetString() == "Signing key rotated");
    }

    [Theory]
    [InlineData("ES256")]
    [InlineData(null)]
    public async Task Returns_400_for_an_algorithm_the_server_does_not_sign_with(string? algorithm)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/keys/rotate", new { algorithm });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("algorithm", out _));
    }
}
