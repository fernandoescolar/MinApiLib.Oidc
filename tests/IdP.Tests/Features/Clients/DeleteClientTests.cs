// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class DeleteClientTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_removes_the_client_and_its_grants()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin);
        var userId = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        await FlowTestData.StoreGrantAsync(fixture, userId, clientId);

        var response = await admin.Delete($"/api/admin/clients/{clientId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Get($"/api/admin/clients/{clientId}")).StatusCode);
        Assert.Equal(0, (await admin.GetJson($"/api/admin/grants?clientId={clientId}")).GetProperty("total").GetInt64());
    }

    [Fact]
    public async Task Returns_404_when_the_client_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/clients/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
