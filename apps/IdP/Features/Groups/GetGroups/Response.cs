// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetGroups;

public sealed record ResponseItem(string Id, string Name, string? Description, IReadOnlyList<string> Roles, IReadOnlyDictionary<string, string> Attributes, long Members, DateTime CreatedAt);
