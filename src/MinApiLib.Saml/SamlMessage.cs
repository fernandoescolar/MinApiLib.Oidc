// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>A message that came through the browser. Until its signature is checked, anybody could have written it.</summary>
public sealed class SamlMessage
{
    private const string RequestParameter = "SAMLRequest";
    private const string ResponseParameter = "SAMLResponse";
    private const string RelayStateParameter = "RelayState";

    /// <summary>The longest relay state, in characters. The specification says 80 bytes, and many applications send more.</summary>
    private const int MaxRelayStateLength = 2048;

    private readonly string? _signedQuery;
    private readonly string? _signatureAlgorithm;
    private readonly byte[]? _signature;

    private SamlMessage(SamlBinding binding, bool isResponse, XmlElement xml, string? relayState, string? signedQuery = null, string? signatureAlgorithm = null, byte[]? signature = null)
    {
        Binding = binding;
        IsResponse = isResponse;
        Xml = xml;
        RelayState = relayState is { Length: > MaxRelayStateLength } ? throw new SamlException("The relay state is too long.") : relayState;
        _signedQuery = signedQuery;
        _signatureAlgorithm = signatureAlgorithm;
        _signature = signature;
    }

    /// <summary>How it came.</summary>
    public SamlBinding Binding { get; }

    /// <summary>Whether it is an answer, instead of a request.</summary>
    public bool IsResponse { get; }

    /// <summary>The XML.</summary>
    public XmlElement Xml { get; }

    /// <summary>What the sender wants back with the answer.</summary>
    public string? RelayState { get; }

    /// <summary>Whether it says that it is signed.</summary>
    public bool IsSigned => _signature != null || SamlSignature.IsSigned(Xml);

    /// <summary>Reads the query of a redirect, as it came: the signature is of the text, not of the values.</summary>
    /// <exception cref="SamlException">It is not a message.</exception>
    public static SamlMessage FromQuery(string? query)
    {
        var values = new Dictionary<string, (string Raw, string Value)>(StringComparer.Ordinal);
        foreach (var pair in (query ?? string.Empty).TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            var name = WebUtility.UrlDecode(separator < 0 ? pair : pair[..separator]);
            if (!values.TryAdd(name, (pair, separator < 0 ? string.Empty : WebUtility.UrlDecode(pair[(separator + 1)..]))))
            {
                throw new SamlException($"{name} comes twice.");
            }
        }

        string? Value(string name) => values.TryGetValue(name, out var value) ? value.Value : null;

        if (Value("SAMLEncoding") is { } encoding && encoding != "urn:oasis:names:tc:SAML:2.0:bindings:URL-Encoding:DEFLATE")
        {
            throw new SamlException("The encoding of the message is not known.");
        }

        var (parameter, isResponse) = Choose(Value(RequestParameter), Value(ResponseParameter));
        var xml = SamlXml.Load(Inflate(Decode(Value(parameter)!))).DocumentElement!;

        if (Value("Signature") is not { } signature)
        {
            return new(SamlBinding.Redirect, isResponse, xml, Value(RelayStateParameter));
        }

        var signed = string.Join('&', new[] { parameter, RelayStateParameter, "SigAlg" }.Where(values.ContainsKey).Select(name => values[name].Raw));
        return new(SamlBinding.Redirect, isResponse, xml, Value(RelayStateParameter), signed, Value("SigAlg"), Decode(signature));
    }

    /// <summary>Reads the fields of a form.</summary>
    /// <exception cref="SamlException">It is not a message.</exception>
    public static SamlMessage FromForm(string? samlRequest, string? samlResponse, string? relayState)
    {
        var (_, isResponse) = Choose(samlRequest, samlResponse);
        var content = Decode((isResponse ? samlResponse : samlRequest)!);
        return new(SamlBinding.Post, isResponse, SamlXml.Load(ReadText(new MemoryStream(content))).DocumentElement!, relayState);
    }

    /// <summary>Whether the whole message is signed by one of the certificates.</summary>
    public bool IsSignedBy(IEnumerable<X509Certificate2> certificates)
    {
        ArgumentNullException.ThrowIfNull(certificates);
        if (_signature == null)
        {
            return SamlSignature.IsValid(Xml, certificates);
        }

        if (SamlAlgorithms.HashOf(_signatureAlgorithm) is not { } hash)
        {
            return false;
        }

        var signed = Encoding.ASCII.GetBytes(_signedQuery!);
        return certificates.Any(certificate =>
        {
            using var key = SamlAlgorithms.PublicKeyOf(certificate);
            return key?.VerifyData(signed, _signature, hash, RSASignaturePadding.Pkcs1) == true;
        });
    }

    private static (string Parameter, bool IsResponse) Choose(string? request, string? response)
        => (string.IsNullOrEmpty(request), string.IsNullOrEmpty(response)) switch
        {
            (false, true) => (RequestParameter, false),
            (true, false) => (ResponseParameter, true),
            _ => throw new SamlException("There is no SAML message.")
        };

    private static byte[] Decode(string value)
    {
        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException ex)
        {
            throw new SamlException("The message is not in Base64.", ex);
        }
    }

    private static string Inflate(byte[] content)
    {
        try
        {
            using var inflated = new DeflateStream(new MemoryStream(content), CompressionMode.Decompress);
            return ReadText(inflated);
        }
        catch (InvalidDataException ex)
        {
            throw new SamlException("The message is not compressed with DEFLATE.", ex);
        }
    }

    // A few bytes can inflate to a lot: it stops at the limit.
    private static string ReadText(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var buffer = new char[4096];
        var text = new StringBuilder();
        int read;
        while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
        {
            text.Append(buffer, 0, read);
            if (text.Length > SamlXml.MaxLength)
            {
                throw new SamlException("The message is too long.");
            }
        }

        return text.ToString();
    }
}
