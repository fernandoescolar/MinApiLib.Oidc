// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.IntegrationTests.Features.Session;

public class CheckSessionTests : IDisposable
{
    private const string Category = "Check session endpoint";

    private OidcServerPipeline _mockPipeline = new OidcServerPipeline();

    public void Dispose()
    {
        _mockPipeline.Dispose();
        GC.SuppressFinalize(this);
    }


    public CheckSessionTests()
    {
        _mockPipeline.Initialize();
        _mockPipeline.Options.Endpoints.EnableCheckSessionEndpoint = true;
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Get_request_should_not_return_404()
    {
        var response = await _mockPipeline.BackChannelClient.GetAsync(OidcServerPipeline.CheckSessionEndpoint, TestContext.Current.CancellationToken);

        Assert.NotEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Csp_header_allows_the_script_of_the_page()
    {
        var response = await _mockPipeline.BackChannelClient.GetAsync(OidcServerPipeline.CheckSessionEndpoint, TestContext.Current.CancellationToken);

        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var start = html.IndexOf("<script>", StringComparison.Ordinal) + "<script>".Length;
        var script = html[start..html.IndexOf("</script>", start, StringComparison.Ordinal)];
        var hash = "sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(script)));
        var csp = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains($"script-src '{hash}'", csp, StringComparison.Ordinal);
    }
}
