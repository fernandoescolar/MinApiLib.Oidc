// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.MongoDB.Tests;

public sealed class TrustedIssuerStoreTests(MongoFixture mongo)
{
    [Fact]
    public async Task An_issuer_is_stored_replaced_and_found_by_its_exact_identifier()
    {
        var context = mongo.CreateContext();
        var store = new MongoTrustedIssuerStore(context);
        var cancellation = TestContext.Current.CancellationToken;
        var issuer = new TrustedIssuer
        {
            Issuer = "https://partner.example",
            JwksUri = "https://partner.example/jwks",
            AllowedClients = { "client" },
            SubjectType = TrustedIssuerSubjectType.UserName
        };
        await context.UpsertAsync(issuer, cancellation);
        issuer.Enabled = false;
        await context.UpsertAsync(issuer, cancellation);

        var found = await store.FindByIssuerAsync("https://partner.example", cancellation);

        Assert.NotNull(found);
        Assert.False(found.Enabled);
        Assert.Equal("https://partner.example/jwks", found.JwksUri);
        Assert.Equal(["client"], found.AllowedClients);
        Assert.Equal(TrustedIssuerSubjectType.UserName, found.SubjectType);
        Assert.Null(await store.FindByIssuerAsync("https://PARTNER.example", cancellation));
    }
}
