// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>What to search audit events by; a null member does not filter.</summary>
/// <param name="Text">Part of the user name, the message, the event name or the IP address, whatever the case.</param>
public sealed record EventSearch(
    string? Category = null, string? Type = null, string? Name = null, string? SubjectId = null, string? ClientId = null, string? Text = null, DateTime? From = null, DateTime? To = null);
