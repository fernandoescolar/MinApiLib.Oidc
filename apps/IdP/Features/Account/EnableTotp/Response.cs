// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.EnableTotp;

/// <summary>The recovery codes of the new second factor, shown once.</summary>
public sealed record Response(IEnumerable<string>? RecoveryCodes);
