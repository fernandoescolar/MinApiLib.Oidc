// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

public sealed class GetDirectoriesTests(IdPFixture fixture, OpenLdapFixture ldap)
{
    [Fact]
    public async Task Lists_the_directories_in_order_without_their_passwords()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var second = await data.CreateAsync(["nobody"], b => b["order"] = 902);
        var first = await data.CreateAsync(["nobody"], b => b["order"] = 901);

        var response = await admin.Get("/api/admin/directories");

        var aliases = (await response.Json()).EnumerateArray().Select(d => d.GetProperty("alias").GetString()!).ToList();
        Assert.True(aliases.IndexOf(first) < aliases.IndexOf(second) && aliases.Contains(first));
        Assert.DoesNotContain("bindPassword\"", await response.Text(), StringComparison.Ordinal);
    }
}
