// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB.Tests;

public sealed class MongoIdentityDocumentTests(MongoFixture mongo)
{
    [Fact]
    public async Task A_derived_user_keeps_its_own_fields_without_a_type_discriminator()
    {
        await using var host = new IdentityHost<TestUser>(mongo);
        var user = new TestUser { UserName = "alice", Department = "Sales" };

        await host.Users.CreateAsync(user);

        var raw = await host.RawAsync(user.Id);
        Assert.Equal("Sales", raw["Department"].AsString);
        Assert.False(raw.Contains("_t"));
        Assert.Equal("Sales", (await host.Users.FindByNameAsync("ALICE"))?.Department);
    }

    [Fact]
    public async Task A_document_written_before_the_package_is_read_with_its_secrets()
    {
        // The shape of the users of apps/IdP before it used this package, with fields the base type does not know.
        const string purpose = "IdP.Users.AuthenticatorKey";
        await using var host = new IdentityHost<MongoIdentityUser>(mongo, options => options.AuthenticatorKeyProtectionPurpose = purpose);
        var protector = host.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector(purpose);
        var recoveryCode = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes("ABCDE12345")));
        var document = new BsonDocument
        {
            ["_id"] = "u1",
            ["UserName"] = "alice",
            ["NormalizedUserName"] = "ALICE",
            ["Email"] = BsonNull.Value,
            ["NormalizedEmail"] = BsonNull.Value,
            ["EmailConfirmed"] = false,
            ["PhoneNumber"] = BsonNull.Value,
            ["PhoneNumberConfirmed"] = false,
            ["FirstName"] = "Alice",
            ["Attributes"] = new BsonDocument("locale", "es"),
            ["PasswordHash"] = BsonNull.Value,
            ["SecurityStamp"] = "stamp",
            ["ConcurrencyStamp"] = "concurrency",
            ["Enabled"] = true,
            ["LockoutEnabled"] = true,
            ["LockoutEnd"] = BsonNull.Value,
            ["AccessFailedCount"] = 0,
            ["TwoFactorEnabled"] = true,
            ["AuthenticatorKey"] = protector.Protect("SECRETKEY"),
            ["RecoveryCodes"] = new BsonArray { recoveryCode },
            ["Passkeys"] = new BsonArray(),
            ["Logins"] = new BsonArray { new BsonDocument { ["LoginProvider"] = "google", ["ProviderKey"] = "g-1", ["ProviderDisplayName"] = "Google", ["LinkedAt"] = DateTime.UtcNow } },
            ["Roles"] = new BsonArray { "Admins" },
            ["Groups"] = new BsonArray { "g1" },
            ["Claims"] = new BsonArray { new BsonDocument { ["Type"] = "department", ["Value"] = "sales" } },
            ["CreatedAt"] = DateTime.UtcNow,
            ["UpdatedAt"] = DateTime.UtcNow,
            ["LastSignInAt"] = BsonNull.Value,
        };
        await host.Collections.Users.Database.GetCollection<BsonDocument>("users").InsertOneAsync(document, cancellationToken: TestContext.Current.CancellationToken);

        var user = (await host.Users.FindByNameAsync("ALICE"))!;

        Assert.Equal("SECRETKEY", await host.Users.GetAuthenticatorKeyAsync(user));
        Assert.True((await host.Users.RedeemTwoFactorRecoveryCodeAsync(user, "abcde-12345")).Succeeded);
        Assert.Equal(["Admins"], await host.Users.GetRolesAsync(user));
        Assert.Equal("google", Assert.Single(await host.Users.GetLoginsAsync(user)).LoginProvider);
        Assert.Equal("department", Assert.Single(await host.Users.GetClaimsAsync(user)).Type);
    }

    [Fact]
    public async Task The_hosted_service_creates_the_indexes()
    {
        await using var host = new IdentityHost<MongoIdentityUser>(mongo);

        await host.StartAsync();

        var users = await (await host.Collections.Users.Indexes.ListAsync(TestContext.Current.CancellationToken)).ToListAsync(TestContext.Current.CancellationToken);
        var roles = await (await host.Collections.Roles.Indexes.ListAsync(TestContext.Current.CancellationToken)).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(6, users.Count);
        Assert.Contains(roles, i => i["key"].AsBsonDocument.Contains("NormalizedName") && i["unique"].AsBoolean);
    }
}
