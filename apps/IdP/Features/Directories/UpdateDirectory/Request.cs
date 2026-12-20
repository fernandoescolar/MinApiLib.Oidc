// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateDirectory;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Alias,
    [FromBody] DirectoryBody Body,
    [FromServices] IIdPDatabase Db,
    [FromServices] DirectoryConnector Connector,
    [FromServices] IEventService Events);
