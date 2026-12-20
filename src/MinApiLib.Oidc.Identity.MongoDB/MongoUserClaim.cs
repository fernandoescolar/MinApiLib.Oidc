// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// A claim of a user, kept in the user document.
/// </summary>
[BsonIgnoreExtraElements(Inherited = true)]
public class MongoUserClaim
{
    /// <summary>
    /// The claim type.
    /// </summary>
    public string Type { get; set; } = default!;

    /// <summary>
    /// The claim value.
    /// </summary>
    public string Value { get; set; } = default!;

    /// <summary>
    /// Creates the <see cref="Claim"/>.
    /// </summary>
    public Claim ToClaim() => new(Type, Value);
}
