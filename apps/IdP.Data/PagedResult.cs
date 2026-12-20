// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>A page of a search, and how many results there are in all the pages.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, long Total);
