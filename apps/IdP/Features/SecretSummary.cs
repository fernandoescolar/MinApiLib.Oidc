// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>A secret of a client or an API resource as the administration API shows it: never its value.</summary>
public sealed record SecretSummary(string Id, string? Description, DateTime? Expiration, string Type)
{
    public static SecretSummary From(Secret secret) => new(Secrets.Fingerprint(secret), secret.Description, secret.Expiration, secret.Type);
}
