// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlServer;

/// <param name="EntityId">The entity identifier, which is also the address of the metadata.</param>
/// <param name="SignInUrl">Where the applications send the requests to sign in.</param>
/// <param name="LogoutUrl">Where they send the logout messages.</param>
/// <param name="StartUrl">Where a sign-in without a request starts, with the client id after it.</param>
/// <param name="Certificates">The certificates, the one that signs first.</param>
public sealed record Response(string EntityId, string SignInUrl, string LogoutUrl, string StartUrl, IReadOnlyList<SamlCertificateModel> Certificates);
