// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetKeys;

/// <param name="JwksUri">Where the public keys are.</param>
/// <param name="SigningAlgorithms">The algorithms the server signs with. The first one is the default.</param>
/// <param name="SupportedAlgorithms">The algorithms the server accepts in what clients and issuers sign.</param>
/// <param name="Keys">The signing keys, newest first.</param>
public sealed record Response(string JwksUri, IReadOnlyList<string> SigningAlgorithms, IReadOnlyList<string> SupportedAlgorithms, IReadOnlyList<ResponseKey> Keys);

/// <param name="Id">The <c>kid</c> of the key.</param>
/// <param name="Created">When it was created.</param>
/// <param name="Algorithm">The algorithm it signs with.</param>
/// <param name="DataProtected">Whether it is stored encrypted.</param>
/// <param name="Version">The format it is stored in.</param>
/// <param name="State"><c>next</c>, <c>signing</c> or <c>retired</c>. Empty when this server cannot read the key.</param>
/// <param name="SigningFrom">When the next key starts to sign.</param>
/// <param name="SigningUntil">When it stops signing.</param>
/// <param name="PublishedUntil">When the tokens it signed stop being valid.</param>
public sealed record ResponseKey(string Id, DateTime Created, string Algorithm, bool DataProtected, int Version, string? State, DateTime? SigningFrom, DateTime? SigningUntil, DateTime? PublishedUntil)
{
    public static ResponseKey From(SerializedKey key, ManagedSigningKey? managed)
        => new(key.Id, Utc(key.Created), key.Algorithm, key.DataProtected, key.Version, NameOf(managed?.State), managed?.SigningFrom is { } from ? Utc(from) : null,
            managed == null ? null : Utc(managed.SigningUntil), managed == null ? null : Utc(managed.PublishedUntil));

    private static string? NameOf(SigningKeyState? state) => state switch
    {
        SigningKeyState.Next => "next",
        SigningKeyState.Signing => "signing",
        SigningKeyState.Retired => "retired",
        _ => null
    };

    // SQLite does not say that the dates are in UTC.
    private static DateTime Utc(DateTime date) => DateTime.SpecifyKind(date, DateTimeKind.Utc);
}
