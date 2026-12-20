// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.ReadSamlMetadata;

public readonly record struct Request([FromBody] RequestBody Body);

/// <param name="Xml">The metadata of the application.</param>
public sealed record RequestBody(string? Xml);
