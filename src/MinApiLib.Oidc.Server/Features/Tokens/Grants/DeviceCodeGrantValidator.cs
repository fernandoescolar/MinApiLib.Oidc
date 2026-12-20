// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Tokens.Grants;

/// <summary>
/// Validates device code (<c>urn:ietf:params:oauth:grant-type:device_code</c>) token requests.
/// </summary>
internal sealed class DeviceCodeGrantValidator : ITokenRequestGrantValidator
{
    private readonly IDeviceCodeValidator _deviceCodeValidator;

    public DeviceCodeGrantValidator(IDeviceCodeValidator deviceCodeValidator)
    {
        _deviceCodeValidator = deviceCodeValidator;
    }

    public async Task<TokenRequestValidationResult> ValidateAsync(TokenRequestValidationContext context)
    {
        var request = context.Request;

        context.Logger.StartDeviceCodeValidation();

        if (!request.Client.AllowedGrantTypes.ToList().Contains(GrantType.DeviceFlow))
        {
            context.LogError("Client not authorized for device flow");
            return context.Invalid(OidcConstants.TokenErrors.UnauthorizedClient);
        }

        var deviceCode = context.Parameters.Get(OidcConstants.TokenRequest.DeviceCode);
        if (deviceCode.IsMissing())
        {
            context.LogError("Device code is missing");
            return context.Invalid(OidcConstants.TokenErrors.InvalidRequest);
        }

        if (deviceCode.Length > context.Options.InputLengthRestrictions.DeviceCode)
        {
            context.LogError("Device code too long");
            return context.Invalid(OidcConstants.TokenErrors.InvalidGrant);
        }

        var deviceCodeContext = new DeviceCodeValidationContext { DeviceCode = deviceCode, Request = request };
        await _deviceCodeValidator.ValidateAsync(deviceCodeContext);

        if (deviceCodeContext.Result.IsError) return deviceCodeContext.Result;

        context.Logger.AuthorizationCodeValidationSuccess();

        return context.Valid();
    }
}
