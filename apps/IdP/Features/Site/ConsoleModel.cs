// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

public static class ConsoleModel
{
    public static async Task<object> ForAsync(HttpContext http, IAntiforgery antiforgery, IdPOptions options, IIssuerNameService issuer)
    {
        var user = http.User;
        return new
        {
            user = new
            {
                id = user.GetSubjectId(),
                userName = user.FindFirst(JwtClaimTypes.PreferredUserName)?.Value,
                name = user.FindFirst(JwtClaimTypes.Name)?.Value,
                email = user.FindFirst(JwtClaimTypes.Email)?.Value,
                isAdmin = await http.RequestServices.GetRequiredService<AdminAccess>().IsAdminAsync(user, http.RequestAborted),
                idp = user.FindFirst(JwtClaimTypes.IdentityProvider)?.Value,
                amr = user.FindAll(JwtClaimTypes.AuthenticationMethod).Select(c => c.Value),
                acr = user.FindFirst(JwtClaimTypes.AuthenticationContextClassReference)?.Value
            },
            antiforgery = AntiforgeryModel.For(http, antiforgery),
            product = new { name = options.Name, version = FlowPages.Version, issuer = await issuer.GetCurrentAsync(), registrationEnabled = options.Registration.Enabled }
        };
    }
}
