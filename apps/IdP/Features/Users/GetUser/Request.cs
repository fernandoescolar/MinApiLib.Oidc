// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetUser;

public readonly record struct Request(
    [FromRoute] string Id,
    [FromServices] IdPMongoContext Db);
