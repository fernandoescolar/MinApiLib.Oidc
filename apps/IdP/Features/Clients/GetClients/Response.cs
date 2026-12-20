// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetClients;

public sealed record ResponseItem(string ClientId, string? ClientName, string? Description, bool Enabled, IReadOnlyList<string> AllowedGrantTypes,
    bool RequireConsent, bool RequireDPoP, int Secrets, string? LogoUri, string ProtocolType);
