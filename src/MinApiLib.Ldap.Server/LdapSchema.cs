// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>The entries that describe the server: the root, with what it supports, and the schema.</summary>
internal static class LdapSchema
{
    public const string SubschemaDn = "cn=Subschema";

    private static readonly string[] ObjectClasses =
    [
        "( 2.5.6.0 NAME 'top' ABSTRACT MUST objectClass )",
        "( 2.5.6.4 NAME 'organization' SUP top STRUCTURAL MUST o MAY description )",
        "( 2.5.6.5 NAME 'organizationalUnit' SUP top STRUCTURAL MUST ou MAY description )",
        "( 0.9.2342.19200300.100.4.13 NAME 'domain' SUP top STRUCTURAL MUST dc MAY description )",
        "( 2.5.6.6 NAME 'person' SUP top STRUCTURAL MUST ( sn $ cn ) MAY ( userPassword $ telephoneNumber $ description ) )",
        "( 2.5.6.7 NAME 'organizationalPerson' SUP person STRUCTURAL MAY ( title $ ou ) )",
        "( 2.16.840.1.113730.3.2.2 NAME 'inetOrgPerson' SUP organizationalPerson STRUCTURAL MAY ( departmentNumber $ displayName $ employeeNumber $ givenName $ mail $ preferredLanguage $ uid ) )",
        "( 2.5.6.9 NAME 'groupOfNames' SUP top STRUCTURAL MUST ( member $ cn ) MAY description )"
    ];

    private static readonly string[] AttributeTypes =
    [
        "( 2.5.4.0 NAME 'objectClass' EQUALITY objectIdentifierMatch SYNTAX 1.3.6.1.4.1.1466.115.121.1.38 )",
        Text("2.5.4.3", "cn"), Text("2.5.4.4", "sn"), Text("2.5.4.42", "givenName"), Text("2.5.4.10", "o"), Text("2.5.4.11", "ou"), Text("2.5.4.12", "title"),
        Text("2.5.4.13", "description"), Text("0.9.2342.19200300.100.1.1", "uid"), Text("0.9.2342.19200300.100.1.3", "mail"), Text("0.9.2342.19200300.100.1.25", "dc"),
        Text("2.5.4.20", "telephoneNumber"), Text("2.16.840.1.113730.3.1.241", "displayName"), Text("2.16.840.1.113730.3.1.2", "departmentNumber"),
        Text("2.16.840.1.113730.3.1.3", "employeeNumber"), Text("2.16.840.1.113730.3.1.39", "preferredLanguage"),
        "( 2.5.4.31 NAME 'member' EQUALITY distinguishedNameMatch SYNTAX 1.3.6.1.4.1.1466.115.121.1.12 )",
        "( 1.2.840.113556.1.2.102 NAME 'memberOf' EQUALITY distinguishedNameMatch SYNTAX 1.3.6.1.4.1.1466.115.121.1.12 NO-USER-MODIFICATION USAGE directoryOperation )",
        "( 1.3.6.1.1.16.4 NAME 'entryUUID' EQUALITY UUIDMatch SYNTAX 1.3.6.1.1.16.1 SINGLE-VALUE NO-USER-MODIFICATION USAGE directoryOperation )",
        "( 2.5.18.1 NAME 'createTimestamp' EQUALITY generalizedTimeMatch SYNTAX 1.3.6.1.4.1.1466.115.121.1.24 SINGLE-VALUE NO-USER-MODIFICATION USAGE directoryOperation )",
        "( 2.5.18.2 NAME 'modifyTimestamp' EQUALITY generalizedTimeMatch SYNTAX 1.3.6.1.4.1.1466.115.121.1.24 SINGLE-VALUE NO-USER-MODIFICATION USAGE directoryOperation )"
    ];

    public static LdapEntry Root(string baseDn, bool canStartTls) => new(string.Empty,
    [
        new("objectClass", "top"),
        new("namingContexts", baseDn),
        new("supportedLDAPVersion", "3"),
        new("supportedControl", LdapOids.PagedResults),
        new("supportedExtension", canStartTls ? [LdapOids.StartTls, LdapOids.WhoAmI] : new[] { LdapOids.WhoAmI }),
        new("supportedFeatures", LdapOids.AllOperationalAttributes),
        new("subschemaSubentry", SubschemaDn),
        new("vendorName", "MinApiLib.Ldap.Server")
    ]);

    public static LdapEntry Subschema { get; } = new(SubschemaDn,
    [
        new("objectClass", "top", "subschema"),
        new("cn", "Subschema"),
        new("objectClasses", ObjectClasses),
        new("attributeTypes", AttributeTypes)
    ]);

    private static string Text(string oid, string name)
        => $"( {oid} NAME '{name}' EQUALITY caseIgnoreMatch SUBSTR caseIgnoreSubstringsMatch SYNTAX 1.3.6.1.4.1.1466.115.121.1.15 )";
}
