// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Roles;

public sealed class CreateRoleTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_the_role_and_its_location()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = "role-" + Guid.NewGuid().ToString("N")[..8];

        var response = await admin.PostJson("/api/admin/roles", new { name = $"  {name} ", description = " Reads " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var role = await response.Json();
        Assert.Equal(name, role.GetProperty("name").GetString());
        Assert.Equal("Reads", role.GetProperty("description").GetString());
        Assert.False(role.GetProperty("builtIn").GetBoolean());
        Assert.Equal(0, role.GetProperty("users").GetInt64());
        Assert.Equal($"/api/admin/roles/{role.GetProperty("id").GetString()}", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"name":"   "}""")]
    public async Task Returns_400_when_the_name_is_missing(string json)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostAsync(new Uri("/api/admin/roles", UriKind.Relative), new StringContent(json, System.Text.Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.Name", out _));
    }

    [Fact]
    public async Task Returns_400_when_the_name_is_too_long()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/roles", new { name = new string('x', 101) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_name_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = "role-" + Guid.NewGuid().ToString("N")[..8];
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/roles", new { name })).StatusCode);

        var response = await admin.PostJson("/api/admin/roles", new { name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("name", out _));
    }
}
