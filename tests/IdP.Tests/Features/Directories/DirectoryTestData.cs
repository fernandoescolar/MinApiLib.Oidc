// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

/// <summary>
/// Directories on the OpenLDAP server. Each one only sees the users its test names, because the sign-in asks every
/// directory and the tests run at the same time.
/// </summary>
internal sealed class DirectoryTestData(HttpClient admin, OpenLdapFixture ldap) : IAsyncDisposable
{
    private readonly List<string> _aliases = [];

    public static string Password(string uid) => "Secret-" + uid;

    public static string Filter(params string[] uids) => "(|" + string.Concat(uids.Select(u => $"(uid={u})")) + ")";

    public Dictionary<string, object?> Body(string alias, params string[] uids) => new()
    {
        ["alias"] = alias,
        ["displayName"] = "Corporate",
        ["host"] = ldap.Host,
        ["port"] = ldap.Port,
        ["security"] = "none",
        ["bindDn"] = OpenLdapFixture.AdminDn,
        ["bindPassword"] = OpenLdapFixture.AdminPassword,
        ["baseDn"] = OpenLdapFixture.BaseDn,
        ["userFilter"] = Filter(uids),
        ["attributes"] = new Dictionary<string, string> { ["job"] = "title" }
    };

    /// <summary>Creates a directory for those users; answers its alias.</summary>
    public async Task<string> CreateAsync(string[] uids, Action<Dictionary<string, object?>>? change = null)
    {
        var body = Body(Track(TestData.NewName("dir")), uids);
        change?.Invoke(body);
        var response = await admin.PostJson("/api/admin/directories", body);
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Text());
        return (string)body["alias"]!;
    }

    public async Task<JsonElement> UpdateAsync(string alias, object body)
    {
        var response = await admin.PutJson("/api/admin/directories/" + alias, body);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Text());
        return await response.Json();
    }

    public async Task<JsonElement> SyncAsync(string alias)
    {
        var response = await admin.PostJson($"/api/admin/directories/{alias}/actions/sync", new { });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Json();
    }

    public string Track(string alias)
    {
        _aliases.Add(alias);
        return alias;
    }

    /// <summary>Signs in and answers the error of the page, or null when it worked.</summary>
    public static async Task<string?> SignInAsync(HttpClient browser, string userName, string password)
    {
        var response = await Browser.SignInAsync(browser, userName, password);
        if (response.StatusCode == HttpStatusCode.Redirect)
        {
            return null;
        }

        var (_, model) = await Pages.ReadAsync(response);
        return model.GetProperty("error").GetString();
    }

    /// <summary>The same, from a browser where nobody is signed in.</summary>
    public static async Task<string?> SignInAsync(IdPFixture fixture, string userName, string password)
    {
        using var browser = fixture.CreateBrowser();
        return await SignInAsync(browser, userName, password);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var alias in _aliases)
        {
            await admin.Delete("/api/admin/directories/" + alias);
        }
    }
}
