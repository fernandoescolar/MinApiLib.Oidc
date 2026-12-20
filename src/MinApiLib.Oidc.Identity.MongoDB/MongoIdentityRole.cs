// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// A role, as stored in MongoDB. Use it as it is or derive from it to add fields.
/// </summary>
[BsonIgnoreExtraElements(Inherited = true)]
public class MongoIdentityRole
{
    /// <summary>
    /// The role id: a new GUID without dashes by default.
    /// </summary>
    [BsonId]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// The role name. Users keep the names of their roles.
    /// </summary>
    public string Name { get; set; } = default!;

    /// <summary>
    /// The name as normalized by the <see cref="RoleManager{TRole}"/>, for case-insensitive lookups.
    /// </summary>
    public string NormalizedName { get; set; } = default!;

    /// <summary>
    /// Changes on every update, for optimistic concurrency.
    /// </summary>
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");
}
