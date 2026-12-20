// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>The messages of the server.</summary>
internal static partial class LoggerExtensions
{
    [LoggerMessage(1, LogLevel.Information, "LDAP server listening on {Address} (TLS from the start: {Tls})")]
    public static partial void Listening(this ILogger logger, EndPoint address, bool tls);

    [LoggerMessage(2, LogLevel.Warning, "The LDAP server accepts passwords in connections that are not encrypted")]
    public static partial void PasswordsInClear(this ILogger logger);

    [LoggerMessage(3, LogLevel.Warning, "Connection of {RemoteAddress} refused: there are {Count} already")]
    public static partial void TooManyConnections(this ILogger logger, EndPoint? remoteAddress, int count);

    [LoggerMessage(4, LogLevel.Information, "{RemoteAddress} could not bind as {Dn}: {Result}")]
    public static partial void BindRefused(this ILogger logger, IPAddress? remoteAddress, string dn, LdapResultCode result);

    [LoggerMessage(5, LogLevel.Debug, "Connection of {RemoteAddress} ended: {Reason}")]
    public static partial void ConnectionEnded(this ILogger logger, EndPoint? remoteAddress, string reason);

    [LoggerMessage(6, LogLevel.Error, "An LDAP request failed")]
    public static partial void RequestFailed(this ILogger logger, Exception exception);

    [LoggerMessage(7, LogLevel.Error, "The LDAP server stopped accepting connections on {Address}")]
    public static partial void AcceptFailed(this ILogger logger, Exception exception, EndPoint address);
}
