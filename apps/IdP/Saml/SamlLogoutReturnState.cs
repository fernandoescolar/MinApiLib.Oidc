// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>The answer that an application waits for when the logout it asked for ends.</summary>
public sealed record SamlLogoutReturnState(string ClientId, string RequestId, string? RelayState);
