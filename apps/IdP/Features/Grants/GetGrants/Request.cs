// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetGrants;

public readonly record struct Request(
    [FromQuery] string? SubjectId,
    [FromQuery] string? ClientId,
    [FromQuery] string? Type,
    [FromQuery] string? SessionId,
    [FromQuery] int? Page,
    [FromQuery] int? PageSize,
    [FromServices] OidcServerMongoContext Oidc,
    [FromServices] IdPMongoContext Db);
