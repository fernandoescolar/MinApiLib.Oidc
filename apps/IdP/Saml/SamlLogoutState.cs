// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>A logout that an application asked for, once its message was checked.</summary>
/// <param name="ClientId">The application.</param>
/// <param name="RequestId">The identifier of the request.</param>
/// <param name="RelayState">What the application wants back.</param>
/// <param name="NameId">The user.</param>
/// <param name="SessionIndexes">The sessions.</param>
/// <param name="IsSigned">Whether the message is surely of the application. Otherwise the user has to confirm.</param>
public sealed record SamlLogoutState(string ClientId, string RequestId, string? RelayState, string NameId, IReadOnlyList<string> SessionIndexes, bool IsSigned);
