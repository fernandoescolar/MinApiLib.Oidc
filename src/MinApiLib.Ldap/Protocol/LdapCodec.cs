// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Protocol;

/// <summary>Reads and writes the messages, in BER.</summary>
public static class LdapCodec
{
    private const int MaxFilterDepth = 50;

    /// <summary>The bytes of a message.</summary>
    /// <param name="message">The message.</param>
    public static byte[] Encode(LdapMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var writer = new AsnWriter(AsnEncodingRules.BER);
        using (writer.PushSequence())
        {
            writer.WriteInteger(message.Id);
            WriteOperation(writer, message.Operation);
            if (message.Controls.Count > 0)
            {
                using (writer.PushSequence(Context(0, constructed: true)))
                {
                    foreach (var control in message.Controls)
                    {
                        WriteControl(writer, control);
                    }
                }
            }
        }

        return writer.Encode();
    }

    /// <summary>Reads a message.</summary>
    /// <param name="data">Its bytes, all of them.</param>
    /// <exception cref="LdapException">It is malformed (<see cref="LdapResultCode.ProtocolError"/>).</exception>
    public static LdapMessage Decode(ReadOnlyMemory<byte> data)
    {
        try
        {
            var message = new AsnReader(data, AsnEncodingRules.BER).ReadSequence();
            var id = ReadInt(message);
            var operation = ReadOperation(message);
            var controls = new List<LdapControl>();
            if (message.HasData && message.PeekTag().HasSameClassAndValue(Context(0)))
            {
                var sequence = message.ReadSequence(Context(0, constructed: true));
                while (sequence.HasData)
                {
                    controls.Add(ReadControl(sequence));
                }
            }

            return new LdapMessage(id, operation, controls);
        }
        catch (Exception ex) when (ex is AsnContentException or ArgumentException or DecoderFallbackException)
        {
            throw Malformed("The message is malformed.", ex);
        }
    }

    /// <summary>Takes the next message from what has been received; false when it has not all arrived.</summary>
    /// <param name="buffer">What has been received. The message is taken from it.</param>
    /// <param name="maxLength">The longest message to accept.</param>
    /// <param name="message">The bytes of the message.</param>
    /// <exception cref="LdapException">It is not a message, or it is too long.</exception>
    public static bool TryTake(ref ReadOnlySequence<byte> buffer, int maxLength, out ReadOnlyMemory<byte> message)
    {
        message = default;
        Span<byte> header = stackalloc byte[6];
        var available = (int)Math.Min(buffer.Length, header.Length);
        buffer.Slice(0, available).CopyTo(header);
        if (available >= 1 && header[0] != 0x30)
        {
            throw Malformed("What was received is not an LDAP message.");
        }

        if (available < 2)
        {
            return false;
        }

        long length = header[1];
        var prefix = 2;
        if (length >= 0x80)
        {
            var bytes = (int)length - 0x80;
            if (bytes is 0 or > 4)
            {
                throw Malformed("The length of the message is malformed.");
            }

            prefix += bytes;
            if (available < prefix)
            {
                return false;
            }

            length = 0;
            foreach (var b in header[2..prefix])
            {
                length = (length << 8) | b;
            }
        }

        var total = prefix + length;
        if (total > maxLength)
        {
            throw Malformed("The message is too long.");
        }

        if (buffer.Length < total)
        {
            return false;
        }

        message = buffer.Slice(0, total).ToArray();
        buffer = buffer.Slice(total);
        return true;
    }

    private static void WriteOperation(AsnWriter writer, LdapOperation operation)
    {
        switch (operation)
        {
            case LdapBindRequest bind:
                using (writer.PushSequence(Application(0)))
                {
                    writer.WriteInteger(bind.Version);
                    WriteText(writer, bind.Dn);
                    writer.WriteOctetString((bind.Password ?? default).Span, Context(0));
                }

                break;

            case LdapBindResponse bind:
                WriteResult(writer, 1, bind.Result);
                break;

            case LdapUnbindRequest:
                writer.WriteNull(Application(2, constructed: false));
                break;

            case LdapSearchRequest search:
                using (writer.PushSequence(Application(3)))
                {
                    WriteText(writer, search.BaseDn);
                    writer.WriteEnumeratedValue(search.Scope);
                    writer.WriteEnumeratedValue(Dereference.Never);
                    writer.WriteInteger(search.SizeLimit);
                    writer.WriteInteger(search.TimeLimit);
                    writer.WriteBoolean(search.TypesOnly);
                    WriteFilter(writer, search.Filter);
                    WriteTexts(writer, search.Attributes);
                }

                break;

            case LdapSearchEntry entry:
                using (writer.PushSequence(Application(4)))
                {
                    WriteText(writer, entry.Entry.Dn);
                    using (writer.PushSequence())
                    {
                        foreach (var attribute in entry.Entry.Attributes)
                        {
                            WriteAttribute(writer, attribute);
                        }
                    }
                }

                break;

            case LdapSearchDone done:
                WriteResult(writer, 5, done.Result);
                break;

            case LdapSearchReference reference:
                WriteTexts(writer, reference.Uris, Application(19));
                break;

            case LdapUpdateRequest update:
                // Only the server reads them, and it does not look inside.
                using (writer.PushSequence(Application((int)update.Kind)))
                {
                }

                break;

            case LdapUpdateResponse update:
                WriteResult(writer, (int)update.Kind + 1, update.Result);
                break;

            case LdapAbandonRequest abandon:
                writer.WriteInteger(abandon.MessageId, Application(16, constructed: false));
                break;

            case LdapExtendedRequest extended:
                using (writer.PushSequence(Application(23)))
                {
                    WriteText(writer, extended.Oid, Context(0));
                    if (extended.Value is { } value)
                    {
                        writer.WriteOctetString(value.Span, Context(1));
                    }
                }

                break;

            case LdapExtendedResponse extended:
                WriteResult(writer, 24, extended.Result, () =>
                {
                    if (extended.Oid != null)
                    {
                        WriteText(writer, extended.Oid, Context(10));
                    }

                    if (extended.Value is { } value)
                    {
                        writer.WriteOctetString(value.Span, Context(11));
                    }
                });
                break;

            default:
                throw new ArgumentException($"{operation.GetType().Name} cannot be written.", nameof(operation));
        }
    }

    private static LdapOperation ReadOperation(AsnReader message)
    {
        var tag = message.PeekTag();
        if (tag.TagClass != TagClass.Application)
        {
            throw Malformed("The message has no operation.");
        }

        switch (tag.TagValue)
        {
            case 0:
                return ReadBind(message.ReadSequence(tag));
            case 1:
                return new LdapBindResponse(ReadResult(message.ReadSequence(tag)));
            case 2:
                message.ReadEncodedValue();
                return new LdapUnbindRequest();
            case 3:
                return ReadSearch(message.ReadSequence(tag));
            case 4:
                return ReadEntry(message.ReadSequence(tag));
            case 5:
                return new LdapSearchDone(ReadResult(message.ReadSequence(tag)));
            case 16:
                return new LdapAbandonRequest(message.TryReadInt32(out var id, tag) ? id : throw Malformed("The number of the message is malformed."));
            case 19:
                return new LdapSearchReference(ReadTexts(message.ReadSequence(tag)));
            case 23:
                var request = message.ReadSequence(tag);
                return new LdapExtendedRequest(ReadText(request, Context(0)), ReadOptionalBytes(request, Context(1)));
            case 24:
                var response = message.ReadSequence(tag);
                var result = ReadResult(response);
                var name = ReadOptionalBytes(response, Context(10));
                return new LdapExtendedResponse(result, name == null ? null : Encoding.UTF8.GetString(name.Value.Span), ReadOptionalBytes(response, Context(11)));
            case 7 or 9 or 11 or 13 or 15:
                return new LdapUpdateResponse((LdapUpdateKind)(tag.TagValue - 1), ReadResult(message.ReadSequence(tag)));
            case 6 or 8 or 10 or 12 or 14:
                message.ReadEncodedValue();
                return new LdapUpdateRequest((LdapUpdateKind)tag.TagValue);
            default:
                throw Malformed($"The operation {tag.TagValue} is not known.");
        }
    }

    private static LdapBindRequest ReadBind(AsnReader bind)
    {
        var version = ReadInt(bind);
        var dn = ReadText(bind);
        // [0] is a simple password; [3] is SASL, which nobody here supports.
        return new LdapBindRequest(version, dn, ReadOptionalBytes(bind, Context(0)));
    }

    private static LdapSearchRequest ReadSearch(AsnReader search)
    {
        var baseDn = ReadText(search);
        var scope = search.ReadEnumeratedValue<LdapScope>();
        search.ReadEnumeratedValue<Dereference>();
        var sizeLimit = ReadInt(search);
        var timeLimit = ReadInt(search);
        var typesOnly = search.ReadBoolean();
        var filter = ReadFilter(search, 0);
        return Enum.IsDefined(scope) && sizeLimit >= 0 && timeLimit >= 0
            ? new LdapSearchRequest(baseDn, scope, sizeLimit, timeLimit, typesOnly, filter, ReadTexts(search.ReadSequence()))
            : throw Malformed("The search is malformed.");
    }

    private static LdapSearchEntry ReadEntry(AsnReader entry)
    {
        var dn = ReadText(entry);
        var attributes = new List<LdapAttribute>();
        var list = entry.ReadSequence();
        while (list.HasData)
        {
            var attribute = list.ReadSequence();
            var name = ReadText(attribute);
            var values = new List<ReadOnlyMemory<byte>>();
            var set = attribute.ReadSetOf(skipSortOrderValidation: true);
            while (set.HasData)
            {
                values.Add(set.ReadOctetString());
            }

            attributes.Add(new LdapAttribute(name, values));
        }

        return new LdapSearchEntry(new LdapEntry(dn, attributes));
    }

    private static void WriteAttribute(AsnWriter writer, LdapAttribute attribute)
    {
        using (writer.PushSequence())
        {
            WriteText(writer, attribute.Name);
            using (writer.PushSetOf())
            {
                foreach (var value in attribute.Values)
                {
                    writer.WriteOctetString(value.Span);
                }
            }
        }
    }

    private static void WriteResult(AsnWriter writer, int tag, LdapResult result, Action? more = null)
    {
        using (writer.PushSequence(Application(tag)))
        {
            writer.WriteEnumeratedValue(result.Code);
            WriteText(writer, result.MatchedDn);
            WriteText(writer, result.Message);
            more?.Invoke();
        }
    }

    private static LdapResult ReadResult(AsnReader result)
    {
        var read = new LdapResult(result.ReadEnumeratedValue<LdapResultCode>(), ReadText(result), ReadText(result));
        if (result.HasData && result.PeekTag().HasSameClassAndValue(Context(3)))
        {
            // The referrals: they are not followed.
            result.ReadEncodedValue();
        }

        return read;
    }

    private static void WriteControl(AsnWriter writer, LdapControl control)
    {
        using (writer.PushSequence())
        {
            WriteText(writer, control.Oid);
            if (control.Critical)
            {
                writer.WriteBoolean(true);
            }

            if (control.Value is { } value)
            {
                writer.WriteOctetString(value.Span);
            }
        }
    }

    private static LdapControl ReadControl(AsnReader sequence)
    {
        var control = sequence.ReadSequence();
        var oid = ReadText(control);
        var critical = control.HasData && control.PeekTag().HasSameClassAndValue(Asn1Tag.Boolean) && control.ReadBoolean();
        return new LdapControl(oid, critical, control.HasData ? control.ReadOctetString() : (ReadOnlyMemory<byte>?)null);
    }

    private static void WriteFilter(AsnWriter writer, LdapFilter filter)
    {
        switch (filter)
        {
            case LdapAndFilter and:
                WriteFilters(writer, 0, and.Items);
                break;
            case LdapOrFilter or:
                WriteFilters(writer, 1, or.Items);
                break;
            case LdapNotFilter not:
                WriteFilters(writer, 2, [not.Item]);
                break;
            case LdapEqualFilter equal:
                WriteComparison(writer, 3, equal.Attribute, equal.Value);
                break;
            case LdapSubstringsFilter substrings:
                using (writer.PushSequence(Context(4, constructed: true)))
                {
                    WriteText(writer, substrings.Attribute);
                    using (writer.PushSequence())
                    {
                        if (substrings.Initial is { } initial)
                        {
                            writer.WriteOctetString(initial.Span, Context(0));
                        }

                        foreach (var part in substrings.Middle)
                        {
                            writer.WriteOctetString(part.Span, Context(1));
                        }

                        if (substrings.Final is { } final)
                        {
                            writer.WriteOctetString(final.Span, Context(2));
                        }
                    }
                }

                break;
            case LdapGreaterOrEqualFilter greater:
                WriteComparison(writer, 5, greater.Attribute, greater.Value);
                break;
            case LdapLessOrEqualFilter less:
                WriteComparison(writer, 6, less.Attribute, less.Value);
                break;
            case LdapPresentFilter present:
                WriteText(writer, present.Attribute, Context(7));
                break;
            case LdapApproximateFilter approximate:
                WriteComparison(writer, 8, approximate.Attribute, approximate.Value);
                break;
            case LdapExtensibleFilter extensible:
                using (writer.PushSequence(Context(9, constructed: true)))
                {
                    if (extensible.MatchingRule != null)
                    {
                        WriteText(writer, extensible.MatchingRule, Context(1));
                    }

                    if (extensible.Attribute != null)
                    {
                        WriteText(writer, extensible.Attribute, Context(2));
                    }

                    writer.WriteOctetString(extensible.Value.Span, Context(3));
                    if (extensible.DnAttributes)
                    {
                        writer.WriteBoolean(true, Context(4));
                    }
                }

                break;
            default:
                throw new ArgumentException($"{filter.GetType().Name} cannot be written.", nameof(filter));
        }
    }

    private static void WriteFilters(AsnWriter writer, int tag, IReadOnlyList<LdapFilter> items)
    {
        // A set, or in a negation one filter: the bytes are the same, and nothing sorts them in BER.
        using (writer.PushSequence(Context(tag, constructed: true)))
        {
            foreach (var item in items)
            {
                WriteFilter(writer, item);
            }
        }
    }

    private static void WriteComparison(AsnWriter writer, int tag, string attribute, ReadOnlyMemory<byte> value)
    {
        using (writer.PushSequence(Context(tag, constructed: true)))
        {
            WriteText(writer, attribute);
            writer.WriteOctetString(value.Span);
        }
    }

    private static LdapFilter ReadFilter(AsnReader reader, int depth)
    {
        if (depth > MaxFilterDepth)
        {
            throw Malformed("The filter has too many levels.");
        }

        var tag = reader.PeekTag();
        if (tag.TagClass != TagClass.ContextSpecific)
        {
            throw Malformed("The filter is malformed.");
        }

        if (tag.TagValue == 7)
        {
            return new LdapPresentFilter(ReadText(reader, tag));
        }

        var content = reader.ReadSequence(tag);
        switch (tag.TagValue)
        {
            case 0:
                return new LdapAndFilter(ReadFilters(content, depth));
            case 1:
                return new LdapOrFilter(ReadFilters(content, depth));
            case 2:
                return new LdapNotFilter(ReadFilter(content, depth + 1));
            case 3:
                return new LdapEqualFilter(ReadText(content), content.ReadOctetString());
            case 4:
                return ReadSubstrings(content);
            case 5:
                return new LdapGreaterOrEqualFilter(ReadText(content), content.ReadOctetString());
            case 6:
                return new LdapLessOrEqualFilter(ReadText(content), content.ReadOctetString());
            case 8:
                return new LdapApproximateFilter(ReadText(content), content.ReadOctetString());
            case 9:
                var rule = ReadOptionalBytes(content, Context(1));
                var attribute = ReadOptionalBytes(content, Context(2));
                var value = content.ReadOctetString(Context(3));
                var dn = content.HasData && content.ReadBoolean(Context(4));
                return new LdapExtensibleFilter(rule == null ? null : Encoding.UTF8.GetString(rule.Value.Span), attribute == null ? null : Encoding.UTF8.GetString(attribute.Value.Span), value, dn);
            default:
                throw Malformed("The filter is malformed.");
        }
    }

    private static List<LdapFilter> ReadFilters(AsnReader content, int depth)
    {
        var items = new List<LdapFilter>();
        while (content.HasData)
        {
            items.Add(ReadFilter(content, depth + 1));
        }

        return items;
    }

    private static LdapSubstringsFilter ReadSubstrings(AsnReader content)
    {
        var attribute = ReadText(content);
        ReadOnlyMemory<byte>? initial = null;
        ReadOnlyMemory<byte>? final = null;
        var middle = new List<ReadOnlyMemory<byte>>();
        var parts = content.ReadSequence();
        while (parts.HasData)
        {
            var tag = parts.PeekTag();
            var value = parts.ReadOctetString(tag);
            switch (tag.TagValue)
            {
                case 0:
                    initial = value;
                    break;
                case 1:
                    middle.Add(value);
                    break;
                case 2:
                    final = value;
                    break;
                default:
                    throw Malformed("The filter is malformed.");
            }
        }

        return new LdapSubstringsFilter(attribute, initial, middle, final);
    }

    private static void WriteTexts(AsnWriter writer, IReadOnlyList<string> texts, Asn1Tag? tag = null)
    {
        using (writer.PushSequence(tag))
        {
            foreach (var text in texts)
            {
                WriteText(writer, text);
            }
        }
    }

    private static List<string> ReadTexts(AsnReader sequence)
    {
        var texts = new List<string>();
        while (sequence.HasData)
        {
            texts.Add(ReadText(sequence));
        }

        return texts;
    }

    private static void WriteText(AsnWriter writer, string text, Asn1Tag? tag = null) => writer.WriteOctetString(Encoding.UTF8.GetBytes(text), tag);

    private static string ReadText(AsnReader reader, Asn1Tag? tag = null) => Encoding.UTF8.GetString(reader.ReadOctetString(tag));

    // The null has its type because, without it, it would convert to an array and then to an empty value.
    private static ReadOnlyMemory<byte>? ReadOptionalBytes(AsnReader reader, Asn1Tag tag)
        => reader.HasData && reader.PeekTag().HasSameClassAndValue(tag) ? reader.ReadOctetString(tag) : (ReadOnlyMemory<byte>?)null;

    private static int ReadInt(AsnReader reader) => reader.TryReadInt32(out var value) ? value : throw Malformed("A number is too big.");

    private static Asn1Tag Application(int tag, bool constructed = true) => new(TagClass.Application, tag, constructed);

    private static Asn1Tag Context(int tag, bool constructed = false) => new(TagClass.ContextSpecific, tag, constructed);

    private static LdapException Malformed(string message, Exception? innerException = null) => new(LdapResultCode.ProtocolError, message, innerException);

    private enum Dereference
    {
        Never = 0,
        InSearching = 1,
        FindingBase = 2,
        Always = 3
    }
}
