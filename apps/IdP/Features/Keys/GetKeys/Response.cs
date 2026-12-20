// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetKeys;

public sealed record Response(string JwksUri, IReadOnlyList<ResponseKey> Keys);

public sealed record ResponseKey(string Id, DateTime Created, string Algorithm, bool DataProtected, int Version)
{
    public static implicit operator ResponseKey(SerializedKey k) => new(k.Id, k.Created, k.Algorithm, k.DataProtected, k.Version);
}
