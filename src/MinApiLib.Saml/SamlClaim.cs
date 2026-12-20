// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>Something an assertion says of the user (an <c>Attribute</c>).</summary>
/// <param name="Name">The name the application expects.</param>
/// <param name="Values">The values.</param>
/// <param name="NameFormat">One of <see cref="SamlConstants.AttributeNameFormats"/>.</param>
/// <param name="FriendlyName">A name for people.</param>
public sealed record SamlClaim(string Name, IReadOnlyList<string> Values, string? NameFormat = null, string? FriendlyName = null);
