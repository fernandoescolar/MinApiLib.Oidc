// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.IntegrationTests.Clients.Setup;

public class ExtensionGrantValidator : IExtensionGrantValidator
{
    public Task ValidateAsync(ExtensionGrantValidationContext context)
    {
        var credential = context.Request.Raw.Get("custom_credential");
        var extraClaim = context.Request.Raw.Get("extra_claim");
        var mayAct = context.Request.Raw.Get("may_act");

        if (credential != null)
        {
            if (extraClaim != null)
            {
                context.Result = new GrantValidationResult(
                    subject: "818727",
                    claims: new[] { new Claim("extra_claim", extraClaim) },
                    authenticationMethod: GrantType);
            }
            else if (mayAct != null)
            {
                context.Result = new GrantValidationResult(
                    subject: "818727",
                    claims: new[] { new Claim(JwtClaimTypes.MayAct, mayAct, OidcServerConstants.ClaimValueTypes.Json) },
                    authenticationMethod: GrantType);
            }
            else
            {
                context.Result = new GrantValidationResult(subject: "818727", authenticationMethod: GrantType);
            }
        }
        else
        {
            context.Result = new GrantValidationResult(TokenRequestErrors.InvalidGrant, "invalid_custom_credential");
        }

        return Task.CompletedTask;
    }

    public string GrantType => "custom";
}
