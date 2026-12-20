// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>How far the logout of the applications has gone.</summary>
/// <param name="LogoutId">The logout, which has the user, the session and the applications.</param>
/// <param name="Done">How many applications have been told.</param>
public sealed record SamlLogoutChain(string LogoutId, int Done);
