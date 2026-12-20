// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetClients;

public readonly record struct Request(
    [FromQuery] string? Q,
    [FromQuery] int? Page,
    [FromQuery] int? PageSize,
    [FromServices] OidcServerMongoContext Db);
