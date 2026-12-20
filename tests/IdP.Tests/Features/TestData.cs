// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features;

/// <summary>What the slice tests create before they act: through the API, or in the database when no API can.</summary>
internal static class TestData
{
    public const string Password = "Test-123456";

    public static string NewName(string prefix) => prefix + "-" + Guid.NewGuid().ToString("N")[..8];

    /// <summary>Creates a user with a password and an e-mail; answers its id.</summary>
    public static async Task<string> CreateUserAsync(HttpClient admin, string userName, string? password = Password, bool withEmail = true)
    {
        var response = await admin.PostJson("/api/admin/users", new { userName, email = withEmail ? userName + "@example.com" : null, password });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Json()).GetProperty("id").GetString()!;
    }

    /// <summary>A new user, signed in, with the antiforgery header the account API needs.</summary>
    public static async Task<(HttpClient Browser, string Id, string UserName)> SignedInUserAsync(IdPFixture fixture, HttpClient admin)
    {
        var userName = NewName("user");
        var id = await CreateUserAsync(admin, userName);
        var browser = fixture.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(browser, userName, Password)).StatusCode);
        await Browser.AddAntiforgeryHeaderAsync(browser, "/account");
        return (browser, id, userName);
    }

    public static async Task<bool> CanSignInAsync(IdPFixture fixture, string userName, string password)
    {
        using var browser = fixture.CreateBrowser();
        return (await Browser.SignInAsync(browser, userName, password)).StatusCode == HttpStatusCode.Redirect;
    }

    public static Task<HttpResponseMessage> PostRawJson(this HttpClient client, string path, string json)
        => client.PostAsync(new Uri(path, UriKind.Relative), new StringContent(json, System.Text.Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> PutRawJson(this HttpClient client, string path, string json)
        => client.PutAsync(new Uri(path, UriKind.Relative), new StringContent(json, System.Text.Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

    /// <summary>Gives the user a passkey, as a WebAuthn ceremony would have; answers its id as the APIs show it.</summary>
    public static async Task<string> AddPasskeyAsync(IdPFixture fixture, string userId, string name = "Test passkey")
    {
        var passkey = new MongoUserPasskey { CredentialId = Guid.NewGuid().ToByteArray(), PublicKey = [1, 2, 3], Name = name, CreatedAt = DateTimeOffset.UtcNow };
        var db = fixture.Factory.Services.GetRequiredService<IdPMongoContext>();
        await db.Users.UpdateOneAsync(u => u.Id == userId, Builders<IdPUser>.Update.Push(u => u.Passkeys, passkey), cancellationToken: TestContext.Current.CancellationToken);
        return System.Buffers.Text.Base64Url.EncodeToString(passkey.CredentialId);
    }

    /// <summary>Changes the user through Identity, as something outside the admin API would (sign-in failures, the user's own settings).</summary>
    public static async Task ChangeUserAsync(IdPFixture fixture, string userId, Func<UserManager<IdPUser>, IdPUser, Task> change)
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdPUser>>();
        var user = await users.FindByIdAsync(userId);
        Assert.NotNull(user);
        await change(users, user);
    }

    /// <summary>Links an account of an external provider to the user, as a sign-in through it would have.</summary>
    public static Task AddLoginAsync(IdPFixture fixture, string userId, string provider)
    {
        var login = new MongoUserLogin { LoginProvider = provider, ProviderKey = Guid.NewGuid().ToString("N"), ProviderDisplayName = provider };
        var db = fixture.Factory.Services.GetRequiredService<IdPMongoContext>();
        return db.Users.UpdateOneAsync(u => u.Id == userId, Builders<IdPUser>.Update.Push(u => u.Logins, login), cancellationToken: TestContext.Current.CancellationToken);
    }
}
