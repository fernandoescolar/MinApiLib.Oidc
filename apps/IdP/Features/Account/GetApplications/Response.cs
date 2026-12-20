// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetApplications;

public sealed record ResponseItem(string ClientId, string ClientName, string? ClientUri, string? LogoUri, IReadOnlyList<string> Scopes,
    DateTime CreationTime, DateTime? Expiration, string? Description);
