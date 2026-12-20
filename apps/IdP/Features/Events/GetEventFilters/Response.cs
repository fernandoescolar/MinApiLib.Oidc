// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetEventFilters;

public sealed record Response(IReadOnlyList<string> Categories, IReadOnlyList<string> Names, IReadOnlyList<string> Types);
