// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.MongoDB;

/// <summary>
/// The issuers whose JWTs are accepted as grants (RFC 7523), in MongoDB.
/// </summary>
/// <remarks>
/// <c>AddMongoStores()</c> registers it, but the grant stays off until <c>OidcServerOptions.JwtBearerGrant.Enabled</c> is set.
/// </remarks>
public class MongoTrustedIssuerStore : ITrustedIssuerStore
{
    private readonly OidcServerMongoContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="MongoTrustedIssuerStore"/> class.
    /// </summary>
    public MongoTrustedIssuerStore(OidcServerMongoContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<TrustedIssuer?> FindByIssuerAsync(string issuer, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(issuer);
        return _context.TrustedIssuers.Find(i => i.Issuer == issuer).FirstOrDefaultAsync(cancellationToken)!;
    }
}
