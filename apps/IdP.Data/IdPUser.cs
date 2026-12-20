// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>
/// A user of the identity provider, as stored in MongoDB. ASP.NET Core Identity keeps its part in
/// <see cref="OidcIdentityUser"/>, through the stores of MinApiLib.Oidc.Identity.MongoDB; this adds what only the
/// identity provider needs.
/// </summary>
public sealed class IdPUser : OidcIdentityUser
{
    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    /// <summary>The identifier of the user in the system that provisions it (SCIM <c>externalId</c>).</summary>
    public string? ExternalId { get; set; }

    /// <summary>The alias of the directory that checks the password of the user, or null when this server does.</summary>
    public string? Directory { get; set; }

    /// <summary>The identifier of the user in its directory. SCIM has its own, <see cref="ExternalId"/>.</summary>
    public string? DirectoryId { get; set; }

    /// <summary>The user is disabled because it left the directory, so it is enabled again if it comes back.</summary>
    public bool DisabledByDirectory { get; set; }

    /// <summary>Free profile attributes, issued as claims when a resource asks for them (for example <c>picture</c>, <c>locale</c>, <c>department</c>).</summary>
    public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.Ordinal);

    /// <summary>Whether the user can sign in. A disabled user keeps the data but gets no session or token.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The ids of the groups the user belongs to. <see cref="OidcIdentityUser.Roles"/> holds the roles assigned directly.</summary>
    public List<string> Groups { get; set; } = [];

    public DateTime? LastSignInAt { get; set; }

    /// <summary>
    /// The roles the user holds: its own and those of its groups, once each (case-insensitive), in alphabetical order.
    /// Tokens, the session cookie and the APIs all use this, so they agree.
    /// </summary>
    public IReadOnlyList<string> EffectiveRoles(IEnumerable<IdPGroup> groups)
        => Roles.Concat(groups.SelectMany(g => g.Roles))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public string DisplayName => string.Join(' ', new[] { FirstName, LastName }.Where(s => !string.IsNullOrWhiteSpace(s))) is { Length: > 0 } name ? name : UserName;
}
