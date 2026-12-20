// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetLinkedAccounts;

/// <summary>An external provider, whether the user has an account of it linked, and where to go to link one.</summary>
public sealed record ResponseItem(string Alias, string DisplayName, bool Linked, string? ProviderKey, DateTime? LinkedAt, string LinkUrl);
