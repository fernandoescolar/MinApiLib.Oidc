// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>The tree of entries: the base, the containers under it, and their entries.</summary>
internal sealed class LdapTree(string baseDn, IReadOnlyList<ILdapContainer> containers)
{
    private static readonly DistinguishedName SubschemaName = DistinguishedName.Parse(LdapSchema.SubschemaDn);

    private readonly DistinguishedName _base = DistinguishedName.Parse(baseDn);

    /// <summary>The entries of a search, with all their attributes.</summary>
    /// <exception cref="LdapException">The base does not exist, or the caller cannot search.</exception>
    public async IAsyncEnumerable<LdapEntry> SearchAsync(LdapSearchRequest request, LdapIdentity? identity, bool canStartTls, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var name = DistinguishedName.Parse(request.BaseDn);
        if (request.Scope == LdapScope.BaseObject && Describing(name, canStartTls) is { } description)
        {
            if (LdapFilterEvaluator.Matches(request.Filter, description))
            {
                yield return description;
            }

            yield break;
        }

        if (identity == null)
        {
            throw new LdapException(LdapResultCode.InsufficientAccessRights, "Bind first.");
        }

        var entries = identity.OnlyOwnEntry ? OwnAsync(request, name, identity, cancellationToken) : FindAsync(request, name, cancellationToken);
        await foreach (var found in entries)
        {
            var entry = found with { Attributes = [.. found.Attributes, new("entryDN", found.Dn), new("subschemaSubentry", LdapSchema.SubschemaDn)] };
            if (LdapFilterEvaluator.Matches(request.Filter, entry))
            {
                yield return entry;
            }
        }
    }

    private static LdapEntry? Describing(DistinguishedName name, bool canStartTls, string baseDn)
        => name.Names.Count == 0 ? LdapSchema.Root(baseDn, canStartTls) : name.Equals(SubschemaName) ? LdapSchema.Subschema : null;

    private LdapEntry? Describing(DistinguishedName name, bool canStartTls) => Describing(name, canStartTls, baseDn);

    private async IAsyncEnumerable<LdapEntry> FindAsync(LdapSearchRequest request, DistinguishedName name, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (name.Equals(_base))
        {
            if (request.Scope != LdapScope.SingleLevel)
            {
                yield return BaseEntry();
            }

            if (request.Scope == LdapScope.BaseObject)
            {
                yield break;
            }

            foreach (var container in containers)
            {
                yield return ContainerEntry(container);
                if (request.Scope == LdapScope.WholeSubtree)
                {
                    await foreach (var entry in ListAsync(container, request, cancellationToken))
                    {
                        yield return entry;
                    }
                }
            }

            yield break;
        }

        if (containers.FirstOrDefault(c => name.Equals(NameOf(c))) is { } requested)
        {
            if (request.Scope != LdapScope.SingleLevel)
            {
                yield return ContainerEntry(requested);
            }

            if (request.Scope != LdapScope.BaseObject)
            {
                await foreach (var entry in ListAsync(requested, request, cancellationToken))
                {
                    yield return entry;
                }
            }

            yield break;
        }

        var found = await GetAsync(name, request, cancellationToken) ?? throw new LdapException(LdapResultCode.NoSuchObject);
        if (request.Scope != LdapScope.SingleLevel)
        {
            yield return found;
        }
    }

    // A user that searches finds itself where it is looked for, and nothing anywhere else.
    private async IAsyncEnumerable<LdapEntry> OwnAsync(LdapSearchRequest request, DistinguishedName name, LdapIdentity identity, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var own = DistinguishedName.Parse(identity.Dn);
        var inScope = request.Scope switch
        {
            LdapScope.BaseObject => own.Equals(name),
            LdapScope.SingleLevel => own.IsChildOf(name),
            _ => own.IsWithin(name)
        };
        if (inScope && await GetAsync(own, request, cancellationToken) is { } entry)
        {
            yield return entry;
        }
    }

    private IAsyncEnumerable<LdapEntry> ListAsync(ILdapContainer container, LdapSearchRequest request, CancellationToken cancellationToken)
        => LdapFilterEvaluator.CouldMatch(request.Filter, container.ObjectClasses)
            ? container.FindAsync(Query(container, request, request.Filter), cancellationToken)
            : AsyncEnumerable.Empty<LdapEntry>();

    private async Task<LdapEntry?> GetAsync(DistinguishedName name, LdapSearchRequest request, CancellationToken cancellationToken)
    {
        var container = containers.FirstOrDefault(c => name.IsChildOf(NameOf(c)));
        if (container == null || name.Names[0] is not { Parts.Count: 1 } own || !own.Type.Equals(container.NamingAttribute, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // Only the name narrows it: whether the entry exists does not depend on the filter.
        var query = Query(container, request, new LdapEqualFilter(container.NamingAttribute, own.Value));
        await foreach (var entry in container.FindAsync(query, cancellationToken))
        {
            if (DistinguishedName.Parse(entry.Dn).Equals(name))
            {
                return entry;
            }
        }

        return null;
    }

    private LdapContainerQuery Query(ILdapContainer container, LdapSearchRequest request, LdapFilter filter)
    {
        var needed = new HashSet<string>(request.Attributes, StringComparer.OrdinalIgnoreCase);
        if (needed.Count == 0)
        {
            needed.Add("*");
        }

        LdapAttributes.Collect(request.Filter, needed);
        return new LdapContainerQuery(TextOf(container), container.NamingAttribute, filter, needed);
    }

    private string TextOf(ILdapContainer container) => $"ou={DistinguishedName.Escape(container.Name)},{baseDn}";

    private DistinguishedName NameOf(ILdapContainer container) => DistinguishedName.Parse(TextOf(container));

    private LdapEntry ContainerEntry(ILdapContainer container)
        => new(TextOf(container), [new("objectClass", "top", "organizationalUnit"), new("ou", container.Name)]);

    private LdapEntry BaseEntry()
    {
        var (type, value) = (_base.Names[0].Type, _base.Names[0].Value);
        var objectClass = type.ToUpperInvariant() switch
        {
            "DC" => "domain",
            "O" => "organization",
            "OU" => "organizationalUnit",
            _ => "extensibleObject"
        };
        return new(baseDn, [new("objectClass", "top", objectClass), new(type, value)]);
    }
}
