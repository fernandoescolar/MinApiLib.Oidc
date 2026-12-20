// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Testing;

public sealed record RecordedRequest(HttpMethod Method, Uri Url, string? Authorization, string? DPoP, string? Body)
{
    public string Path => Url.AbsolutePath;

    public string? Form(string name)
    {
        if (Body == null)
        {
            return null;
        }

        foreach (var pair in Body.Split('&'))
        {
            var parts = pair.Split('=', 2);
            if (Uri.UnescapeDataString(parts[0].Replace('+', ' ')) == name)
            {
                return parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Replace('+', ' ')) : string.Empty;
            }
        }

        return null;
    }
}
