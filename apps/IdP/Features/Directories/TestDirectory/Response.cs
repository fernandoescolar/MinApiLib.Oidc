// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.TestDirectory;

/// <param name="Error">What is wrong, or null.</param>
/// <param name="User">The user, when the request had a name and there is one.</param>
public sealed record Response(string? Error, ResponseUser? User);

public sealed record ResponseUser(string Dn, string? Id, string UserName, string? Email, string? FirstName, string? LastName, string? PhoneNumber,
    IReadOnlyDictionary<string, string> Attributes, IReadOnlyList<string> Groups);
