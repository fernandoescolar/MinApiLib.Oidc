// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features;

/// <summary>What the account and sign-in tests set up: a second factor, a passkey, a user without a password.</summary>
internal static class AccountTestData
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Turns the authenticator app on through the account API; answers its key and the recovery codes.</summary>
    public static async Task<(string SharedKey, List<string> RecoveryCodes)> EnableTotpAsync(HttpClient browser)
    {
        var setup = await browser.PostRawJson("/api/account/totp/setup", "{}");
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var sharedKey = (await setup.Json()).GetProperty("sharedKey").GetString()!;

        var enabled = await browser.PostJson("/api/account/totp/enable", new { code = Totp.Code(sharedKey) });
        Assert.Equal(HttpStatusCode.OK, enabled.StatusCode);
        var codes = (await enabled.Json()).GetProperty("recoveryCodes").EnumerateArray().Select(c => c.GetString()!).ToList();
        return (sharedKey, codes);
    }

    /// <summary>Registers the passkey of the authenticator through the account API, as the account console would.</summary>
    public static async Task<HttpResponseMessage> RegisterPasskeyAsync(HttpClient browser, FakeAuthenticator authenticator, string? name = null)
    {
        var options = await browser.PostRawJson("/api/account/passkeys/options", "{}");
        Assert.Equal(HttpStatusCode.OK, options.StatusCode);
        return await browser.PostJson("/api/account/passkeys", new { credential = authenticator.Create(await options.Text()), name });
    }

    /// <summary>Takes the password away in the database, keeping the security stamp, so the sessions of the user go on.</summary>
    public static Task RemovePasswordAsync(IdPFixture fixture, string userId)
    {
        var db = fixture.Factory.Services.GetRequiredService<IdPMongoContext>();
        return db.Users.UpdateOneAsync(u => u.Id == userId, Builders<IdPUser>.Update.Set(u => u.PasswordHash, (string?)null), cancellationToken: Ct);
    }

    public static Task<IdPUser> FindUserAsync(IdPFixture fixture, string userId)
        => fixture.Factory.Services.GetRequiredService<IdPMongoContext>().Users.Find(u => u.Id == userId).FirstAsync(Ct);

    /// <summary>A token of Identity for the user: a password reset, an e-mail confirmation...</summary>
    public static async Task<string> TokenAsync(IdPFixture fixture, string userId, Func<UserManager<IdPUser>, IdPUser, Task<string>> generate)
    {
        string? token = null;
        await TestData.ChangeUserAsync(fixture, userId, async (users, user) => token = await generate(users, user));
        return token!;
    }

    /// <summary>A user signed in with a password and an authenticator app: the second factor is still to give.</summary>
    public static async Task<(HttpClient Browser, string Id, string UserName, string SharedKey, List<string> RecoveryCodes)> PendingMfaAsync(IdPFixture fixture, HttpClient admin)
    {
        var (setupBrowser, id, userName) = await TestData.SignedInUserAsync(fixture, admin);
        (string sharedKey, List<string> codes) totp;
        using (setupBrowser)
        {
            totp = await EnableTotpAsync(setupBrowser);
        }

        var browser = fixture.CreateBrowser();
        var login = await Browser.SignInAsync(browser, userName, TestData.Password);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/login/mfa", login.Headers.Location?.ToString());
        return (browser, id, userName, totp.sharedKey, totp.codes);
    }

    /// <summary>A form with repeated fields, as a list of check boxes sends it.</summary>
    public static Task<HttpResponseMessage> PostFormPairs(this HttpClient client, string path, IEnumerable<KeyValuePair<string, string>> form)
        => client.PostAsync(new Uri(path, UriKind.Relative), new FormUrlEncodedContent(form), Ct);

    /// <summary>Reads a page and posts its form with the antiforgery token it carries.</summary>
    public static async Task<HttpResponseMessage> PostPageFormAsync(HttpClient browser, string pagePath, string postPath, Dictionary<string, string> form)
    {
        var page = await browser.Get(pagePath);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var (_, model) = await Pages.ReadAsync(page);
        var (fieldName, _, token) = Pages.Antiforgery(model);
        form[fieldName] = token;
        return await browser.PostForm(postPath, form);
    }

    /// <summary>The antiforgery field and token of a page that has a form.</summary>
    public static async Task<KeyValuePair<string, string>> AntiforgeryFieldAsync(HttpClient browser, string pagePath)
    {
        var page = await browser.Get(pagePath);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var (_, model) = await Pages.ReadAsync(page);
        var (fieldName, _, token) = Pages.Antiforgery(model);
        return new(fieldName, token);
    }
}
