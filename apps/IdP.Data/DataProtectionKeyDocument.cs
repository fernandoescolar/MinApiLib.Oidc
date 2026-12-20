// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>A data protection key, as ASP.NET Core writes it, in the <c>dataProtectionKeys</c> collection.</summary>
public sealed class DataProtectionKeyDocument
{
    public string Id { get; set; } = default!;

    public string Xml { get; set; } = default!;

    public DateTime Created { get; set; }
}
