// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Keys;

/// <summary>
/// An automatically managed key and its schedule, in UTC. It does not have the key itself.
/// </summary>
/// <param name="Id">The key identifier, published as <c>kid</c>.</param>
/// <param name="Algorithm">The signing algorithm.</param>
/// <param name="State">What the key is for now.</param>
/// <param name="SigningFrom">When it starts to sign, for the next key.</param>
/// <param name="SigningUntil">When it stops signing.</param>
/// <param name="PublishedUntil">When it stops being published, and the tokens it signed stop being valid.</param>
public sealed record ManagedSigningKey(string Id, string Algorithm, SigningKeyState State, DateTime? SigningFrom, DateTime SigningUntil, DateTime PublishedUntil);
