// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Grants;

public sealed class GetGrantsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_grants_that_match_and_their_user_and_client_names()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var userId = await TestData.CreateUserAsync(admin, userName);
        var (clientId, _) = await Clients.ClientTestData.CreateClientAsync(admin, "Granted app");
        var key = await FlowTestData.StoreGrantAsync(fixture, userId, clientId, sessionId: "session-1");
        await FlowTestData.StoreGrantAsync(fixture, userId, clientId, type: "user_consent");

        var response = await admin.Get($"/api/admin/grants?subjectId={userId}&type=refresh_token");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Json();
        Assert.Equal(1, page.GetProperty("total").GetInt64());
        var grant = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(key, grant.GetProperty("key").GetString());
        Assert.Equal(userName, grant.GetProperty("subjectName").GetString());
        Assert.Equal("Granted app", grant.GetProperty("clientName").GetString());
        Assert.Equal("session-1", grant.GetProperty("sessionId").GetString());
    }

    [Fact]
    public async Task Filters_by_client_and_session()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userId = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        var clientId = TestData.NewName("client");
        await FlowTestData.StoreGrantAsync(fixture, userId, clientId, sessionId: "a");
        await FlowTestData.StoreGrantAsync(fixture, userId, clientId, sessionId: "b");

        var byClient = await admin.GetJson($"/api/admin/grants?clientId={clientId}");
        var bySession = await admin.GetJson($"/api/admin/grants?clientId={clientId}&sessionId=b");

        Assert.Equal(2, byClient.GetProperty("total").GetInt64());
        Assert.Equal("b", Assert.Single(bySession.GetProperty("items").EnumerateArray()).GetProperty("sessionId").GetString());
        // A client that is not registered has no name.
        Assert.Equal(JsonValueKind.Null, bySession.GetProperty("items")[0].GetProperty("clientName").ValueKind);
    }

    [Fact]
    public async Task Returns_200_with_no_grants_when_none_match()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var page = await admin.GetJson("/api/admin/grants?subjectId=missing");

        Assert.Equal(0, page.GetProperty("total").GetInt64());
        Assert.Empty(page.GetProperty("items").EnumerateArray());
    }
}
