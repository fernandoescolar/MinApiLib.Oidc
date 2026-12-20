// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateLdapAccount;

public sealed record Response(LdapAccountModel Account, string Password);
