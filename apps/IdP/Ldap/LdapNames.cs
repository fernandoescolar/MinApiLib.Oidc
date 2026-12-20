// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Ldap;

/// <summary>The distinguished names of the LDAP server.</summary>
public sealed class LdapNames(IOptions<IdPOptions> options)
{
    public const string Users = "users";
    public const string Groups = "groups";
    public const string Services = "services";
    public const string UserAttribute = "uid";
    public const string GroupAttribute = "cn";
    public const string ServiceAttribute = "cn";

    private readonly string _baseDn = options.Value.Ldap.BaseDn;

    public string User(string userName) => Entry(UserAttribute, userName, Users);

    public string Group(string name) => Entry(GroupAttribute, name, Groups);

    public string Service(string name) => Entry(ServiceAttribute, name, Services);

    /// <summary>The name of the user, or null when it is not the name of one.</summary>
    public string? UserOf(DistinguishedName dn) => NameOf(dn, UserAttribute, Users);

    public string? GroupOf(DistinguishedName dn) => NameOf(dn, GroupAttribute, Groups);

    public string? ServiceOf(DistinguishedName dn) => NameOf(dn, ServiceAttribute, Services);

    private string Entry(string attribute, string name, string container) => $"{attribute}={DistinguishedName.Escape(name)},{Container(container)}";

    private string Container(string container) => $"ou={container},{_baseDn}";

    private string? NameOf(DistinguishedName dn, string attribute, string container)
        => dn.IsChildOf(DistinguishedName.Parse(Container(container))) && dn.Names[0] is { Parts.Count: 1 } name && name.Type.Equals(attribute, StringComparison.OrdinalIgnoreCase)
            ? name.Value
            : null;
}
