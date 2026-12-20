// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

public sealed class DeleteDirectoryTests(IdPFixture fixture, OpenLdapFixture ldap)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Its_users_stay_and_an_administrator_can_give_them_a_password()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["user14"]);
        Assert.Null(await DirectoryTestData.SignInAsync(fixture, "user14", DirectoryTestData.Password("user14")));
        var user = (await fixture.Db.Users.FindAsync(u => u.Directory == alias, Ct))!;

        Assert.Equal(HttpStatusCode.NoContent, (await admin.Delete("/api/admin/directories/" + alias)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Delete("/api/admin/directories/" + alias)).StatusCode);

        Assert.Contains("cannot be checked", await DirectoryTestData.SignInAsync(fixture, "user14", DirectoryTestData.Password("user14")), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostJson("/api/admin/directories", data.Body(alias, "user14"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutJson($"/api/admin/users/{user.Id}/password", new { password = TestData.Password })).StatusCode);
        Assert.Null(await DirectoryTestData.SignInAsync(fixture, "user14", TestData.Password));
        Assert.Null((await AccountTestData.FindUserAsync(fixture, user.Id)).Directory);
    }
}
