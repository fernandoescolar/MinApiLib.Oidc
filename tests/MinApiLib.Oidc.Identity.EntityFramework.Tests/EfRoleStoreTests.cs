// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.EntityFramework.Tests;

public sealed class EfRoleStoreTests(PostgreSqlFixture postgres) : IAsyncDisposable
{
    private IdentityHost _host = default!;

    private async Task StartAsync(DatabaseProvider provider) => _host = await IdentityHost.CreateAsync(provider, postgres);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Roles_are_created_found_renamed_and_deleted(DatabaseProvider provider)
    {
        await StartAsync(provider);
        var role = new OidcIdentityRole { Name = "Admins" };

        Assert.True((await _host.Roles.CreateAsync(role)).Succeeded);
        Assert.Contains((await _host.Roles.CreateAsync(new OidcIdentityRole { Name = "admins" })).Errors, e => e.Code == "DuplicateRoleName");

        Assert.Equal(role.Id, (await _host.Roles.FindByNameAsync("ADMINS"))?.Id);
        Assert.Equal(["Admins"], await _host.Roles.Roles.Select(r => r.Name).ToListAsync(TestContext.Current.CancellationToken));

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
