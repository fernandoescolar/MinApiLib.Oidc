// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>Validates <c>client_secret_jwt</c> with the encrypted keys of <see cref="SymmetricKeys"/>.</summary>
public sealed class SymmetricKeySecretValidator(
    SymmetricKeys keys, IIssuerNameService issuerNameService, IReplayCache replayCache, ILogger<SymmetricKeySecretValidator> logger)
    : ClientSecretJwtSecretValidator(issuerNameService, replayCache, logger)
{
    protected override Task<string?> GetKeyAsync(Secret secret) => Task.FromResult(keys.Read(secret.Value));
}
