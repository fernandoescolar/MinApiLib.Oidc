// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetScimSettings;

public sealed record Response(string BaseUrl, IReadOnlyList<ResponseToken> Tokens);

public sealed record ResponseToken(string Id, string Name, DateTime CreatedAt, string? CreatedBy, DateTime? ExpiresAt, DateTime? LastUsedAt, bool Expired)
{
    public static implicit operator ResponseToken(ScimTokenDocument token)
        => new(token.Id, token.Name, token.CreatedAt, token.CreatedBy, token.ExpiresAt, token.LastUsedAt, token.ExpiresAt != null && token.ExpiresAt <= DateTime.UtcNow);
}
