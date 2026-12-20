// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SignOutEverywhere;

/// <summary>Where the browser goes next: this session ended too.</summary>
public sealed record Response(string Redirect);
