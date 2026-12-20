// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

public sealed class GetDirectoryTests(IdPFixture fixture, OpenLdapFixture ldap)
{
    [Fact]
    public async Task Returns_the_directory()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["nobody"]);

        var directory = await admin.GetJson("/api/admin/directories/" + alias);

        Assert.Equal(("none", "entryUUID", "title"), (directory.GetProperty("security").GetString(), directory.GetProperty("idAttribute").GetString(), directory.GetProperty("attributes").GetProperty("job").GetString()));
        Assert.True(directory.GetProperty("hasBindPassword").GetBoolean());
        Assert.Equal(0, directory.GetProperty("users").GetInt32());
        Assert.Equal(JsonValueKind.Null, directory.GetProperty("lastSync").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Get("/api/admin/directories/missing")).StatusCode);
    }
}
