// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Sessions;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x6401, LogLevel.Debug, "Response from back-channel logout endpoint: {url} status code: {status}")]
    public static partial void BackChannelLogoutResponse(this ILogger logger, string url, int status);

    [LoggerMessage(0x6402, LogLevel.Warning, "Response from back-channel logout endpoint: {url} status code: {status}")]
    public static partial void BackChannelLogoutResponseFailure(this ILogger logger, string url, int status);

    [LoggerMessage(0x6403, LogLevel.Error, "Exception invoking back-channel logout for url: {url}")]
    public static partial void BackChannelLogoutException(this ILogger logger, Exception exception, string url);

    [LoggerMessage(0x641A, LogLevel.Debug, "Client front-channel logout URLs: {urls}")]
    public static partial void FrontChannelLogoutUrls(this ILogger logger, string urls);

    [LoggerMessage(0x641B, LogLevel.Debug, "No client front-channel logout URLs")]
    public static partial void NoFrontChannelLogoutUrls(this ILogger logger);

    [LoggerMessage(0x641C, LogLevel.Debug, "Client back-channel logout URLs: {urls}")]
    public static partial void BackChannelLogoutUrls(this ILogger logger, string urls);

    [LoggerMessage(0x641D, LogLevel.Debug, "No client back-channel logout URLs")]
    public static partial void NoBackChannelLogoutUrls(this ILogger logger);

    [LoggerMessage(0x642C, LogLevel.Error, "Error decoding client list")]
    public static partial void ClientListDecodeFailed(this ILogger logger, Exception exception);

    [LoggerMessage(0x661A, LogLevel.Debug, "Augmenting SignInContext")]
    public static partial void AugmentingSignInContext(this ILogger logger);

    [LoggerMessage(0x661B, LogLevel.Debug, "Removing amr claim with value: {value}")]
    public static partial void RemovingAmrClaim(this ILogger logger, string value);

    [LoggerMessage(0x661C, LogLevel.Debug, "Adding idp claim with value: {value}")]
    public static partial void AddingIdpClaim(this ILogger logger, string value);

    [LoggerMessage(0x661D, LogLevel.Debug, "Adding amr claim with value: {value}")]
    public static partial void AddingAmrClaim(this ILogger logger, string value);

    [LoggerMessage(0x661E, LogLevel.Debug, "Adding auth_time claim with value: {value}")]
    public static partial void AddingAuthTimeClaim(this ILogger logger, string value);

    [LoggerMessage(0x663F, LogLevel.Error, "Sending back-channel logout notifications for session {sessionId} failed.")]
    public static partial void BackChannelLogoutFailed(this ILogger logger, Exception exception, string? sessionId);

    [LoggerMessage(0x6640, LogLevel.Debug, "Signing out of the cookie scheme; ending the session.")]
    public static partial void ProcessingPostSignOutCleanup(this ILogger logger);

    [LoggerMessage(0x6641, LogLevel.Debug, "Back-channel logout notifications queued for session {sessionId}.")]
    public static partial void BackChannelLogoutQueued(this ILogger logger, string? sessionId);
}
