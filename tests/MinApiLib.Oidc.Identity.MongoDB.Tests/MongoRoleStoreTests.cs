// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB.Tests;

public sealed class MongoRoleStoreTests(MongoFixture mongo) : IAsyncDisposable
{
    private readonly IdentityHost<MongoIdentityUser> _host = new(mongo);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Roles_are_created_found_renamed_and_deleted()
    {
        await _host.StartAsync();
        var role = new MongoIdentityRole { Name = "Admins" };

        Assert.True((await _host.Roles.CreateAsync(role)).Succeeded);
        Assert.Contains((await _host.Roles.CreateAsync(new MongoIdentityRole { Name = "admins" })).Errors, e => e.Code == "DuplicateRoleName");

        Assert.Equal(role.Id, (await _host.Roles.FindByNameAsync("ADMINS"))?.Id);
        Assert.Equal(["Admins"], _host.Roles.Roles.Select(r => r.Name).ToList());

        var stored = (await _host.Roles.FindByIdAsync(role.Id))!;
        // RoleManager.SetRoleNameAsync only changes the object: UpdateAsync writes it.
        await _host.Roles.SetRoleNameAsync(stored, "Administrators");
        Assert.True((await _host.Roles.UpdateAsync(stored)).Succeeded);
        await _host.Roles.SetRoleNameAsync(role, "Stale");
        Assert.Contains((await _host.Roles.UpdateAsync(role)).Errors, e => e.Code == "ConcurrencyFailure");
        Assert.Equal("Administrators", (await _host.Roles.FindByIdAsync(role.Id))?.Name);

        await _host.Roles.DeleteAsync(stored);
        Assert.False(await _host.Roles.RoleExistsAsync("Administrators"));
    }
}
