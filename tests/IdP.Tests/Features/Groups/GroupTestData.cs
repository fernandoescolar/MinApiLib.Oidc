// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Groups;

/// <summary>What the group tests create through the API before they act.</summary>
internal static class GroupTestData
{
    public static string NewName() => "group-" + Guid.NewGuid().ToString("N")[..8];

    public static async Task<string> CreateGroupAsync(HttpClient admin, string name)
    {
        var response = await admin.PostJson("/api/admin/groups", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Json()).GetProperty("id").GetString()!;
    }

    public static async Task<string> CreateUserAsync(HttpClient admin, string userName)
    {
        var response = await admin.PostJson("/api/admin/users", new { userName });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Json()).GetProperty("id").GetString()!;
    }
}
