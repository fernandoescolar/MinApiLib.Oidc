// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.MongoDB;

/// <summary>How a SCIM attribute is stored, so a filter or a sort on it becomes a MongoDB query.</summary>
public enum ScimAttributeKind
{
    /// <summary>A string compared without regard to case (SCIM strings are not case-exact by default).</summary>
    Text,

    /// <summary>An identifier, compared exactly.</summary>
    Identifier,

    Boolean,

    DateTime,

    /// <summary>An attribute every document has implicitly (<c>emails.type eq "work"</c>): the condition is always true.</summary>
    Implicit
}
