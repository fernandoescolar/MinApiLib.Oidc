// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateRecoveryCodes;

/// <summary>The new recovery codes, shown once. The previous ones stop working.</summary>
public sealed record Response(IEnumerable<string>? RecoveryCodes);
