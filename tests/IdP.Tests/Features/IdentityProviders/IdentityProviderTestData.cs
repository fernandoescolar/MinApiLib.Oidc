// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.IdentityProviders;

/// <summary>
/// External providers for the tests. They stay off the login page and are deleted afterwards, since other tests read
/// the providers there are.
/// </summary>
internal sealed class IdentityProviderTestData(HttpClient admin) : IAsyncDisposable
{
    private readonly List<string> _aliases = [];

    public static object Body(string alias, string displayName = "Corporate") => new
    {
        alias,
        displayName,
        authority = "https://login.example.com/",
        clientId = "idp",
        clientSecret = "secret",
        showOnLoginPage = false
    };

    /// <summary>Creates a provider; answers its alias.</summary>
    public async Task<string> CreateAsync(string? displayName = null, int? order = null)
    {
        var alias = Track(TestData.NewName("idp"));
        var response = await admin.PostJson("/api/admin/identity-providers", new
        {
            alias,
            displayName = displayName ?? "Corporate",
            authority = "https://login.example.com",
            clientId = "idp",
            clientSecret = "secret",
            showOnLoginPage = false,
            order
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return alias;
    }

    /// <summary>Deletes the provider when the test ends, if it was created.</summary>
    public string Track(string alias)
    {
        _aliases.Add(alias);
        return alias;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var alias in _aliases)
        {
            await admin.Delete($"/api/admin/identity-providers/{alias}");
        }
    }
}
