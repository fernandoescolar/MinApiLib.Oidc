// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetKeys;

/// <param name="JwksUri">Where the public keys are.</param>
/// <param name="SigningAlgorithms">The algorithms the server signs with. The first one is the default.</param>
/// <param name="SupportedAlgorithms">The algorithms the server accepts in what clients and issuers sign.</param>
/// <param name="Keys">The signing keys, newest first.</param>
public sealed record Response(string JwksUri, IReadOnlyList<string> SigningAlgorithms, IReadOnlyList<string> SupportedAlgorithms, IReadOnlyList<ResponseKey> Keys);

public sealed record ResponseKey(string Id, DateTime Created, string Algorithm, bool DataProtected, int Version)
{
    public static implicit operator ResponseKey(SerializedKey k) => new(k.Id, k.Created, k.Algorithm, k.DataProtected, k.Version);
}
