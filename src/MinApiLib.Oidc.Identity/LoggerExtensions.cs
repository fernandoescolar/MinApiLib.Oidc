// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// The messages the ASP.NET Core Identity integration logs.
/// </summary>
internal static partial class LoggerExtensions
{
    [LoggerMessage(0x7200, LogLevel.Warning, "Profile requested for unknown user {subject}")]
    public static partial void ProfileOfUnknownUser(this ILogger logger, string subject);

    [LoggerMessage(0x7201, LogLevel.Information, "Session of user {subject} rejected: the user is gone, not active, or has a new security stamp")]
    public static partial void SessionRejected(this ILogger logger, string subject);
}
