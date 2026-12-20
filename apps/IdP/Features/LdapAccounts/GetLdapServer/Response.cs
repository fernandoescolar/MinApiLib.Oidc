// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetLdapServer;

public sealed record Response(
    bool Enabled, string BaseDn, int? Port, int? TlsPort, bool StartTls, bool PasswordsInClear, bool UsersCanBind, IReadOnlyList<LdapAccountModel> Accounts);
