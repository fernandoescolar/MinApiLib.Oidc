// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>The device code page, and the user codes as the user types them.</summary>
public static class DeviceView
{
    public static string Normalize(string userCode) => userCode.Replace("-", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();

    public static IResult RenderCodeForm(FlowPageRenderer pages, HttpContext http, string? error)
        => pages.Render(http, "device", "Connect a device", new { error });
}
