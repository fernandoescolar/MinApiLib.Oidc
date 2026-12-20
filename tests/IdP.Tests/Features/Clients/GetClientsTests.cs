// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class GetClientsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_clients_that_match()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var marker = Guid.NewGuid().ToString("N")[..8];
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin, "Listed " + marker);

        var response = await admin.Get($"/api/admin/clients?q={marker.ToUpperInvariant()}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Json();
        Assert.Equal(1, page.GetProperty("total").GetInt64());
        var item = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(clientId, item.GetProperty("clientId").GetString());
        Assert.Equal(1, item.GetProperty("secrets").GetInt32());
        Assert.Equal("authorization_code", Assert.Single(item.GetProperty("allowedGrantTypes").EnumerateArray()).GetString());
    }

    [Fact]
    public async Task Returns_200_with_every_client_a_page_at_a_time_sorted_by_id()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await ClientTestData.CreateClientAsync(admin);
        await ClientTestData.CreateClientAsync(admin);

        var response = await admin.Get("/api/admin/clients?page=2&pageSize=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Json();
        Assert.True(page.GetProperty("total").GetInt64() >= 2);
        Assert.Equal(2, page.GetProperty("pageNumber").GetInt32());
        Assert.Equal(1, page.GetProperty("pageSize").GetInt32());
        Assert.Single(page.GetProperty("items").EnumerateArray());
        var all = (await admin.GetJson("/api/admin/clients?pageSize=200")).GetProperty("items").EnumerateArray().Select(c => c.GetProperty("clientId").GetString()!).ToList();
        Assert.Equal(all.Order(StringComparer.Ordinal), all);
    }

    [Theory]
    [InlineData("?page=0&pageSize=0", 1, 1)]
    [InlineData("?page=-3&pageSize=1000", 1, 200)]
    public async Task Keeps_the_paging_within_its_limits(string query, int pageNumber, int pageSize)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var page = await admin.GetJson("/api/admin/clients" + query);

        Assert.Equal(pageNumber, page.GetProperty("pageNumber").GetInt32());
        Assert.Equal(pageSize, page.GetProperty("pageSize").GetInt32());
    }
}
