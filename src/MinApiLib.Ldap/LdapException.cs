// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>An operation failed: the server refused it, it could not be reached, or it sent something that is not LDAP.</summary>
public sealed class LdapException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="resultCode">What happened.</param>
    /// <param name="message">The message of the server, or one of the client.</param>
    /// <param name="innerException">The cause, when there is one.</param>
    public LdapException(LdapResultCode resultCode, string? message = null, Exception? innerException = null)
        : base(string.IsNullOrEmpty(message) ? $"LDAP error: {resultCode}." : $"LDAP error: {resultCode}. {message}", innerException)
        => ResultCode = resultCode;

    /// <summary>What happened.</summary>
    public LdapResultCode ResultCode { get; }
}
