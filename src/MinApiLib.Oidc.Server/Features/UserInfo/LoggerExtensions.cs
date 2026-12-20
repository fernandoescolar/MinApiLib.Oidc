// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.UserInfo;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x2F57, LogLevel.Debug, "Start userinfo request")]
    public static partial void StartUserInfoRequest(this ILogger logger);

    [LoggerMessage(0x2F58, LogLevel.Trace, "Calling into userinfo request validator: {type}")]
    public static partial void CallingIntoUserInfoRequestValidator(this ILogger logger, string? type);

    [LoggerMessage(0x2F59, LogLevel.Trace, "Calling into userinfo response generator: {type}")]
    public static partial void CallingIntoUserInfoResponseGenerator(this ILogger logger, string? type);

    [LoggerMessage(0x2F60, LogLevel.Debug, "End userinfo request")]
    public static partial void EndUserInfoRequest(this ILogger logger);

    [LoggerMessage(0x2F61, LogLevel.Error, "No access token found.")]
    public static partial void NoAccessTokenFound(this ILogger logger);

    [LoggerMessage(0x605B, LogLevel.Error, "Token contains no sub claim")]
    public static partial void UserInfoNoSubClaim(this ILogger logger);

    [LoggerMessage(0x605C, LogLevel.Error, "User is not active: {sub}")]
    public static partial void UserInfoUserNotActive(this ILogger logger, string sub);

    [LoggerMessage(0x624F, LogLevel.Information, "Userinfo request rejected: {reason}")]
    public static partial void UserInfoRequestRejected(this ILogger logger, string reason);

    [LoggerMessage(0x6610, LogLevel.Debug, "Creating userinfo response")]
    public static partial void CreatingUserInfoResponse(this ILogger logger);

    [LoggerMessage(0x6611, LogLevel.Debug, "Requested claim types: {claimTypes}")]
    public static partial void RequestedClaimTypes(this ILogger logger, string claimTypes);

    [LoggerMessage(0x6612, LogLevel.Information, "Profile service returned no claims (null)")]
    public static partial void ProfileServiceReturnedNoClaims(this ILogger logger);

    [LoggerMessage(0x6613, LogLevel.Information, "Profile service returned the following claim types: {types}")]
    public static partial void ProfileServiceReturnedClaimTypes(this ILogger logger, string types);

    [LoggerMessage(0x6614, LogLevel.Error, "Profile service returned incorrect subject value: {sub}")]
    public static partial void ProfileServiceReturnedIncorrectSubject(this ILogger logger, Claim sub);

    [LoggerMessage(0x6615, LogLevel.Debug, "Scopes in access token: {scopes}")]
    public static partial void ScopesInAccessToken(this ILogger logger, string scopes);
}
