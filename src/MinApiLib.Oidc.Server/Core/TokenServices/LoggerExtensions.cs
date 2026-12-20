// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.TokenServices;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x5501, LogLevel.Trace, "Start identity token validation")]
    public static partial void StartIdentityTokenValidation(this ILogger logger);

    [LoggerMessage(0x5502, LogLevel.Trace, "JWT too long")]
    public static partial void IdentityTokenJwtTooLong(this ILogger logger);

    [LoggerMessage(0x5503, LogLevel.Trace, "No clientId supplied, can't find id in identity token.")]
    public static partial void NoClientIdSupplied(this ILogger logger);

    [LoggerMessage(0x6012, LogLevel.Error, "Unknown or disabled client: {clientId}.")]
    public static partial void UnknownOrDisabledClient(this ILogger logger, string clientId);

    [LoggerMessage(0x6013, LogLevel.Debug, "Client found: {clientId} / {clientName}")]
    public static partial void ClientFound(this ILogger logger, string clientId, string? clientName);

    [LoggerMessage(0x6014, LogLevel.Debug, "Calling into custom token validator: {type}")]
    public static partial void CallingCustomTokenValidator(this ILogger logger, string type);

    [LoggerMessage(0x6015, LogLevel.Trace, "Start access token validation")]
    public static partial void StartAccessTokenValidation(this ILogger logger);

    [LoggerMessage(0x6016, LogLevel.Error, "JWT too long")]
    public static partial void AccessTokenJwtTooLong(this ILogger logger);

    [LoggerMessage(0x6017, LogLevel.Error, "token handle too long")]
    public static partial void TokenHandleTooLong(this ILogger logger);

    [LoggerMessage(0x6018, LogLevel.Error, "Client deleted or disabled: {clientId}")]
    public static partial void ClientDeletedOrDisabled(this ILogger logger, string clientId);

    [LoggerMessage(0x6019, LogLevel.Error, "User marked as not active: {subject}")]
    public static partial void UserMarkedNotActive(this ILogger logger, string subject);

    [LoggerMessage(0x601A, LogLevel.Information, "JWT token validation error: {exception}")]
    public static partial void JwtTokenExpired(this ILogger logger, Exception ex, string exception);

    [LoggerMessage(0x601B, LogLevel.Error, "JWT token validation error: {exception}")]
    public static partial void JwtTokenValidationFailed(this ILogger logger, Exception ex, string exception);

    [LoggerMessage(0x601C, LogLevel.Error, "Malformed JWT token: {exception}")]
    public static partial void MalformedJwt(this ILogger logger, Exception ex, string exception);

    [LoggerMessage(0x601D, LogLevel.Error, "{message}\n{@logMessage}")]
    public static partial void TokenValidationError(this ILogger logger, string message, object logMessage);

    [LoggerMessage(0x601E, LogLevel.Debug, "Token validation success\n{@logMessage}")]
    public static partial void TokenValidationSuccess(this ILogger logger, object logMessage);

    [LoggerMessage(0x6054, LogLevel.Debug, "Bearer token found in header")]
    public static partial void BearerTokenFoundInHeader(this ILogger logger);

    [LoggerMessage(0x6055, LogLevel.Debug, "Bearer token found in body")]
    public static partial void BearerTokenFoundInBody(this ILogger logger);

    [LoggerMessage(0x6056, LogLevel.Debug, "Bearer token not found")]
    public static partial void BearerTokenNotFound(this ILogger logger);

    [LoggerMessage(0x6057, LogLevel.Trace, "Unexpected header format: {header}")]
    public static partial void UnexpectedAuthorizationHeaderFormat(this ILogger logger, string header);

    [LoggerMessage(0x6249, LogLevel.Critical, "Error creating a JSON valued claim")]
    public static partial void JsonClaimCreationFailed(this ILogger logger, Exception exception);

    [LoggerMessage(0x640D, LogLevel.Debug, "Getting claims for identity token for subject: {subject} and client: {clientId}")]
    public static partial void GettingIdentityTokenClaims(this ILogger logger, string subject, string clientId);

    [LoggerMessage(0x640E, LogLevel.Debug, "In addition to an id_token, an access_token was requested. No claims other than sub are included in the id_token. To obtain more user claims, either use the user info endpoint or set AlwaysIncludeUserClaimsInIdToken on the client configuration.")]
    public static partial void IdTokenUserClaimsOmitted(this ILogger logger);

    [LoggerMessage(0x640F, LogLevel.Debug, "Getting claims for access token for client: {clientId}")]
    public static partial void GettingAccessTokenClaimsForClient(this ILogger logger, string clientId);

    [LoggerMessage(0x6410, LogLevel.Debug, "Client {clientId} is impersonating {impersonatedClientId}")]
    public static partial void ClientImpersonating(this ILogger logger, string clientId, string impersonatedClientId);

    [LoggerMessage(0x6411, LogLevel.Debug, "Getting claims for access token for subject: {subject}")]
    public static partial void GettingAccessTokenClaimsForSubject(this ILogger logger, string subject);

    [LoggerMessage(0x6412, LogLevel.Debug, "Claim types from profile service that were filtered: {claimTypes}")]
    public static partial void ProfileClaimTypesFiltered(this ILogger logger, IEnumerable<string> claimTypes);

    [LoggerMessage(0x6414, LogLevel.Warning, "Certificate {subjectName} has expired on {expiration}")]
    public static partial void CertificateExpired(this ILogger logger, string subjectName, string expiration);

    [LoggerMessage(0x6432, LogLevel.Trace, "Creating identity token")]
    public static partial void CreatingIdentityToken(this ILogger logger);

    [LoggerMessage(0x6433, LogLevel.Trace, "Creating access token")]
    public static partial void CreatingAccessToken(this ILogger logger);

    [LoggerMessage(0x6434, LogLevel.Trace, "Creating JWT access token")]
    public static partial void CreatingJwtAccessToken(this ILogger logger);

    [LoggerMessage(0x6435, LogLevel.Trace, "Creating reference access token")]
    public static partial void CreatingReferenceAccessToken(this ILogger logger);

    [LoggerMessage(0x6436, LogLevel.Trace, "Creating JWT identity token")]
    public static partial void CreatingJwtIdentityToken(this ILogger logger);

    [LoggerMessage(0x6437, LogLevel.Trace, "Start refresh token validation")]
    public static partial void StartRefreshTokenServiceValidation(this ILogger logger);

    [LoggerMessage(0x6438, LogLevel.Warning, "Invalid refresh token")]
    public static partial void InvalidRefreshToken(this ILogger logger);

    [LoggerMessage(0x6439, LogLevel.Warning, "Refresh token has expired.")]
    public static partial void RefreshTokenExpired(this ILogger logger);

    [LoggerMessage(0x643A, LogLevel.Error, "{clientId} tries to refresh token belonging to {tokenClientId}")]
    public static partial void RefreshTokenClientMismatch(this ILogger logger, string clientId, string tokenClientId);

    [LoggerMessage(0x643B, LogLevel.Error, "{clientId} does not have access to offline_access scope anymore")]
    public static partial void OfflineAccessNoLongerAllowed(this ILogger logger, string clientId);

    [LoggerMessage(0x643C, LogLevel.Warning, "Rejecting refresh token because it has been consumed already.")]
    public static partial void RefreshTokenAlreadyConsumed(this ILogger logger);

    [LoggerMessage(0x643D, LogLevel.Error, "{subjectId} has been disabled")]
    public static partial void SubjectDisabled(this ILogger logger, string subjectId);

    [LoggerMessage(0x643E, LogLevel.Warning, "Refresh token reuse detected for subject {subjectId} and client {clientId}. Revoking their refresh tokens.")]
    public static partial void RefreshTokenReuseDetected(this ILogger logger, string? subjectId, string clientId);

    [LoggerMessage(0x643F, LogLevel.Debug, "Creating refresh token")]
    public static partial void CreatingRefreshToken(this ILogger logger);

    [LoggerMessage(0x6440, LogLevel.Debug, "Setting an absolute lifetime: {absoluteLifetime}")]
    public static partial void SettingAbsoluteLifetime(this ILogger logger, int absoluteLifetime);

    [LoggerMessage(0x6441, LogLevel.Warning, "Client {clientId}'s configured SlidingRefreshTokenLifetime of {slidingLifetime} exceeds its AbsoluteRefreshTokenLifetime of {absoluteLifetime}. The refresh_token's sliding lifetime will be capped to the absolute lifetime")]
    public static partial void SlidingLifetimeExceedsAbsoluteLifetime(this ILogger logger, string clientId, int slidingLifetime, int absoluteLifetime);

    [LoggerMessage(0x6442, LogLevel.Debug, "Setting a sliding lifetime: {slidingLifetime}")]
    public static partial void SettingSlidingLifetime(this ILogger logger, int slidingLifetime);

    [LoggerMessage(0x6443, LogLevel.Debug, "Updating refresh token")]
    public static partial void UpdatingRefreshToken(this ILogger logger);

    [LoggerMessage(0x6444, LogLevel.Debug, "Token usage is one-time only. Setting current handle as consumed, and generating new handle")]
    public static partial void OneTimeOnlyTokenUsage(this ILogger logger);

    [LoggerMessage(0x6445, LogLevel.Debug, "Refresh token expiration is sliding - extending lifetime")]
    public static partial void ExtendingSlidingLifetime(this ILogger logger);

    [LoggerMessage(0x6446, LogLevel.Debug, "Current lifetime: {currentLifetime}")]
    public static partial void CurrentLifetime(this ILogger logger, int currentLifetime);

    [LoggerMessage(0x6447, LogLevel.Debug, "New lifetime: {slidingLifetime}")]
    public static partial void NewLifetime(this ILogger logger, int slidingLifetime);

    [LoggerMessage(0x6448, LogLevel.Debug, "New lifetime exceeds absolute lifetime, capping it to {newLifetime}")]
    public static partial void NewLifetimeCapped(this ILogger logger, int newLifetime);

    [LoggerMessage(0x6449, LogLevel.Debug, "Created refresh token in store")]
    public static partial void CreatedRefreshTokenInStore(this ILogger logger);

    [LoggerMessage(0x644A, LogLevel.Debug, "Updated refresh token in store")]
    public static partial void UpdatedRefreshTokenInStore(this ILogger logger);

    [LoggerMessage(0x644B, LogLevel.Debug, "No updates to refresh token done")]
    public static partial void NoRefreshTokenUpdates(this ILogger logger);
}
