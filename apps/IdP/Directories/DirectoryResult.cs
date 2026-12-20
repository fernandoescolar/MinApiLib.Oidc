// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Directories;

/// <summary>The end of a sign-in with the password of a directory.</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="User">The user, when there is an account here.</param>
public sealed record DirectoryResult(DirectoryOutcome Outcome, IdPUser? User = null);
