// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetUsers;

public readonly record struct Request(
    [FromQuery] string? Q,
    [FromQuery] string? Role,
    [FromQuery] string? Group,
    [FromQuery] bool? Enabled,
    [FromQuery] int? Page,
    [FromQuery] int? PageSize,
    [FromServices] IdPMongoContext Db);
