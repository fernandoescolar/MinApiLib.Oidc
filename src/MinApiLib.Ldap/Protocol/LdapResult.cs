// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Protocol;

/// <summary>How an operation ended.</summary>
/// <param name="Code">What happened.</param>
/// <param name="MatchedDn">The nearest entry that exists, for some errors.</param>
/// <param name="Message">A text for people.</param>
public sealed record LdapResult(LdapResultCode Code, string MatchedDn = "", string Message = "")
{
    /// <summary>It was done.</summary>
    public static LdapResult Success { get; } = new(LdapResultCode.Success);

    /// <summary>Throws when it was not done.</summary>
    /// <exception cref="LdapException">It was not done.</exception>
    public void EnsureSuccess()
    {
        if (Code != LdapResultCode.Success)
        {
            throw new LdapException(Code, Message);
        }
    }
}
