// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Stores;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x623C, LogLevel.Trace, "Calling into client configuration validator: {validatorType}")]
    public static partial void CallingClientConfigurationValidator(this ILogger logger, string validatorType);

    [LoggerMessage(0x623D, LogLevel.Debug, "client configuration validation for client {clientId} succeeded.")]
    public static partial void ClientConfigurationValidationSucceeded(this ILogger logger, string clientId);

    [LoggerMessage(0x623E, LogLevel.Error, "Invalid client configuration for client {clientId}: {errorMessage}")]
    public static partial void InvalidClientConfiguration(this ILogger logger, string clientId, string? errorMessage);

    [LoggerMessage(0x623F, LogLevel.Error, "Failed to deserialize JSON from grant store.")]
    public static partial void GrantDeserializationFailed(this ILogger logger, Exception exception);

    [LoggerMessage(0x6240, LogLevel.Debug, "{grantType} grant with value: {key} not found in store.")]
    public static partial void GrantNotFound(this ILogger logger, string grantType, string key);

    [LoggerMessage(0x6241, LogLevel.Error, "Exception reading protected message")]
    public static partial void ProtectedMessageReadFailed(this ILogger logger, Exception exception);

    [LoggerMessage(0x6242, LogLevel.Error, "Exception writing protected message")]
    public static partial void ProtectedMessageWriteFailed(this ILogger logger, Exception exception);
}
