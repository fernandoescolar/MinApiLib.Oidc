// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.AddClientSecret;

/// <summary>The new secret and its value in clear, which is not shown again. A public key has no value to show.</summary>
public sealed record Response(ResponseSecret Secret, string? Value);

public sealed record ResponseSecret(string Id, string? Description, DateTime? Expiration, string Type)
{
    public static implicit operator ResponseSecret(Secret secret) => new(Secrets.Fingerprint(secret), secret.Description, secret.Expiration, secret.Type);
}
