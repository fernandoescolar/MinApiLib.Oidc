// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetEvents;

public readonly record struct Request(
    [FromQuery] string? Category,
    [FromQuery] string? Type,
    [FromQuery] string? Name,
    [FromQuery] string? SubjectId,
    [FromQuery] string? ClientId,
    [FromQuery] string? Q,
    [FromQuery] DateTime? From,
    [FromQuery] DateTime? To,
    [FromQuery] int? Page,
    [FromQuery] int? PageSize,
    [FromServices] IdPMongoContext Db);
