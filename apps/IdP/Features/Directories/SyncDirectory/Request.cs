// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SyncDirectory;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Alias,
    [FromServices] IIdPDatabase Db,
    [FromServices] DirectorySync Sync,
    [FromServices] IEventService Events);
