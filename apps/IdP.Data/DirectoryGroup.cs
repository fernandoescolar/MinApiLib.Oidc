// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>The members of a group of a directory are in a group of this server.</summary>
/// <param name="Dn">The distinguished name of the group in the directory.</param>
/// <param name="GroupId">The id of the group here.</param>
public sealed record DirectoryGroup(string Dn, string GroupId);
