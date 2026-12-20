// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>The result of a request.</summary>
/// <param name="Code">One of the first level of <see cref="SamlConstants.StatusCodes"/>.</param>
/// <param name="SubCode">One of the second level.</param>
/// <param name="Message">A text for people.</param>
public sealed record SamlStatus(string Code, string? SubCode = null, string? Message = null)
{
    /// <summary>It went well.</summary>
    public static SamlStatus Success { get; } = new(SamlConstants.StatusCodes.Success);

    /// <summary>Whether it went well.</summary>
    public bool IsSuccess => Code == SamlConstants.StatusCodes.Success;

    internal static SamlStatus Read(XmlElement response)
    {
        var status = response.Child("Status", SamlConstants.Namespaces.Protocol) ?? throw new SamlException("The response has no status.");
        var code = status.Child("StatusCode", SamlConstants.Namespaces.Protocol) ?? throw new SamlException("The response has no status.");
        return new(
            code.Attribute("Value") ?? throw new SamlException("The response has no status."),
            code.Child("StatusCode", SamlConstants.Namespaces.Protocol)?.Attribute("Value"),
            status.Child("StatusMessage", SamlConstants.Namespaces.Protocol)?.InnerText);
    }

    internal void AppendTo(XmlElement response)
    {
        var status = response.Append("samlp", "Status", SamlConstants.Namespaces.Protocol);
        var code = status.Append("samlp", "StatusCode", SamlConstants.Namespaces.Protocol);
        code.SetAttribute("Value", Code);
        if (SubCode != null)
        {
            code.Append("samlp", "StatusCode", SamlConstants.Namespaces.Protocol).SetAttribute("Value", SubCode);
        }

        if (Message != null)
        {
            status.Append("samlp", "StatusMessage", SamlConstants.Namespaces.Protocol, Message);
        }
    }
}
