// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features;

/// <summary>
/// What every slice of the JSON APIs (/api/admin, /api/account) shares, checked over the endpoints the application
/// really maps: who may call them, and that each one declares its name and tag.
/// </summary>
public sealed partial class ApiContractTests(IdPFixture fixture)
{
    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();

    private List<(string Method, string Path, RouteEndpoint Endpoint)> ApiEndpoints()
        => fixture.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText is { } route && (route.StartsWith("/api/admin", StringComparison.Ordinal) || route.StartsWith("/api/account", StringComparison.Ordinal)))
            .SelectMany(e => e.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Select(method => (method, RouteParameter().Replace(e.RoutePattern.RawText!, "x"), e)))
            .ToList();

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string path)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));
        if (method is "POST" or "PUT" or "PATCH")
        {
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        return client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void The_apis_are_mapped()
    {
        var endpoints = ApiEndpoints();

        Assert.Contains(endpoints, e => e is { Method: "GET", Path: "/api/admin/users" });
        Assert.Contains(endpoints, e => e is { Method: "GET", Path: "/api/account/me" });
        Assert.True(endpoints.Count > 70, $"Only {endpoints.Count} API endpoints are mapped.");
    }

    [Fact]
    public async Task Every_endpoint_answers_401_to_an_anonymous_caller()
    {
        using var anonymous = fixture.CreateBrowser();

        foreach (var (method, path, _) in ApiEndpoints())
        {
            var response = await SendAsync(anonymous, method, path);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path} answered {(int)response.StatusCode}.");
        }
    }

    [Fact]
    public async Task Every_admin_endpoint_answers_403_to_a_user_without_the_admin_role()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = "plain-" + Guid.NewGuid().ToString("N")[..8];
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/users", new { userName, password = "Plain-123456" })).StatusCode);
        using var user = fixture.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(user, userName, "Plain-123456")).StatusCode);
        await Browser.AddAntiforgeryHeaderAsync(user, "/account");

        foreach (var (method, path, _) in ApiEndpoints().Where(e => e.Path.StartsWith("/api/admin", StringComparison.Ordinal)))
        {
            var response = await SendAsync(user, method, path);
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{method} {path} answered {(int)response.StatusCode}.");
        }
    }

    [Fact]
    public void Every_endpoint_declares_a_unique_name_and_a_tag()
    {
        var endpoints = ApiEndpoints();

        foreach (var (method, path, endpoint) in endpoints)
        {
            Assert.False(string.IsNullOrEmpty(endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName), $"{method} {path} has no name.");
            Assert.True(endpoint.Metadata.GetMetadata<ITagsMetadata>()?.Tags.Count > 0, $"{method} {path} has no tag.");
        }

        var names = endpoints.Select(e => e.Endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()!.EndpointName).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
    }
}
