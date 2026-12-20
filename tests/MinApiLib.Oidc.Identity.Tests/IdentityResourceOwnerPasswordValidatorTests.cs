// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.Tests;

public sealed class IdentityResourceOwnerPasswordValidatorTests
{
    [Fact]
    public async Task The_right_password_gets_a_token_for_the_user()
    {
        await using var host = await IdentityTestHost.StartAsync();
        var alice = await host.CreateUserAsync("alice", u => u.AccessFailedCount = 1);

        var (status, body) = await host.PasswordGrantAsync("alice", IdentityTestHost.Password);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.False(string.IsNullOrEmpty(body.GetProperty("access_token").GetString()));
        Assert.Equal(0, alice.AccessFailedCount);
    }

    [Fact]
    public async Task Wrong_passwords_count_towards_the_lockout_and_a_locked_out_user_gets_nothing()
    {
        await using var host = await IdentityTestHost.StartAsync();
        var alice = await host.CreateUserAsync("alice");

        var (first, body) = await host.PasswordGrantAsync("alice", "wrong");
        Assert.Equal(HttpStatusCode.BadRequest, first);
        Assert.Equal("invalid_grant", body.GetProperty("error").GetString());
        Assert.Equal(1, alice.AccessFailedCount);

        await host.PasswordGrantAsync("alice", "wrong");
        Assert.NotNull(alice.LockoutEnd);

        var (locked, _) = await host.PasswordGrantAsync("alice", IdentityTestHost.Password);
        Assert.Equal(HttpStatusCode.BadRequest, locked);
    }

    [Theory]
    [InlineData("nobody")]
    [InlineData("two-factor")]
    [InlineData("gone")]
    public async Task Unknown_two_factor_and_inactive_users_get_invalid_grant(string userName)
    {
        await using var host = await IdentityTestHost.StartAsync(oidc => oidc.AddAspNetIdentity<TestUser, DepartmentProfileService>());
        await host.CreateUserAsync("two-factor", u => u.TwoFactorEnabled = true);
        await host.CreateUserAsync("gone", u => u.Department = "gone");

        var (status, body) = await host.PasswordGrantAsync(userName, IdentityTestHost.Password);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("invalid_grant", body.GetProperty("error").GetString());
    }
}
