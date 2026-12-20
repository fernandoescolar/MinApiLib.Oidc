// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>A claim of the user that an application gets as an attribute.</summary>
/// <param name="Claim">The type of the claim.</param>
/// <param name="Name">The name the application expects.</param>
/// <param name="NameFormat">The format of the name, or <c>null</c> when it does not matter.</param>
public sealed record SamlAttributeMapping(string Claim, string Name, string? NameFormat = null);
