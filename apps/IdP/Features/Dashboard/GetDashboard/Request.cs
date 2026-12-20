// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetDashboard;

public readonly record struct Request(
    [FromServices] IIdPDatabase Db,
    [FromServices] IIssuerNameService Issuer,
    [FromServices] SamlCertificates SamlCertificates,
    [FromServices] IOptions<IdPOptions> Options);
