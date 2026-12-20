// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.EntityFramework;

/// <summary>How a SCIM attribute is compared.</summary>
internal enum ScimAttributeKind
{
    Text,
    Identifier,
    TextList,
    IdentifierList,
    Boolean,
    DateTime,
    Implicit,
    Resolved
}
