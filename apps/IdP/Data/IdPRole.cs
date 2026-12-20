// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>A role of the identity provider: the Identity role, with a description and whether it is built in.</summary>
public sealed class IdPRole : MongoIdentityRole
{
    public string? Description { get; set; }

    /// <summary>Built-in roles cannot be deleted or renamed.</summary>
    public bool BuiltIn { get; set; }
}
