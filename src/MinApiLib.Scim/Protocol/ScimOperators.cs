// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

public static class ScimOperators
{
    public const string Equal = "eq";
    public const string NotEqual = "ne";
    public const string Contains = "co";
    public const string StartsWith = "sw";
    public const string EndsWith = "ew";
    public const string Present = "pr";
    public const string GreaterThan = "gt";
    public const string GreaterOrEqual = "ge";
    public const string LessThan = "lt";
    public const string LessOrEqual = "le";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Equal, NotEqual, Contains, StartsWith, EndsWith, Present, GreaterThan, GreaterOrEqual, LessThan, LessOrEqual
    };
}
