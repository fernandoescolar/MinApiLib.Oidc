// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Keys;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x6243, LogLevel.Error, "Could not read signing key file {file}")]
    public static partial void SigningKeyFileReadFailed(this ILogger logger, Exception exception, string file);

    [LoggerMessage(0x642F, LogLevel.Information, "Deleting retired signing key {kid}")]
    public static partial void DeletingRetiredSigningKey(this ILogger logger, string kid);

    [LoggerMessage(0x6430, LogLevel.Information, "Created signing key {kid} for {algorithm}")]
    public static partial void CreatedSigningKey(this ILogger logger, string kid, string algorithm);

    [LoggerMessage(0x644D, LogLevel.Warning, "Rotated the signing keys for {algorithm}: {kid} signs from {from:u}")]
    public static partial void RotatedSigningKeys(this ILogger logger, string algorithm, string kid, DateTime from);

    [LoggerMessage(0x644E, LogLevel.Warning, "Revoked signing key {kid}")]
    public static partial void RevokedSigningKey(this ILogger logger, string kid);

    [LoggerMessage(0x6431, LogLevel.Error, "Could not load signing key {kid}. Check that all instances share data protection keys.")]
    public static partial void SigningKeyLoadFailed(this ILogger logger, Exception exception, string kid);
}
