// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>The rule for the names of API scopes, API resources and identity resources, which are their ids.</summary>
public static class ResourceNames
{
    public const int MaxLength = 200;

    public const string Message = "The name may not be empty, have spaces or be longer than 200 characters.";

    public static bool IsValid(string? name)
        => !string.IsNullOrWhiteSpace(name) && name.Length <= MaxLength && !name.Any(char.IsWhiteSpace);
}
