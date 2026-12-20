// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>What every flow page's model carries, besides its own fields.</summary>
public static class FlowPages
{
    public static readonly string Version = typeof(FlowPages).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "dev";

    public static object Product(IdPOptions options) => new { name = options.Name, version = Version };

    public static string LoginUrl(string? returnUrl) => PageRoutes.LoginWithReturnUrl(returnUrl);

    public static IResult RedirectToLogin(string? returnUrl) => Results.Redirect(LoginUrl(returnUrl));

    /// <summary>Where a sign-in with the provider starts; with the token of <see cref="ExternalLink"/>, where its account is linked.</summary>
    public static string ExternalChallengeUrl(string alias, string? returnUrl, string? linkToken = null)
        => $"/external/challenge?scheme={Uri.EscapeDataString(alias)}{(returnUrl == null ? string.Empty : "&returnUrl=" + Uri.EscapeDataString(returnUrl))}{(linkToken == null ? string.Empty : "&mode=link&token=" + Uri.EscapeDataString(linkToken))}";
}
