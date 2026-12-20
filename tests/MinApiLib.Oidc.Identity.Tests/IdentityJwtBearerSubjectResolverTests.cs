// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.Tests;

public sealed class IdentityJwtBearerSubjectResolverTests
{
    [Theory]
    [InlineData(TrustedIssuerSubjectType.SubjectId, null, "alice-id", true)]
    [InlineData(TrustedIssuerSubjectType.SubjectId, null, "alice", false)]
    [InlineData(TrustedIssuerSubjectType.UserName, null, "ALICE", true)]
    [InlineData(TrustedIssuerSubjectType.UserName, null, "alice-id", false)]
    [InlineData(TrustedIssuerSubjectType.ExternalLogin, "partner", "partner-key", true)]
    [InlineData(TrustedIssuerSubjectType.ExternalLogin, "partner", "other-key", false)]
    [InlineData(TrustedIssuerSubjectType.ExternalLogin, "other", "partner-key", false)]
    [InlineData(TrustedIssuerSubjectType.ExternalLogin, null, "partner-key", false)]
    public async Task Finds_the_user_as_the_issuer_names_it(TrustedIssuerSubjectType type, string? provider, string subject, bool found)
    {
        await using var host = await IdentityTestHost.StartAsync();
        await host.CreateUserAsync("alice", u =>
        {
            u.Id = "alice-id";
            u.Logins.Add(new UserLoginInfo("partner", "partner-key", "Partner"));
        });
        await using var scope = host.Services.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IJwtBearerSubjectResolver>();

        var id = await resolver.ResolveAsync(new TrustedIssuer { Issuer = "https://partner.example", SubjectType = type, ExternalLoginProvider = provider }, subject, [], TestContext.Current.CancellationToken);

        Assert.Equal(found ? "alice-id" : null, id);
    }
}
