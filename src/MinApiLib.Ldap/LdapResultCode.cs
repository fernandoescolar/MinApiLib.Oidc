// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>The result of an operation (RFC 4511, appendix A), and the failures the client detects itself (from 81 on).</summary>
public enum LdapResultCode
{
    /// <summary>The operation was done.</summary>
    Success = 0,
    /// <summary>The server could not do it in its state.</summary>
    OperationsError = 1,
    /// <summary>A message is malformed or out of place.</summary>
    ProtocolError = 2,
    /// <summary>The search took too long.</summary>
    TimeLimitExceeded = 3,
    /// <summary>The search found more entries than it may return.</summary>
    SizeLimitExceeded = 4,
    /// <summary>The comparison is false.</summary>
    CompareFalse = 5,
    /// <summary>The comparison is true.</summary>
    CompareTrue = 6,
    /// <summary>The server does not support that way to authenticate.</summary>
    AuthMethodNotSupported = 7,
    /// <summary>The operation needs a stronger authentication, or an encrypted connection.</summary>
    StrongerAuthRequired = 8,
    /// <summary>The entry is in another server.</summary>
    Referral = 10,
    /// <summary>An administrative limit was exceeded.</summary>
    AdminLimitExceeded = 11,
    /// <summary>A critical control is not supported.</summary>
    UnavailableCriticalExtension = 12,
    /// <summary>The operation needs an encrypted connection.</summary>
    ConfidentialityRequired = 13,
    /// <summary>The entry does not have that attribute.</summary>
    NoSuchAttribute = 16,
    /// <summary>The attribute does not exist in the schema.</summary>
    UndefinedAttributeType = 17,
    /// <summary>There is no entry with that name.</summary>
    NoSuchObject = 32,
    /// <summary>The distinguished name is malformed.</summary>
    InvalidDNSyntax = 34,
    /// <summary>The entry cannot authenticate, for example because it has no password.</summary>
    InappropriateAuthentication = 48,
    /// <summary>The name or the password is wrong.</summary>
    InvalidCredentials = 49,
    /// <summary>The caller may not do it.</summary>
    InsufficientAccessRights = 50,
    /// <summary>The server is too busy.</summary>
    Busy = 51,
    /// <summary>The server is shutting down or cannot answer.</summary>
    Unavailable = 52,
    /// <summary>The server does not do that, for example a write in a read-only server.</summary>
    UnwillingToPerform = 53,
    /// <summary>Another error.</summary>
    Other = 80,
    /// <summary>The server could not be reached, or the connection was lost.</summary>
    ServerDown = 81,
    /// <summary>The server did not answer in time.</summary>
    Timeout = 85
}
