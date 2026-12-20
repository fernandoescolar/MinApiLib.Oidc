// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.TestDirectory;

public readonly record struct Request(
    [FromRoute] string Alias,
    [FromBody] RequestBody Body,
    [FromServices] IIdPDatabase Db,
    [FromServices] DirectoryConnector Connector);

public sealed record RequestBody(string? UserName);
