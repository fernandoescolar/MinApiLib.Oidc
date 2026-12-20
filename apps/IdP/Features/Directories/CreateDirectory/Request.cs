// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateDirectory;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromBody] DirectoryBody Body,
    [FromServices] IIdPDatabase Db,
    [FromServices] DirectoryConnector Connector,
    [FromServices] IEventService Events);
