// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests;

/// <summary>The SCIM 2.0 API at /scim/v2, as a provisioning system (Entra ID, Okta) drives it.</summary>
public sealed class ScimTests(IdPFixture fixture)
{
    private const string ScimMediaType = "application/scim+json";

    [Fact]
    public async Task Needs_a_token_and_answers_scim_errors()
    {
        using var anonymous = fixture.Factory.CreateClient();
        var response = await anonymous.Get("/scim/v2/Users");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ScimMediaType, response.Content.Headers.ContentType?.MediaType);
        var error = await response.Json();
        Assert.Equal("urn:ietf:params:scim:api:messages:2.0:Error", error.GetProperty("schemas")[0].GetString());
        Assert.Equal("401", error.GetProperty("status").GetString());

        anonymous.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "scim_not-a-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.Get("/scim/v2/Users")).StatusCode);
    }

    [Fact]
    public async Task Tokens_are_created_once_revoked_and_expire()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var created = await admin.PostJson("/api/admin/scim/tokens", new { name = "test " + Guid.NewGuid().ToString("N")[..6] });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var result = await created.Json();
        var value = result.GetProperty("value").GetString()!;
        var id = result.GetProperty("token").GetProperty("id").GetString()!;
        Assert.StartsWith("scim_", value, StringComparison.Ordinal);

        var settings = await admin.GetJson("/api/admin/scim");
        Assert.Equal("http://localhost/scim/v2", settings.GetProperty("baseUrl").GetString());
        Assert.Contains(settings.GetProperty("tokens").EnumerateArray(), t => t.GetProperty("id").GetString() == id);
        Assert.DoesNotContain("value", settings.GetProperty("tokens")[0].EnumerateObject().Select(p => p.Name));

        using var scim = Scim(value);
        Assert.Equal(HttpStatusCode.OK, (await scim.Get("/scim/v2/ServiceProviderConfig")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.Delete($"/api/admin/scim/tokens/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await scim.Get("/scim/v2/ServiceProviderConfig")).StatusCode);

        var expired = await (await admin.PostJson("/api/admin/scim/tokens", new { name = "expired", expiresAt = DateTime.UtcNow.AddMilliseconds(500) })).Json();
        await Task.Delay(700, TestContext.Current.CancellationToken);
        using var late = Scim(expired.GetProperty("value").GetString()!);
        Assert.Equal(HttpStatusCode.Unauthorized, (await late.Get("/scim/v2/ServiceProviderConfig")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostJson("/api/admin/scim/tokens", new { name = "past", expiresAt = DateTime.UtcNow.AddDays(-1) })).StatusCode);
    }

    [Fact]
    public async Task Discovery_describes_users_groups_and_the_enterprise_extension()
    {
        using var scim = await ScimClientAsync();

        var config = await scim.GetJson("/scim/v2/ServiceProviderConfig");
        Assert.True(config.GetProperty("patch").GetProperty("supported").GetBoolean());
        Assert.False(config.GetProperty("bulk").GetProperty("supported").GetBoolean());
        Assert.Equal(200, config.GetProperty("filter").GetProperty("maxResults").GetInt32());
        Assert.Equal("oauthbearertoken", config.GetProperty("authenticationSchemes")[0].GetProperty("type").GetString());

        var types = await scim.GetJson("/scim/v2/ResourceTypes");
        Assert.Equal(2, types.GetProperty("totalResults").GetInt32());
        var user = await scim.GetJson("/scim/v2/ResourceTypes/User");
        Assert.Equal("/Users", user.GetProperty("endpoint").GetString());
        Assert.Equal("urn:ietf:params:scim:schemas:extension:enterprise:2.0:User", user.GetProperty("schemaExtensions")[0].GetProperty("schema").GetString());

        var schemas = await scim.GetJson("/scim/v2/Schemas");
        Assert.Equal(3, schemas.GetProperty("totalResults").GetInt32());
        var group = await scim.GetJson("/scim/v2/Schemas/urn:ietf:params:scim:schemas:core:2.0:Group");
        Assert.Contains(group.GetProperty("attributes").EnumerateArray(), a => a.GetProperty("name").GetString() == "members");
        Assert.Equal(HttpStatusCode.NotFound, (await scim.Get("/scim/v2/Schemas/nope")).StatusCode);
    }

    [Fact]
    public async Task Users_are_created_found_patched_replaced_and_deleted()
    {
        using var scim = await ScimClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var userName = $"alice-{suffix}@example.com";

        var created = await scim.PostScim("/scim/v2/Users", new
        {
            schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:User", "urn:ietf:params:scim:schemas:extension:enterprise:2.0:User" },
            externalId = "ext-" + suffix,
            userName,
            name = new { givenName = "Alice", familyName = "Liddell" },
            emails = new[] { new { value = $"Alice-{suffix}@Example.com", type = "work", primary = true } },
            phoneNumbers = new[] { new { value = "+34 600 000 000", type = "work" } },
            title = "Engineer",
            active = true,
            password = "Alice-123456"
        }, ("urn:ietf:params:scim:schemas:extension:enterprise:2.0:User", new { department = "R&D", manager = new { value = "boss-id" } }));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(ScimMediaType, created.Content.Headers.ContentType?.MediaType);
        var user = await created.Json();
        var id = user.GetProperty("id").GetString()!;
        Assert.Equal($"http://localhost/scim/v2/Users/{id}", created.Headers.Location?.ToString());
        Assert.Equal(userName, user.GetProperty("userName").GetString());
        Assert.Equal("ext-" + suffix, user.GetProperty("externalId").GetString());
        Assert.Equal("Alice Liddell", user.GetProperty("displayName").GetString());
        Assert.Equal("Alice", user.GetProperty("name").GetProperty("givenName").GetString());
        Assert.Equal($"Alice-{suffix}@Example.com", user.GetProperty("emails")[0].GetProperty("value").GetString());
        Assert.Equal("R&D", user.GetProperty("urn:ietf:params:scim:schemas:extension:enterprise:2.0:User").GetProperty("department").GetString());
        Assert.Equal("User", user.GetProperty("meta").GetProperty("resourceType").GetString());
        Assert.False(user.TryGetProperty("password", out _));

        // The provisioned attributes are claims of the user, and the password works.
        using var admin = await Browser.AdminAsync(fixture);
        var detail = await admin.GetJson($"/api/admin/users/{id}");
        Assert.Equal("Engineer", detail.GetProperty("attributes").GetProperty("title").GetString());
        Assert.Equal("R&D", detail.GetProperty("attributes").GetProperty("department").GetString());
        Assert.True(detail.GetProperty("emailConfirmed").GetBoolean());
        using var alice = fixture.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(alice, userName, "Alice-123456")).StatusCode);

        // A duplicate is a conflict.
        var duplicate = await scim.PostScim("/scim/v2/Users", new { schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:User" }, userName });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("uniqueness", (await duplicate.Json()).GetProperty("scimType").GetString());

        // Filters, as Entra ID and Okta send them.
        var byUserName = await scim.GetJson($"/scim/v2/Users?filter={Uri.EscapeDataString($"userName eq \"{userName.ToUpperInvariant()}\"")}");
        Assert.Equal(1, byUserName.GetProperty("totalResults").GetInt32());
        Assert.Equal(id, byUserName.GetProperty("Resources")[0].GetProperty("id").GetString());
        var byExternalId = await scim.GetJson($"/scim/v2/Users?filter={Uri.EscapeDataString($"externalId eq \"ext-{suffix}\"")}&attributes=userName");
        Assert.Equal(1, byExternalId.GetProperty("totalResults").GetInt32());
        Assert.False(byExternalId.GetProperty("Resources")[0].TryGetProperty("emails", out _));
        var byEmail = await scim.GetJson($"/scim/v2/Users?filter={Uri.EscapeDataString($"emails[type eq \"work\" and value co \"alice-{suffix}\"] and active eq true")}");
        Assert.Equal(1, byEmail.GetProperty("totalResults").GetInt32());
        var byDepartment = await scim.GetJson($"/scim/v2/Users?filter={Uri.EscapeDataString($"urn:ietf:params:scim:schemas:extension:enterprise:2.0:User:department eq \"r&d\" and name.givenName sw \"Al\" and externalId eq \"ext-{suffix}\"")}");
        Assert.Equal(1, byDepartment.GetProperty("totalResults").GetInt32());
        var none = await scim.GetJson($"/scim/v2/Users?filter={Uri.EscapeDataString("userName eq \"nobody-" + suffix + "\"")}");
        Assert.Equal(0, none.GetProperty("totalResults").GetInt32());
        Assert.Equal(0, none.GetProperty("Resources").GetArrayLength());
        var invalid = await scim.Get($"/scim/v2/Users?filter={Uri.EscapeDataString("userName xx \"a\"")}");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("invalidFilter", (await invalid.Json()).GetProperty("scimType").GetString());

        var searched = await (await scim.PostScim("/scim/v2/Users/.search", new { schemas = new[] { "urn:ietf:params:scim:api:messages:2.0:SearchRequest" }, filter = $"externalId eq \"ext-{suffix}\"", startIndex = 1, count = 10 })).Json();
        Assert.Equal(1, searched.GetProperty("totalResults").GetInt32());

        var paged = await scim.GetJson("/scim/v2/Users?startIndex=1&count=1&sortBy=userName");
        Assert.Equal(1, paged.GetProperty("itemsPerPage").GetInt32());
        Assert.True(paged.GetProperty("totalResults").GetInt32() >= 2);

        // PATCH as Entra ID sends it: capitalized operations, "False" as a string, a value without a path, and a valued path.
        var patched = await scim.PatchScim($"/scim/v2/Users/{id}", new
        {
            schemas = new[] { "urn:ietf:params:scim:api:messages:2.0:PatchOp" },
            Operations = new object[]
            {
                new { op = "Replace", path = "active", value = "False" },
                new { op = "Replace", value = new Dictionary<string, object> { ["name.familyName"] = "Kingsleigh", ["urn:ietf:params:scim:schemas:extension:enterprise:2.0:User:department"] = "Wonderland" } },
                new { op = "Add", path = "emails[type eq \"work\"].value", value = $"alice.k-{suffix}@example.com" },
                new { op = "Remove", path = "title" }
            }
        });
        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        var afterPatch = await patched.Json();
        Assert.False(afterPatch.GetProperty("active").GetBoolean());
        Assert.Equal("Kingsleigh", afterPatch.GetProperty("name").GetProperty("familyName").GetString());
        Assert.Equal("Alice", afterPatch.GetProperty("name").GetProperty("givenName").GetString());
        Assert.Equal("Wonderland", afterPatch.GetProperty("urn:ietf:params:scim:schemas:extension:enterprise:2.0:User").GetProperty("department").GetString());
        Assert.Equal($"alice.k-{suffix}@example.com", afterPatch.GetProperty("emails")[0].GetProperty("value").GetString());
        Assert.False(afterPatch.TryGetProperty("title", out _));

        // Deactivated: the session ended.
        Assert.Equal(HttpStatusCode.Unauthorized, (await alice.Get("/api/account/me")).StatusCode);

        // PUT replaces the whole resource.
        var replaced = await scim.PutScim($"/scim/v2/Users/{id}", new
        {
            schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:User" },
            id,
            userName = $"alice2-{suffix}@example.com",
            name = new { givenName = "Alicia" },
            active = true
        });
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        var afterPut = await replaced.Json();
        Assert.Equal($"alice2-{suffix}@example.com", afterPut.GetProperty("userName").GetString());
        Assert.Equal("Alicia", afterPut.GetProperty("name").GetProperty("givenName").GetString());
        Assert.False(afterPut.GetProperty("name").TryGetProperty("familyName", out _));
        Assert.False(afterPut.TryGetProperty("emails", out _));
        Assert.False(afterPut.TryGetProperty("externalId", out _));
        Assert.True(afterPut.GetProperty("active").GetBoolean());

        var badPatch = await scim.PatchScim($"/scim/v2/Users/{id}", new { schemas = new[] { "urn:ietf:params:scim:api:messages:2.0:PatchOp" }, Operations = new[] { new { op = "remove" } } });
        Assert.Equal(HttpStatusCode.BadRequest, badPatch.StatusCode);
        Assert.Equal("noTarget", (await badPatch.Json()).GetProperty("scimType").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await scim.Delete($"/scim/v2/Users/{id}")).StatusCode);
        var gone = await scim.Get($"/scim/v2/Users/{id}");
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        Assert.Equal("404", (await gone.Json()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Groups_carry_their_members_through_patch_and_put()
    {
        using var scim = await ScimClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var bob = await (await scim.PostScim("/scim/v2/Users", new { schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:User" }, userName = $"bob-{suffix}", name = new { givenName = "Bob" } })).Json();
        var carol = await (await scim.PostScim("/scim/v2/Users", new { schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:User" }, userName = $"carol-{suffix}" })).Json();
        var bobId = bob.GetProperty("id").GetString()!;
        var carolId = carol.GetProperty("id").GetString()!;

        var created = await scim.PostScim("/scim/v2/Groups", new
        {
            schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:Group" },
            externalId = "grp-" + suffix,
            displayName = "Staff " + suffix,
            members = new[] { new { value = bobId } }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var group = await created.Json();
        var groupId = group.GetProperty("id").GetString()!;
        Assert.Equal("Staff " + suffix, group.GetProperty("displayName").GetString());
        Assert.Equal(bobId, group.GetProperty("members")[0].GetProperty("value").GetString());
        Assert.Equal("Bob", group.GetProperty("members")[0].GetProperty("display").GetString());

        // The user sees the group; the duplicate name is a conflict.
        var bobNow = await scim.GetJson($"/scim/v2/Users/{bobId}");
        Assert.Equal(groupId, bobNow.GetProperty("groups")[0].GetProperty("value").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await scim.PostScim("/scim/v2/Groups", new { schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:Group" }, displayName = "Staff " + suffix })).StatusCode);

        // Entra ID lists groups without members and filters by displayName.
        var listed = await scim.GetJson($"/scim/v2/Groups?filter={Uri.EscapeDataString($"displayName eq \"staff {suffix}\"")}&excludedAttributes=members");
        Assert.Equal(1, listed.GetProperty("totalResults").GetInt32());
        Assert.False(listed.GetProperty("Resources")[0].TryGetProperty("members", out _));
        var byMember = await scim.GetJson($"/scim/v2/Groups?filter={Uri.EscapeDataString($"members eq \"{bobId}\"")}");
        Assert.Equal(1, byMember.GetProperty("totalResults").GetInt32());

        // PATCH members, as Entra ID does: add Carol, remove Bob, rename.
        var patched = await scim.PatchScim($"/scim/v2/Groups/{groupId}", new
        {
            schemas = new[] { "urn:ietf:params:scim:api:messages:2.0:PatchOp" },
            Operations = new object[]
            {
                new { op = "Add", path = "members", value = new[] { new { value = carolId } } },
                new { op = "Remove", path = $"members[value eq \"{bobId}\"]" },
                new { op = "Replace", path = "displayName", value = "Crew " + suffix }
            }
        });
        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        var afterPatch = await patched.Json();
        Assert.Equal("Crew " + suffix, afterPatch.GetProperty("displayName").GetString());
        Assert.Equal([carolId], afterPatch.GetProperty("members").EnumerateArray().Select(m => m.GetProperty("value").GetString()));
        Assert.Equal(0, (await scim.GetJson($"/scim/v2/Users/{bobId}")).GetProperty("groups").GetArrayLength());

        // Unknown members are rejected; removing an absent member is fine.
        var unknown = await scim.PatchScim($"/scim/v2/Groups/{groupId}", new { schemas = new[] { "urn:ietf:params:scim:api:messages:2.0:PatchOp" }, Operations = new[] { new { op = "add", path = "members", value = new[] { new { value = "nope" } } } } });
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal("invalidValue", (await unknown.Json()).GetProperty("scimType").GetString());
        Assert.Equal(HttpStatusCode.OK, (await scim.PatchScim($"/scim/v2/Groups/{groupId}", new { schemas = new[] { "urn:ietf:params:scim:api:messages:2.0:PatchOp" }, Operations = new[] { new { op = "remove", path = $"members[value eq \"{bobId}\"]" } } })).StatusCode);

        // PUT with the full member list, as Okta pushes groups.
        var replaced = await (await scim.PutScim($"/scim/v2/Groups/{groupId}", new { schemas = new[] { "urn:ietf:params:scim:schemas:core:2.0:Group" }, id = groupId, displayName = "Crew " + suffix, members = new[] { new { value = bobId }, new { value = carolId } } })).Json();
        Assert.Equal(2, replaced.GetProperty("members").GetArrayLength());

        // The group's roles still reach the user's claims through the administration console's model.
        using var admin = await Browser.AdminAsync(fixture);
        var adminGroup = await admin.GetJson($"/api/admin/groups/{groupId}");
        Assert.Equal(2, adminGroup.GetProperty("group").GetProperty("members").GetInt64());

        Assert.Equal(HttpStatusCode.NoContent, (await scim.Delete($"/scim/v2/Groups/{groupId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await scim.Get($"/scim/v2/Groups/{groupId}")).StatusCode);
        Assert.Equal(0, (await scim.GetJson($"/scim/v2/Users/{carolId}")).GetProperty("groups").GetArrayLength());

        await scim.Delete($"/scim/v2/Users/{bobId}");
        await scim.Delete($"/scim/v2/Users/{carolId}");
    }

    private HttpClient Scim(string token)
    {
        var client = fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<HttpClient> ScimClientAsync()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var created = await (await admin.PostJson("/api/admin/scim/tokens", new { name = "tests" })).Json();
        return Scim(created.GetProperty("value").GetString()!);
    }
}

/// <summary>SCIM requests: the <c>application/scim+json</c> media type, PATCH, and extension schemas as extra properties.</summary>
public static class ScimHttp
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> PostScim(this HttpClient client, string path, object body, params (string Key, object Value)[] extra) => client.Send(HttpMethod.Post, path, body, extra);

    public static Task<HttpResponseMessage> PutScim(this HttpClient client, string path, object body) => client.Send(HttpMethod.Put, path, body, []);

    public static Task<HttpResponseMessage> PatchScim(this HttpClient client, string path, object body) => client.Send(HttpMethod.Patch, path, body, []);

    private static Task<HttpResponseMessage> Send(this HttpClient client, HttpMethod method, string path, object body, (string Key, object Value)[] extra)
    {
        var json = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(body))!.AsObject();
        foreach (var (key, value) in extra)
        {
            json[key] = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(value));
        }

        var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative))
        {
            Content = new StringContent(json.ToJsonString(), Encoding.UTF8, "application/scim+json")
        };
        return client.SendAsync(request, Ct);
    }
}
