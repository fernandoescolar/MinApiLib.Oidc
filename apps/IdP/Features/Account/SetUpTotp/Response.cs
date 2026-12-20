// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SetUpTotp;

/// <summary>The key to type in the authenticator app, and the same as a URI for its QR code.</summary>
public sealed record Response(string SharedKey, string AuthenticatorUri);
