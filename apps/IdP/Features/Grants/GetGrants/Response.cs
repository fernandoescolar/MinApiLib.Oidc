// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetGrants;

public sealed record ResponseItem(string Key, string Type, string? SubjectId, string? SubjectName, string? SessionId, string ClientId, string? ClientName, string? Description,
    DateTime CreationTime, DateTime? Expiration, DateTime? ConsumedTime);
