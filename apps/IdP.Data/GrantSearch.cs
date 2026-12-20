// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>What to search grants by; a null member does not filter.</summary>
public sealed record GrantSearch(string? SubjectId = null, string? ClientId = null, string? Type = null, string? SessionId = null);
