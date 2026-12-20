// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Ldap;

internal static class LdapTime
{
    /// <summary>A date as LDAP writes it.</summary>
    public static string Format(DateTime time) => time.ToUniversalTime().ToString("yyyyMMddHHmmss'Z'", CultureInfo.InvariantCulture);
}
