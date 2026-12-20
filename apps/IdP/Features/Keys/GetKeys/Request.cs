// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetKeys;

public readonly record struct Request([FromServices] ISigningKeyManager Manager, [FromServices] ISigningKeyStore Store, [FromServices] IIssuerNameService Issuer, [FromServices] IOptions<MinApiLib.Oidc.Server.Core.Configuration.OidcServerOptions> Options);
