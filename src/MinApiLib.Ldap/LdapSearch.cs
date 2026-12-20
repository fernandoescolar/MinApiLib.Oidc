// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>A search.</summary>
/// <param name="BaseDn">Where it starts.</param>
/// <param name="Filter">What the entries must match.</param>
public sealed record LdapSearch(string BaseDn, LdapFilter Filter)
{
    /// <summary>Which entries it looks at. By default, the base and everything under it.</summary>
    public LdapScope Scope { get; init; } = LdapScope.WholeSubtree;

    /// <summary>
    /// The attributes to return: none is every user attribute. Operational ones, such as <c>entryUUID</c>, are only
    /// returned when they are asked for, by name or with <c>+</c>.
    /// </summary>
    public IReadOnlyList<string> Attributes { get; init; } = [];

    /// <summary>The most entries to return, or 0 for all of them. The search ends there without an error.</summary>
    public int SizeLimit { get; init; }

    /// <summary>
    /// How many entries to ask for at a time, or 0 to ask for all at once. Servers limit how many they return at once, but
    /// not how many pages.
    /// </summary>
    public int PageSize { get; init; } = 500;
}
