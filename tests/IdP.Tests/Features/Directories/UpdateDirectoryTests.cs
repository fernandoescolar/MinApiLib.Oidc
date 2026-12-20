// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

public sealed class UpdateDirectoryTests(IdPFixture fixture, OpenLdapFixture ldap)
{
    [Fact]
    public async Task Changes_what_the_body_carries_and_clears_with_an_empty_text()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["nobody"]);

        var updated = await data.UpdateAsync(alias, new { displayName = "Renamed", phoneNumberAttribute = "", syncIntervalMinutes = 30 });

        Assert.Equal(("Renamed", 30), (updated.GetProperty("displayName").GetString(), updated.GetProperty("syncIntervalMinutes").GetInt32()));
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("phoneNumberAttribute").ValueKind);
        Assert.Equal("mail", updated.GetProperty("emailAttribute").GetString());
        Assert.True(updated.GetProperty("hasBindPassword").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutJson("/api/admin/directories/missing", new { })).StatusCode);
    }

    [Fact]
    public async Task The_stored_password_does_not_go_to_another_server()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["nobody"]);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutJson("/api/admin/directories/" + alias, new { host = "attacker.example" })).StatusCode);
        await data.UpdateAsync(alias, new { host = "other.example", bindPassword = "typed again", enabled = false });
    }
}
