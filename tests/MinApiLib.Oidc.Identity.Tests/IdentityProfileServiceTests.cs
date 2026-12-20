// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.Tests;

public sealed class IdentityProfileServiceTests
{
    [Fact]
    public async Task The_claims_are_the_ones_the_store_supports()
    {
        await using var host = await IdentityTestHost.StartAsync();
        var alice = await host.CreateUserAsync("alice", u =>
        {
            u.Roles.Add("admins");
            u.Claims.Add(new Claim("department", "sales"));
        });

        var claims = await host.WithScopeAsync(sp => sp.GetRequiredService<IdentityProfileService<TestUser>>().GetClaimsAsync(alice));

        Assert.Equal(
            [("sub", alice.Id), ("preferred_username", "alice"), ("name", "alice"), ("email", "alice@example.com"), ("email_verified", "true"), ("role", "admins"), ("department", "sales")],
            claims.Select(c => (c.Type, c.Value)));
    }

    [Fact]
    public async Task A_store_without_emails_roles_or_claims_gives_the_basic_claims()
    {
        await using var host = await IdentityTestHost.StartAsync(nameOnlyStore: true);
        var bob = await host.CreateUserAsync("bob");

        var claims = await host.WithScopeAsync(sp => sp.GetRequiredService<IdentityProfileService<TestUser>>().GetClaimsAsync(bob));
        var active = await host.WithScopeAsync(sp => sp.GetRequiredService<IdentityProfileService<TestUser>>().IsUserActiveAsync(bob));

        Assert.Equal([("sub", bob.Id), ("preferred_username", "bob"), ("name", "bob")], claims.Select(c => (c.Type, c.Value)));
        Assert.True(active);
    }

    [Fact]
    public async Task A_locked_out_user_is_not_active()
    {
        await using var host = await IdentityTestHost.StartAsync();
        var alice = await host.CreateUserAsync("alice", u => u.LockoutEnd = DateTimeOffset.UtcNow.AddHours(1));
        var client = new Client { ClientId = "web" };

        var context = await host.WithScopeAsync(async sp =>
        {
            var context = new IsActiveContext(new OidcServerUser(alice.Id).CreatePrincipal(), client, "test");
            await sp.GetRequiredService<IProfileService>().IsActiveAsync(context);
            return context;
        });

        Assert.False(context.IsActive);
    }

    [Fact]
    public async Task An_application_profile_service_is_the_one_tokens_and_sessions_use()
    {
        await using var host = await IdentityTestHost.StartAsync(oidc => oidc.AddAspNetIdentity<TestUser, DepartmentProfileService>());
        var alice = await host.CreateUserAsync("alice", u => u.Department = "sales");

        var (profile, identityProfile, claims) = await host.WithScopeAsync(async sp =>
        {
            var profile = sp.GetRequiredService<IProfileService>();
            var identityProfile = sp.GetRequiredService<IdentityProfileService<TestUser>>();
            return (profile, identityProfile, await identityProfile.GetClaimsAsync(alice));
        });

        Assert.IsType<DepartmentProfileService>(profile);
        Assert.Same(profile, identityProfile);
        Assert.Contains(claims, c => c.Type == "department" && c.Value == "sales");
        Assert.Contains(claims, c => c.Type == "name" && c.Value == "ALICE");
    }
}
