// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Protocol;

/// <summary>What a message asks for or answers (RFC 4511).</summary>
public abstract record LdapOperation
{
    private protected LdapOperation()
    {
    }
}

/// <summary>Authenticates the connection.</summary>
/// <param name="Version">The version of the protocol: 3.</param>
/// <param name="Dn">The entry to authenticate as; empty is anonymous.</param>
/// <param name="Password">The password, or null when the request uses SASL.</param>
public sealed record LdapBindRequest(int Version, string Dn, ReadOnlyMemory<byte>? Password) : LdapOperation;

/// <summary>Answers a bind.</summary>
/// <param name="Result">The result.</param>
public sealed record LdapBindResponse(LdapResult Result) : LdapOperation;

/// <summary>Ends the connection. It has no response.</summary>
public sealed record LdapUnbindRequest : LdapOperation;

/// <summary>Asks for entries.</summary>
/// <param name="BaseDn">Where the search starts.</param>
/// <param name="Scope">Which entries it looks at.</param>
/// <param name="SizeLimit">The most entries to return, or 0.</param>
/// <param name="TimeLimit">The most seconds to take, or 0.</param>
/// <param name="TypesOnly">Whether to return the attributes without their values.</param>
/// <param name="Filter">What the entries must match.</param>
/// <param name="Attributes">The attributes to return.</param>
public sealed record LdapSearchRequest(string BaseDn, LdapScope Scope, int SizeLimit, int TimeLimit, bool TypesOnly, LdapFilter Filter, IReadOnlyList<string> Attributes) : LdapOperation;

/// <summary>One entry of a search.</summary>
/// <param name="Entry">The entry.</param>
public sealed record LdapSearchEntry(LdapEntry Entry) : LdapOperation;

/// <summary>Other servers where the search can go on.</summary>
/// <param name="Uris">Their addresses.</param>
public sealed record LdapSearchReference(IReadOnlyList<string> Uris) : LdapOperation;

/// <summary>The end of a search.</summary>
/// <param name="Result">The result.</param>
public sealed record LdapSearchDone(LdapResult Result) : LdapOperation;

/// <summary>Asks to stop an operation. It has no response.</summary>
/// <param name="MessageId">The number of its request.</param>
public sealed record LdapAbandonRequest(int MessageId) : LdapOperation;

/// <summary>An operation of an extension.</summary>
/// <param name="Oid">Which one.</param>
/// <param name="Value">Its value, or null.</param>
public sealed record LdapExtendedRequest(string Oid, ReadOnlyMemory<byte>? Value = null) : LdapOperation;

/// <summary>Answers an extended operation.</summary>
/// <param name="Result">The result.</param>
/// <param name="Oid">Which one, or null.</param>
/// <param name="Value">Its value, or null.</param>
public sealed record LdapExtendedResponse(LdapResult Result, string? Oid = null, ReadOnlyMemory<byte>? Value = null) : LdapOperation;

/// <summary>A write or a comparison. Its content is not read.</summary>
/// <param name="Kind">Which one.</param>
public sealed record LdapUpdateRequest(LdapUpdateKind Kind) : LdapOperation;

/// <summary>Answers a write or a comparison.</summary>
/// <param name="Kind">Which one.</param>
/// <param name="Result">The result.</param>
public sealed record LdapUpdateResponse(LdapUpdateKind Kind, LdapResult Result) : LdapOperation;
