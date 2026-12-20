// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.Tests;

public sealed class IdentitySessionTests
{
    [Fact]
    public async Task The_session_carries_the_security_stamp_and_how_the_user_signed_in()
    {
        await using var host = await IdentityTestHost.StartAsync(oidc => oidc.AddAspNetIdentity<TestUser, DepartmentProfileService>());
        var alice = await host.CreateUserAsync("alice");

        await host.SendAsync(HttpMethod.Post, "/test/login/alice");
        var session = await host.MeAsync();

        Assert.NotNull(session);
        Assert.Equal(alice.Id, session["sub"]);
        Assert.Equal("ALICE", session["name"]);
        Assert.Equal("alice", session["preferred_username"]);
        Assert.Equal("alice@example.com", session["email"]);
        Assert.Equal(alice.SecurityStamp, session[OidcIdentityConstants.SecurityStampClaimType]);
        Assert.Equal("mfa", session["acr"]);
        Assert.Equal("pwd otp", session["amr"]);
        Assert.Equal("local", session["idp"]);
    }

    [Fact]
    public async Task A_new_security_stamp_ends_the_session()
    {
        await using var host = await IdentityTestHost.StartAsync();
        var alice = await host.CreateUserAsync("alice");
        await host.SendAsync(HttpMethod.Post, "/test/login/alice");
        Assert.NotNull(await host.MeAsync());

        await host.WithScopeAsync(sp => sp.GetRequiredService<UserManager<TestUser>>().UpdateSecurityStampAsync(alice));

        Assert.Null(await host.MeAsync());
    }

    [Fact]
    public async Task A_user_that_is_no_longer_active_loses_the_session()
    {
        await using var host = await IdentityTestHost.StartAsync(oidc => oidc.AddAspNetIdentity<TestUser, DepartmentProfileService>());
        var alice = await host.CreateUserAsync("alice");
        await host.SendAsync(HttpMethod.Post, "/test/login/alice");

        alice.Department = "gone";

        Assert.Null(await host.MeAsync());
    }

    [Fact]
    public async Task The_request_that_changes_a_credential_keeps_its_user_signed_in()
    {
        await using var host = await IdentityTestHost.StartAsync();
        var alice = await host.CreateUserAsync("alice");
        await host.SendAsync(HttpMethod.Post, "/test/login/alice");

        var change = await host.SendAsync(HttpMethod.Post, "/test/change-credential");

        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        var session = await host.MeAsync();
        Assert.NotNull(session);
        Assert.Equal(alice.SecurityStamp, session[OidcIdentityConstants.SecurityStampClaimType]);
    }

    [Fact]
    public async Task A_request_that_ends_the_session_on_purpose_is_not_refreshed()
    {
        await using var host = await IdentityTestHost.StartAsync();
        await host.CreateUserAsync("alice");
        await host.SendAsync(HttpMethod.Post, "/test/login/alice");

        await host.SendAsync(HttpMethod.Post, "/test/change-credential?skipRefresh=true");

        Assert.Null(await host.MeAsync());
    }

    [Fact]
    public async Task The_check_can_be_spaced_out()
    {
        await using var host = await IdentityTestHost.StartAsync(oidc => oidc.AddAspNetIdentity<TestUser>(options => options.SecurityStampValidationInterval = TimeSpan.FromHours(1)));
        var alice = await host.CreateUserAsync("alice");
        await host.SendAsync(HttpMethod.Post, "/test/login/alice");
        Assert.NotNull(await host.MeAsync());

        await host.WithScopeAsync(sp => sp.GetRequiredService<UserManager<TestUser>>().UpdateSecurityStampAsync(alice));

        Assert.NotNull(await host.MeAsync());
    }

    [Fact]
    public async Task Turning_the_check_off_leaves_the_cookie_alone()
    {
        await using var host = await IdentityTestHost.StartAsync(oidc => oidc.AddAspNetIdentity<TestUser>(options => options.ValidateSessionCookie = false));
        var alice = await host.CreateUserAsync("alice");
        await host.SendAsync(HttpMethod.Post, "/test/login/alice");

        await host.WithScopeAsync(sp => sp.GetRequiredService<UserManager<TestUser>>().UpdateSecurityStampAsync(alice));

        Assert.NotNull(await host.MeAsync());
    }
}
