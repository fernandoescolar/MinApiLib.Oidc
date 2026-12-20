// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>A SCIM token is in the configuration of another system: whoever gets it must not become an administrator.</summary>
public sealed class ScimEscalationTests(IdPFixture fixture)
{
    private const string UserSchema = "urn:ietf:params:scim:schemas:core:2.0:User";
    private const string GroupSchema = "urn:ietf:params:scim:schemas:core:2.0:Group";

    private static object Patch(params object[] operations) => new { schemas = new[] { "urn:ietf:params:scim:api:messages:2.0:PatchOp" }, Operations = operations };

    private static object Role(string value) => new { value };

    [Fact]
    public async Task It_cannot_create_an_administrator()
    {
        using var admin = await Browser.AdminAsync(fixture);
        using var scim = await SecurityTestData.ScimAsync(fixture, admin);
        var userName = Features.TestData.NewName("eve");

        var response = await scim.PostScim("/scim/v2/Users", new { schemas = new[] { UserSchema }, userName, active = true, password = Features.TestData.Password, roles = new[] { Role("ADMIN") } });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await fixture.Db.Users.AnyAsync(u => u.UserName == userName, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task It_cannot_give_the_role_to_a_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        using var scim = await SecurityTestData.ScimAsync(fixture, admin);
        var id = await Features.TestData.CreateUserAsync(admin, Features.TestData.NewName("eve"));
        var groupId = await SecurityTestData.AdministratorsGroupAsync(admin);

        var byRole = await scim.PatchScim($"/scim/v2/Users/{id}", Patch(new { op = "add", path = "roles", value = new[] { Role("admin") } }));
        var byGroup = await scim.PatchScim($"/scim/v2/Groups/{groupId}", Patch(new { op = "add", path = "members", value = new[] { Role(id) } }));
        var byReplacing = await scim.PutScim($"/scim/v2/Groups/{groupId}", new { schemas = new[] { GroupSchema }, displayName = "x", members = new[] { Role(id) } });

        Assert.Equal(HttpStatusCode.Forbidden, byRole.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, byGroup.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, byReplacing.StatusCode);
        var user = await Features.AccountTestData.FindUserAsync(fixture, id);
        Assert.Empty(user.Roles);
        Assert.Empty(user.Groups);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task It_cannot_take_over_or_remove_an_administrator(bool throughAGroup)
    {
        using var admin = await Browser.AdminAsync(fixture);
        using var scim = await SecurityTestData.ScimAsync(fixture, admin);
        var (browser, id, userName) = await SecurityTestData.AdministratorAsync(fixture, admin);
        using var _ = browser;
        if (throughAGroup)
        {
            var groupId = await SecurityTestData.AdministratorsGroupAsync(admin);
            Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{id}", new { roles = Array.Empty<string>(), groups = new[] { groupId } })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await scim.Delete($"/scim/v2/Groups/{groupId}")).StatusCode);
        }

        HttpResponseMessage[] answers =
        [
            await scim.PatchScim($"/scim/v2/Users/{id}", Patch(new { op = "replace", path = "password", value = "Stolen-123456" })),
            await scim.PatchScim($"/scim/v2/Users/{id}", Patch(new { op = "replace", path = "emails[type eq \"work\"].value", value = "eve@example.com" })),
            await scim.PatchScim($"/scim/v2/Users/{id}", Patch(new { op = "replace", path = "active", value = false })),
            await scim.PutScim($"/scim/v2/Users/{id}", new { schemas = new[] { UserSchema }, userName = "eve" }),
            await scim.Delete($"/scim/v2/Users/{id}")
        ];

        Assert.All(answers, a => Assert.Equal(HttpStatusCode.Forbidden, a.StatusCode));
        var user = await Features.AccountTestData.FindUserAsync(fixture, id);
        Assert.Equal(userName, user.UserName);
        Assert.Equal(userName + "@example.com", user.Email);
        Assert.True(await Features.TestData.CanSignInAsync(fixture, userName, Features.TestData.Password));
        Assert.Equal(HttpStatusCode.OK, (await browser.Get("/api/admin/users")).StatusCode);
    }

    [Fact]
    public async Task The_token_of_an_administrator_can()
    {
        using var admin = await Browser.AdminAsync(fixture);
        using var scim = SecurityTestData.Bearer(fixture, (await SecurityTestData.TokensAsync(fixture, admin, admin)).AccessToken);

        var response = await scim.PostScim("/scim/v2/Users", new { schemas = new[] { UserSchema }, userName = Features.TestData.NewName("boss"), roles = new[] { Role("admin") } });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
