// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetLdapServer;

public readonly record struct Request(
    [FromServices] IIdPDatabase Db,
    [FromServices] LdapNames Names,
    [FromServices] IOptions<IdPOptions> Options);
