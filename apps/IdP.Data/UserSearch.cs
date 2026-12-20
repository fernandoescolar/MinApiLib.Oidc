// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>What to search users by; a null member does not filter.</summary>
/// <param name="Text">Part of the user name, the e-mail, the first name or the last name, whatever the case.</param>
/// <param name="Role">A role assigned to the user.</param>
/// <param name="Group">The id of a group of the user.</param>
/// <param name="Enabled">Whether the user can sign in.</param>
public sealed record UserSearch(string? Text = null, string? Role = null, string? Group = null, bool? Enabled = null);
