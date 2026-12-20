// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Protocol;

/// <summary>An extension of a message.</summary>
/// <param name="Oid">Which one.</param>
/// <param name="Critical">Whether the server must refuse the operation if it does not know it.</param>
/// <param name="Value">Its value, or null.</param>
public sealed record LdapControl(string Oid, bool Critical, ReadOnlyMemory<byte>? Value)
{
    /// <summary>The control for paged results.</summary>
    /// <param name="size">How many entries, in a request; an estimate of the total or 0, in a response.</param>
    /// <param name="cookie">Where the last page ended; empty at the start and when there are no more.</param>
    /// <param name="critical">Whether the server must refuse the operation if it does not know the control.</param>
    public static LdapControl PagedResults(int size, ReadOnlySpan<byte> cookie, bool critical = false)
    {
        var writer = new AsnWriter(AsnEncodingRules.BER);
        using (writer.PushSequence())
        {
            writer.WriteInteger(size);
            writer.WriteOctetString(cookie);
        }

        return new LdapControl(LdapOids.PagedResults, critical, writer.Encode());
    }

    /// <summary>Reads the value of a control for paged results.</summary>
    /// <exception cref="LdapException">It is malformed.</exception>
    public (int Size, byte[] Cookie) ReadPagedResults()
    {
        try
        {
            var sequence = new AsnReader(Value ?? default, AsnEncodingRules.BER).ReadSequence();
            return sequence.TryReadInt32(out var size) ? (size, sequence.ReadOctetString()) : throw new AsnContentException();
        }
        catch (AsnContentException ex)
        {
            throw new LdapException(LdapResultCode.ProtocolError, "The control for paged results is malformed.", ex);
        }
    }
}
