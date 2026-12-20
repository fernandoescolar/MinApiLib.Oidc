// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Interaction;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x6406, LogLevel.Trace, "Error context loaded")]
    public static partial void ErrorContextLoaded(this ILogger logger);

    [LoggerMessage(0x6407, LogLevel.Trace, "No error context found")]
    public static partial void NoErrorContextFound(this ILogger logger);

    [LoggerMessage(0x6408, LogLevel.Trace, "IsValidReturnUrl true")]
    public static partial void IsValidReturnUrlTrue(this ILogger logger);

    [LoggerMessage(0x6409, LogLevel.Trace, "IsValidReturnUrl false")]
    public static partial void IsValidReturnUrlFalse(this ILogger logger);

    [LoggerMessage(0x640C, LogLevel.Error, "Failed processing results from grant store.")]
    public static partial void GrantStoreProcessingFailed(this ILogger logger, Exception exception);

    [LoggerMessage(0x641E, LogLevel.Debug, "Client is configured to not require consent, no consent is required")]
    public static partial void ClientDoesNotRequireConsent(this ILogger logger);

    [LoggerMessage(0x641F, LogLevel.Debug, "No scopes being requested, no consent is required")]
    public static partial void NoScopesRequestedNoConsentRequired(this ILogger logger);

    [LoggerMessage(0x6420, LogLevel.Debug, "Client is configured to not allow remembering consent, consent is required")]
    public static partial void ClientDoesNotAllowRememberConsent(this ILogger logger);

    [LoggerMessage(0x6421, LogLevel.Debug, "Scopes contains parameterized values, consent is required")]
    public static partial void ParameterizedScopesConsentRequired(this ILogger logger);

    [LoggerMessage(0x6422, LogLevel.Debug, "Scopes contains offline_access, consent is required")]
    public static partial void OfflineAccessConsentRequired(this ILogger logger);

    [LoggerMessage(0x6423, LogLevel.Debug, "Found no prior consent from consent store, consent is required")]
    public static partial void NoPriorConsentFound(this ILogger logger);

    [LoggerMessage(0x6424, LogLevel.Debug, "Consent found in consent store is expired, consent is required")]
    public static partial void StoredConsentExpired(this ILogger logger);

    [LoggerMessage(0x6425, LogLevel.Debug, "Consent found in consent store is different than current request, consent is required")]
    public static partial void StoredConsentDifferent(this ILogger logger);

    [LoggerMessage(0x6426, LogLevel.Debug, "Consent found in consent store is same as current request, consent is not required")]
    public static partial void StoredConsentSame(this ILogger logger);

    [LoggerMessage(0x6427, LogLevel.Debug, "Consent found in consent store has no scopes, consent is required")]
    public static partial void StoredConsentHasNoScopes(this ILogger logger);

    [LoggerMessage(0x6428, LogLevel.Debug, "Client allows remembering consent, and consent given. Updating consent store for subject: {subject}")]
    public static partial void UpdatingConsentStore(this ILogger logger, string subject);

    [LoggerMessage(0x6429, LogLevel.Debug, "Client allows remembering consent, and no scopes provided. Removing consent from consent store for subject: {subject}")]
    public static partial void RemovingConsentFromStore(this ILogger logger, string subject);

    [LoggerMessage(0x642A, LogLevel.Warning, "Too many failed user code attempts. Rejecting user code lookups until the window expires.")]
    public static partial void TooManyFailedUserCodeAttempts(this ILogger logger);

    [LoggerMessage(0x642B, LogLevel.Error, "{ErrorDescription}")]
    public static partial void DeviceFlowInteractionError(this ILogger logger, string errorDescription);

    [LoggerMessage(0x644C, LogLevel.Information, "User {subjectId} denied the device authorization of client {clientId}")]
    public static partial void DeviceFlowAuthorizationDenied(this ILogger logger, string subjectId, string clientId);

    [LoggerMessage(0x624A, LogLevel.Trace, "Protecting message: {json}")]
    public static partial void ProtectingMessage(this ILogger logger, string json);

    [LoggerMessage(0x624B, LogLevel.Error, "Error unprotecting message cookie")]
    public static partial void MessageCookieUnprotectFailed(this ILogger logger, Exception exception);

    [LoggerMessage(0x624C, LogLevel.Debug, "Unable to unprotect cookie {cookieName}")]
    public static partial void CookieUnprotectFailed(this ILogger logger, Exception exception, string cookieName);

    [LoggerMessage(0x624D, LogLevel.Trace, "Purging stale cookie: {cookieName}")]
    public static partial void PurgingStaleCookie(this ILogger logger, string cookieName);
}
