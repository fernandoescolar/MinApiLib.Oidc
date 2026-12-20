// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB.Tests;

public sealed class MongoUserStoreTests(MongoFixture mongo) : IAsyncDisposable
{
    private readonly IdentityHost<MongoIdentityUser> _host = new(mongo);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Users_are_found_by_id_name_and_email_and_names_and_emails_are_unique()
    {
        await _host.StartAsync();
        var alice = new MongoIdentityUser { UserName = "alice", Email = "alice@example.com" };

        Assert.True((await _host.Users.CreateAsync(alice, "Passw0rd!")).Succeeded);

        Assert.Equal(alice.Id, (await _host.Users.FindByIdAsync(alice.Id))?.Id);
        Assert.Equal(alice.Id, (await _host.Users.FindByNameAsync("ALICE"))?.Id);
        Assert.Equal(alice.Id, (await _host.Users.FindByEmailAsync("Alice@Example.com"))?.Id);
        Assert.Equal(["alice"], _host.Users.Users.Where(u => u.NormalizedUserName == "ALICE").Select(u => u.UserName).ToList());

        var sameName = await _host.Users.CreateAsync(new MongoIdentityUser { UserName = "Alice" });
        var sameEmail = await _host.Users.CreateAsync(new MongoIdentityUser { UserName = "alice2", Email = "ALICE@example.com" });
        Assert.Contains(sameName.Errors, e => e.Code == "DuplicateUserName");
        Assert.Contains(sameEmail.Errors, e => e.Code == "DuplicateUserName");

        // Users without an e-mail address do not collide on it.
        Assert.True((await _host.Users.CreateAsync(new MongoIdentityUser { UserName = "bob" })).Succeeded);
        Assert.True((await _host.Users.CreateAsync(new MongoIdentityUser { UserName = "carol" })).Succeeded);
    }

    [Fact]
    public async Task Updating_a_stale_copy_fails_with_a_concurrency_failure()
    {
        var user = new MongoIdentityUser { UserName = "alice" };
        await _host.Users.CreateAsync(user);
        var first = await _host.Collections.Users.Find(u => u.Id == user.Id).SingleAsync(TestContext.Current.CancellationToken);
        var second = await _host.Collections.Users.Find(u => u.Id == user.Id).SingleAsync(TestContext.Current.CancellationToken);

        Assert.True((await _host.Users.SetPhoneNumberAsync(first, "+34 600 000 000")).Succeeded);
        var stale = await _host.Users.SetPhoneNumberAsync(second, "+34 611 111 111");

        Assert.Contains(stale.Errors, e => e.Code == "ConcurrencyFailure");
        Assert.Equal("+34 600 000 000", (await _host.Users.FindByIdAsync(user.Id))?.PhoneNumber);
    }

    [Fact]
    public async Task Passwords_are_checked_and_failed_attempts_lock_the_user_out()
    {
        var user = new MongoIdentityUser { UserName = "alice" };
        await _host.Users.CreateAsync(user, "Passw0rd!");

        Assert.True(await _host.Users.CheckPasswordAsync(user, "Passw0rd!"));
        Assert.False(await _host.Users.CheckPasswordAsync(user, "wrong"));

        await _host.Users.AccessFailedAsync(user);
        await _host.Users.AccessFailedAsync(user);

        var stored = await _host.Users.FindByIdAsync(user.Id);
        Assert.True(await _host.Users.IsLockedOutAsync(stored!));
        Assert.Equal(0, stored!.AccessFailedCount);
    }

    [Fact]
    public async Task The_authenticator_key_is_protected_and_recovery_codes_are_hashed_and_used_once()
    {
        var user = new MongoIdentityUser { UserName = "alice" };
        await _host.Users.CreateAsync(user);

        await _host.Users.ResetAuthenticatorKeyAsync(user);
        var key = await _host.Users.GetAuthenticatorKeyAsync(user);
        var codes = (await _host.Users.GenerateNewTwoFactorRecoveryCodesAsync(user, 3))!.ToList();

        var raw = await _host.RawAsync(user.Id);
        Assert.NotNull(key);
        Assert.NotEqual(key, raw["AuthenticatorKey"].AsString);
        Assert.DoesNotContain(raw["RecoveryCodes"].AsBsonArray, c => codes.Contains(c.AsString));

        var stored = (await _host.Users.FindByIdAsync(user.Id))!;
        Assert.Equal(key, await _host.Users.GetAuthenticatorKeyAsync(stored));
        Assert.True((await _host.Users.RedeemTwoFactorRecoveryCodeAsync(stored, codes[0])).Succeeded);
        Assert.False((await _host.Users.RedeemTwoFactorRecoveryCodeAsync(stored, codes[0])).Succeeded);
        Assert.Equal(2, await _host.Users.CountRecoveryCodesAsync(stored));
    }

    [Fact]
    public async Task Passkeys_are_added_updated_found_by_credential_and_removed()
    {
        var user = new MongoIdentityUser { UserName = "alice" };
        await _host.Users.CreateAsync(user);
        byte[] credential = [1, 2, 3, 4];

        await _host.Users.AddOrUpdatePasskeyAsync(user, Passkey(credential, signCount: 1));
        var named = (await _host.Users.GetPasskeyAsync(user, credential))!;
        named.Name = "Laptop";
        await _host.Users.AddOrUpdatePasskeyAsync(user, named);
        // A later sign-in updates the counter; the name is kept even though the new info has none.
        await _host.Users.AddOrUpdatePasskeyAsync(user, Passkey(credential, signCount: 7));

        var found = await _host.Users.FindByPasskeyIdAsync(credential);
        Assert.Equal(user.Id, found?.Id);
        var passkey = Assert.Single(await _host.Users.GetPasskeysAsync(found!));
        Assert.Equal("Laptop", passkey.Name);
        Assert.Equal(7u, passkey.SignCount);

        await _host.Users.RemovePasskeyAsync(found!, credential);
        Assert.Null(await _host.Users.FindByPasskeyIdAsync(credential));
    }

    [Fact]
    public async Task External_logins_are_linked_found_and_removed()
    {
        var user = new MongoIdentityUser { UserName = "alice" };
        await _host.Users.CreateAsync(user);

        await _host.Users.AddLoginAsync(user, new UserLoginInfo("google", "g-123", "Google"));

        var found = await _host.Users.FindByLoginAsync("google", "g-123");
        Assert.Equal(user.Id, found?.Id);
        Assert.Equal("Google", Assert.Single(await _host.Users.GetLoginsAsync(found!)).ProviderDisplayName);

        await _host.Users.RemoveLoginAsync(found!, "google", "g-123");
        Assert.Null(await _host.Users.FindByLoginAsync("google", "g-123"));
    }

    [Fact]
    public async Task Users_keep_role_names_and_are_found_by_role()
    {
        await _host.Roles.CreateAsync(new MongoIdentityRole { Name = "Admins" });
        var user = new MongoIdentityUser { UserName = "alice" };
        await _host.Users.CreateAsync(user);

        Assert.True((await _host.Users.AddToRoleAsync(user, "admins")).Succeeded);

        Assert.Equal(["Admins"], (await _host.RawAsync(user.Id))["Roles"].AsBsonArray.Select(r => r.AsString));
        Assert.True(await _host.Users.IsInRoleAsync(user, "ADMINS"));
        Assert.Equal([user.Id], (await _host.Users.GetUsersInRoleAsync("Admins")).Select(u => u.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _host.Users.AddToRoleAsync(user, "missing"));

        await _host.Users.RemoveFromRoleAsync(user, "Admins");
        Assert.Empty(await _host.Users.GetRolesAsync(user));
    }

    [Fact]
    public async Task Claims_are_added_replaced_removed_and_searched()
    {
        var user = new MongoIdentityUser { UserName = "alice" };
        await _host.Users.CreateAsync(user);

        await _host.Users.AddClaimsAsync(user, [new Claim("department", "sales"), new Claim("level", "2")]);
        await _host.Users.ReplaceClaimAsync(user, new Claim("level", "2"), new Claim("level", "3"));

        Assert.Equal([user.Id], (await _host.Users.GetUsersForClaimAsync(new Claim("level", "3"))).Select(u => u.Id));
        Assert.Empty(await _host.Users.GetUsersForClaimAsync(new Claim("level", "2")));

        await _host.Users.RemoveClaimAsync(user, new Claim("department", "sales"));
        var claim = Assert.Single(await _host.Users.GetClaimsAsync((await _host.Users.FindByIdAsync(user.Id))!));
        Assert.Equal(("level", "3"), (claim.Type, claim.Value));
    }

    private static UserPasskeyInfo Passkey(byte[] credential, uint signCount)
        => new(credential, [9, 9], DateTimeOffset.UtcNow, signCount, ["internal"], isUserVerified: true, isBackupEligible: false, isBackedUp: false, [], []);
}
