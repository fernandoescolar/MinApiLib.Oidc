// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.ActivateSamlCertificate;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Id,
    [FromServices] IIdPDatabase Db,
    [FromServices] SamlCertificates Certificates,
    [FromServices] IEventService Events);
