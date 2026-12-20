// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RegisterPasskey;

public sealed record Response(string Id, string? Name, DateTimeOffset CreatedAt, bool Synced, bool UserVerified)
{
    public static implicit operator Response(MongoUserPasskey p) => new(Base64Url.EncodeToString(p.CredentialId), p.Name, p.CreatedAt, p.IsBackedUp, p.IsUserVerified);
}
