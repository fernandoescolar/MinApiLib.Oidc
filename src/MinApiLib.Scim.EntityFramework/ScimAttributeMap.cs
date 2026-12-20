// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.EntityFramework;

/// <summary>
/// The attributes a SCIM filter or sort can use, by SCIM name (<c>userName</c>, <c>emails.value</c>), and what each is in
/// the entity. Anything else is rejected.
/// </summary>
/// <typeparam name="T">The entity.</typeparam>
public sealed class ScimAttributeMap<T>
{
    private readonly Dictionary<string, ScimAttributeEntry<T>> _entries = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Text compared without case (<c>caseExact</c> false).</summary>
    /// <param name="name">The SCIM name.</param>
    /// <param name="selector">The property.</param>
    /// <param name="normalized">The property with the same text in upper case, when there is one: its index is used.</param>
    public ScimAttributeMap<T> Text(string name, Expression<Func<T, string?>> selector, Expression<Func<T, string?>>? normalized = null)
        => Add(name, new(ScimAttributeKind.Text, selector, normalized));

    /// <summary>Text compared exactly, such as an id.</summary>
    public ScimAttributeMap<T> Identifier(string name, Expression<Func<T, string?>> selector) => Add(name, new(ScimAttributeKind.Identifier, selector));

    /// <summary>A list of texts compared without case: a comparison is true when it is for one of them.</summary>
    public ScimAttributeMap<T> TextList(string name, Expression<Func<T, IEnumerable<string>>> selector) => Add(name, new(ScimAttributeKind.TextList, selector));

    /// <summary>A list of ids: a comparison is true when it is for one of them.</summary>
    public ScimAttributeMap<T> IdentifierList(string name, Expression<Func<T, IEnumerable<string>>> selector) => Add(name, new(ScimAttributeKind.IdentifierList, selector));

    /// <summary>A boolean.</summary>
    public ScimAttributeMap<T> Boolean(string name, Expression<Func<T, bool>> selector) => Add(name, new(ScimAttributeKind.Boolean, selector));

    /// <summary>A date, in UTC.</summary>
    public ScimAttributeMap<T> DateTime(string name, Expression<Func<T, DateTime?>> selector) => Add(name, new(ScimAttributeKind.DateTime, selector));

    /// <summary>An attribute the host always answers the same for, such as <c>emails.type</c>: any comparison is true.</summary>
    public ScimAttributeMap<T> Implicit(string name) => Add(name, new(ScimAttributeKind.Implicit));

    /// <summary>An attribute that needs a query of its own, such as the members of a group.</summary>
    public ScimAttributeMap<T> Resolved(string name, Func<ScimComparison, CancellationToken, Task<Expression<Func<T, bool>>>> resolve) => Add(name, new(ScimAttributeKind.Resolved, Resolve: resolve));

    internal ScimAttributeEntry<T>? Find(string name) => _entries.GetValueOrDefault(name);

    private ScimAttributeMap<T> Add(string name, ScimAttributeEntry<T> entry)
    {
        _entries.Add(name, entry);
        return this;
    }
}
