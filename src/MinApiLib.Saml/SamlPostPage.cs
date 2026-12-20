// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>The page whose form takes a message to its destination: it posts itself, or with a button in a browser without scripts.</summary>
public sealed class SamlPostPage
{
    private const string Script = "document.forms[0].submit()";

    internal SamlPostPage(string destination, string parameter, string message, string? relayState)
    {
        var relay = string.IsNullOrEmpty(relayState) ? string.Empty : $"<input type=\"hidden\" name=\"RelayState\" value=\"{WebUtility.HtmlEncode(relayState)}\">";
        Html = "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>One moment</title></head><body>"
            + $"<form method=\"post\" action=\"{WebUtility.HtmlEncode(destination)}\">"
            + $"<input type=\"hidden\" name=\"{parameter}\" value=\"{message}\">{relay}"
            + "<noscript><button type=\"submit\">Continue</button></noscript></form>"
            + $"<script>{Script}</script></body></html>";
    }

    /// <summary>
    /// The Content-Security-Policy of the page: it only runs its own script. It has no <c>form-action</c>, because a browser
    /// applies it to where the application redirects afterwards too.
    /// </summary>
    public static string ContentSecurityPolicy { get; } =
        $"default-src 'none'; script-src 'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Script)))}'; frame-ancestors 'none'; base-uri 'none'";

    /// <summary>The HTML.</summary>
    public string Html { get; }
}
